using System.Runtime.InteropServices;

namespace Vpp.Net.Stats;

[StructLayout(LayoutKind.Sequential)]
public struct StatSegmentSharedHeader
{
    public long Version;
    public IntPtr Base;
    public long Epoch;
    public long InProgress;
    public IntPtr DirectoryVector;
}

/// <summary>
/// VPP stat segment mmap 客户端(对齐 GoVPP statsclient;高频 counter 直读,不经 Binary API).
/// </summary>
public sealed class VppStatSegment : IDisposable
{
    private readonly int _fd;
    private readonly IntPtr _base;
    private readonly nuint _length;
    private GCHandle? _pin;

    private unsafe VppStatSegment(int fd, IntPtr map, nuint length, GCHandle? pin = null)
    {
        _fd = fd;
        _base = map;
        _length = length;
        _pin = pin;
    }

    public static VppStatSegment Attach(string socketPath = StatSegmentSocket.DefaultSocketPath)
    {
        var (fd, size) = StatSegmentSocket.ReceiveSegmentFd(socketPath);
        var map = LibcInterop.Mmap(IntPtr.Zero, (nuint)size, LibcInterop.PROT_READ, LibcInterop.MAP_SHARED, fd, 0);
        if (map == new IntPtr(-1))
        {
            LibcInterop.Close(fd);
            throw new VppLibcException("mmap(stat segment)", Marshal.GetLastPInvokeError());
        }
        return new VppStatSegment(fd, map, (nuint)size);
    }

    public static VppStatSegment AttachFromBuffer(byte[] buffer)
    {
        var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        return new VppStatSegment(-1, pin.AddrOfPinnedObject(), (nuint)buffer.Length, pin);
    }

    private unsafe long ReadHeaderField(int index)
        => Volatile.Read(ref ((long*)_base)[index]);

    public long Version => ReadHeaderField(0);
    public long VppBase => ReadHeaderField(1);
    public long Epoch => ReadHeaderField(2);
    public long InProgress => ReadHeaderField(3);
    public long DirectoryVectorRaw => ReadHeaderField(4);

    public long AdjustPointer(long absPtr)
    {
        var offset = absPtr - VppBase;
        return offset > 0 && (nuint)offset < _length ? offset : -1;
    }

    public long Adjust(long absPtr) => AdjustPointer(absPtr);

    public nuint MappedLength => _length;

    public uint ReadVecLengthAtDataOffset(long dataElementOffset)
    {
        if (dataElementOffset < StatSegmentDirectory.VecHeaderSize)
            return 0;
        return ReadUInt32AtOffset(dataElementOffset - StatSegmentDirectory.VecHeaderSize);
    }

    public unsafe StatSegmentEntry ReadEntryAtDirectoryOffset(long directoryDataOffset, uint index)
    {
        var off = directoryDataOffset + (long)index * StatSegmentDirectory.EntrySize;
        if (off < 0 || (nuint)(off + StatSegmentDirectory.EntrySize) > _length)
            throw new ArgumentOutOfRangeException(nameof(index));
        return *(StatSegmentEntry*)((byte*)_base + off);
    }

    public StatSegmentEntry ReadEntryByDirectoryIndex(
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        uint index)
    {
        var dirOff = AdjustPointer(DirectoryVectorRaw);
        if (dirOff < 0)
            throw new InvalidOperationException("directory_vector invalid");
        return ReadEntryAtDirectoryOffset(dirOff, index);
    }

    public unsafe uint ReadUInt32AtOffset(long offset)
    {
        if (offset < 0 || (nuint)(offset + 4) > _length)
            throw new ArgumentOutOfRangeException(nameof(offset));
        return Volatile.Read(ref *(uint*)((byte*)_base + offset));
    }

    public unsafe long ReadInt64AtOffset(long offset)
    {
        if (offset < 0 || (nuint)(offset + 8) > _length)
            throw new ArgumentOutOfRangeException(nameof(offset));
        return Volatile.Read(ref *(long*)((byte*)_base + offset));
    }

    public unsafe ulong ReadUInt64AtOffset(long offset)
        => (ulong)ReadInt64AtOffset(offset);

    public unsafe long ReadPointerAtOffset(long offset)
        => ReadInt64AtOffset(offset);

    public (ulong Packets, ulong Bytes) ReadVlibCounterAt(long countersDataOffset, uint columnIndex)
    {
        var off = countersDataOffset + (long)columnIndex * 16;
        return ((ulong)ReadUInt64AtOffset(off), (ulong)ReadUInt64AtOffset(off + 8));
    }

    public unsafe byte[] ReadFixedBytesAtOffset(long offset, int length)
    {
        if (offset < 0 || length < 0 || (nuint)(offset + length) > _length)
            throw new ArgumentOutOfRangeException(nameof(offset));
        var slice = new byte[length];
        new ReadOnlySpan<byte>((byte*)_base + offset, length).CopyTo(slice);
        return slice;
    }

    public T OptimisticRead<T>(Func<VppStatSegment, T> read, int maxRetries = 64)
    {
        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            var e1 = Epoch;
            if (InProgress != 0)
            {
                Thread.SpinWait(64);
                continue;
            }
            var value = read(this);
            // 数据读取不得与二次 epoch 检查重排,否则可能读到撕裂数据仍通过校验
            Interlocked.MemoryBarrier();
            var e2 = Epoch;
            if (e1 == e2 && InProgress == 0)
                return value;
        }
        throw new TimeoutException("VPP stat segment: epoch kept changing (writer contention)");
    }

    public void Dispose()
    {
        var bufferMode = _pin is { IsAllocated: true };
        if (bufferMode)
            _pin!.Value.Free();
        _pin = null;
        if (!bufferMode && _base != IntPtr.Zero && _base != new IntPtr(-1))
            LibcInterop.Munmap(_base, _length);
        if (_fd >= 0)
            LibcInterop.Close(_fd);
    }
}
