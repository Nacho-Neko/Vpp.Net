using System.Net.Sockets;
using System.Runtime.InteropServices;
using Vpp.Net.Sdk.Native;

namespace Vpp.Net.Stats;

/// <summary>
/// VPP 的 stat segment:一段只读映射进来的共享内存,计数器直接从里面读,不经 Binary API.
/// 里面的指针都是 VPP 进程里的地址,要先换成段内偏移(<see cref="Offset"/>)才能用.
/// </summary>
public sealed unsafe class VppStatSegment : IDisposable
{
    public const string DefaultSocketPath = "/run/vpp/stats.sock";

    /// <summary>vec_header_t 在向量数据前面占 8 字节,开头的 u32 是元素个数.</summary>
    private const int VecHeaderSize = 8;

    private readonly byte* _base;
    private readonly nuint _length;
    private readonly int _fd;
    private GCHandle _pin;

    private VppStatSegment(byte* map, nuint length, int fd, GCHandle pin = default)
    {
        _base = map;
        _length = length;
        _fd = fd;
        _pin = pin;
    }

    /// <summary>连上 stats socket,VPP 随第一条消息把这段内存的 fd 传过来(读法同 vpp-api/client/stat_client.c).</summary>
    public static VppStatSegment Attach(string socketPath = DefaultSocketPath)
    {
        int fd;
        using (var socket = new Socket(AddressFamily.Unix, SocketType.Seqpacket, ProtocolType.Unspecified))
        {
            socket.Connect(new UnixDomainSocketEndPoint(socketPath));
            fd = UnixScmRights.Receive(socket, stackalloc byte[64]);
        }

        if (fd < 0)
            throw new IOException($"VPP sent no stat segment fd on {socketPath}");

        var size = Libc.Lseek(fd, 0, Libc.SeekEnd);
        var map = size < 0 ? Libc.MapFailed : Libc.Mmap(null, (nuint)size, Libc.ProtRead, Libc.MapShared, fd, 0);
        if (map == Libc.MapFailed)
        {
            var error = Libc.Error(size < 0 ? "lseek" : "mmap");
            Libc.Close(fd);
            throw error;
        }

        return new VppStatSegment((byte*)map, (nuint)size, fd);
    }

    /// <summary>把一块自己拼的内存当成 segment 读;测试用.</summary>
    public static VppStatSegment AttachFromBuffer(byte[] buffer)
    {
        var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        return new VppStatSegment((byte*)pin.AddrOfPinnedObject(), (nuint)buffer.Length, fd: -1, pin);
    }

    /// <summary>
    /// 段开头的 vlib_stats_shared_header_t(vlib/stats/shared.h),五个 8 字节的字段:
    /// 0 version,1 base,2 epoch,3 in_progress,4 directory_vector.
    /// </summary>
    private long Header(int field) => Volatile.Read(ref ((long*)_base)[field]);

    /// <summary>目录每变一次加一;变了之后按名字查到的下标都要重查.</summary>
    public long Epoch => Header(2);

    /// <summary>目录里有多少项.</summary>
    public uint EntryCount => Offset(Header(4)) is >= 0 and var directory ? VecLength(directory) : 0;

    /// <summary>目录的第 <paramref name="index"/> 项(vlib_stats_entry_t).</summary>
    public StatSegmentEntry ReadEntry(uint index)
    {
        var directory = Offset(Header(4));
        if (directory < 0)
            throw new InvalidOperationException("stat segment has no directory");
        return *(StatSegmentEntry*)At(directory + (long)index * sizeof(StatSegmentEntry), sizeof(StatSegmentEntry));
    }

    /// <summary>
    /// VPP 改目录时会置 in_progress 并在改完后推进 epoch:读之前之后各看一次,中间变过就重读.
    /// </summary>
    public T OptimisticRead<T>(Func<VppStatSegment, T> read, int maxRetries = 64)
    {
        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            var before = Epoch;
            if (Header(3) != 0)
            {
                Thread.SpinWait(64);
                continue;
            }

            var value = read(this);
            // 读数据不能被重排到第二次看 epoch 之后,否则读到撕裂的数据也能通过检查.
            Interlocked.MemoryBarrier();
            if (before == Epoch && Header(3) == 0)
                return value;
        }

        throw new TimeoutException("VPP stat segment: epoch kept changing (writer contention)");
    }

    public void Dispose()
    {
        if (_pin.IsAllocated)
            _pin.Free();
        else
            Libc.Munmap(_base, _length);
        if (_fd >= 0)
            Libc.Close(_fd);
    }

    /// <summary>VPP 进程里的地址换成段内偏移;不在段内(包括空指针)给 -1.</summary>
    internal long Offset(long address)
    {
        var offset = address - Header(1);
        return offset > 0 && (nuint)offset < _length ? offset : -1;
    }

    /// <summary>偏移处那个向量有多少个元素.</summary>
    internal uint VecLength(long offset)
        => offset < VecHeaderSize ? 0 : Volatile.Read(ref *(uint*)At(offset - VecHeaderSize, sizeof(uint)));

    internal long ReadInt64(long offset) => Volatile.Read(ref *(long*)At(offset, sizeof(long)));

    internal ulong ReadUInt64(long offset) => (ulong)ReadInt64(offset);

    internal ReadOnlySpan<byte> Bytes(long offset, int length) => new(At(offset, length), length);

    private byte* At(long offset, int length)
        => offset < 0 || (nuint)(offset + length) > _length
            ? throw new ArgumentOutOfRangeException(nameof(offset))
            : _base + offset;
}
