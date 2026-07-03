using System.Buffers.Binary;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Vpp.Net.Sdk.Native;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Sdk.Memif;

/// <summary>
/// memif v2 slave 会话(对齐 libmemif ABI):slave 分配唯一共享内存 region(index 0),
/// 经 SEQPACKET 控制通道完成 INIT/ADD_REGION/ADD_RING/CONNECT 握手,RX/TX 零拷贝 Span.
/// 约束:单 RX/TX 队列;不支持 MEMIF_DESC_FLAG_NEXT 链式 jumbo(分片按独立槽暴露);
/// RX 槽必须按 FillRxBatch 顺序整批 ReleaseRx,释放后缓冲才会归还给 master.
/// </summary>
public sealed class MemifSlaveSession : IAsyncDisposable
{
    private readonly Socket _socket;
    private readonly int _ringEntries;
    private readonly int _ringMask;
    private readonly int _bufferSize;

    private MemifMappedRegion? _region;
    private nint _s2mRing;
    private nint _m2sRing;
    private int _s2mIntFd = -1;
    private int _m2sIntFd = -1;

    private ushort _txHead;
    private ushort _rxNext; // 消费游标(镜像 libmemif last_tail):下一个待读 slot
    private ushort _rxHead; // refill 游标(镜像 ring->head):已 post 给 master 的缓冲上界
    private bool _connected;

    private MemifSlaveSession(Socket socket, int ringEntries, int bufferSize)
    {
        _socket = socket;
        _ringEntries = ringEntries;
        _ringMask = ringEntries - 1;
        _bufferSize = bufferSize;
    }

    public static async Task<MemifSlaveSession> ConnectAsync(
        MemifSlaveOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.SocketPath);
        var ringEntries = options.RingEntries;
        if (ringEntries < 2 || (ringEntries & (ringEntries - 1)) != 0)
            throw new ArgumentException("RingEntries must be power of two.", nameof(options));

        // memif 控制通道为 SOCK_SEQPACKET(libmemif/VPP 双侧一致)
        var socket = new Socket(AddressFamily.Unix, SocketType.Seqpacket, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(options.SocketPath), cancellationToken)
                .ConfigureAwait(false);
            socket.ReceiveTimeout = 5_000;
            socket.SendTimeout = 5_000;
            var session = new MemifSlaveSession(socket, ringEntries, options.BufferSize);
            try
            {
                session.Handshake(options, cancellationToken);
            }
            catch
            {
                await session.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            session._connected = true;
            return session;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>
    /// 批量出队 RX;返回的槽在 <see cref="ReleaseRx"/> 之前有效.
    /// M2S ring 语义(libmemif):slave 预先把空缓冲 post 到 head,master 在 tail 处生产;
    /// 新包区间为 [last_tail, ring->tail).
    /// </summary>
    public unsafe int FillRxBatch(Span<MemifRxSlot> slots)
    {
        if (!_connected)
            throw new InvalidOperationException("memif session is not connected.");

        var ring = (MemifRingHeader*)_m2sRing;
        var tail = Volatile.Read(ref ring->Tail); // acquire:之后读 desc/数据可见
        var count = 0;
        var cursor = _rxNext;
        while (count < slots.Length && cursor != tail)
        {
            var slotIndex = cursor & _ringMask;
            var desc = MemifLayout.Descriptor((byte*)_m2sRing, slotIndex);
            var len = (int)Math.Min(desc->Length, (uint)_bufferSize);
            var ptr = _region!.Base + desc->Offset;
            slots[count++] = new MemifRxSlot(ptr, len, slotIndex);
            cursor++;
        }

        _rxNext = cursor;
        return count;
    }

    /// <summary>按序释放 RX 槽(refill):重置描述符容量并推进 ring head,把缓冲重新 post 给 master.</summary>
    public unsafe void ReleaseRx(int releasedCount, ReadOnlySpan<MemifRxSlot> slots)
    {
        _ = slots; // 释放按 ring 顺序进行;槽参数仅为 API 对称保留
        if (releasedCount <= 0)
            return;

        var ring = (MemifRingHeader*)_m2sRing;
        var head = _rxHead;
        for (var i = 0; i < releasedCount; i++)
        {
            var desc = MemifLayout.Descriptor((byte*)_m2sRing, head & _ringMask);
            // master 生产时把 desc->length 当作缓冲容量(memif device.c),refill 时必须回填
            desc->Length = (uint)_bufferSize;
            desc->Flags = 0;
            head++;
        }

        _rxHead = head;
        Volatile.Write(ref ring->Head, head); // release:desc 回填先于 head 可见
    }

    /// <summary>入队一帧到 S2M ring;ring 满或帧超缓冲返回 false.</summary>
    public unsafe bool TryTransmit(ReadOnlySpan<byte> frame)
    {
        if (!_connected)
            throw new InvalidOperationException("memif session is not connected.");
        if (frame.Length == 0 || frame.Length > _bufferSize)
            return false;

        var ring = (MemifRingHeader*)_s2mRing;
        var head = _txHead;
        var tail = Volatile.Read(ref ring->Tail);
        // head/tail 为自由递增 u16 计数;在途 slot 数达 ring 容量即满
        if ((ushort)(head - tail) >= _ringEntries)
            return false;

        var desc = MemifLayout.Descriptor((byte*)_s2mRing, head & _ringMask);
        frame.CopyTo(new Span<byte>(_region!.Base + desc->Offset, _bufferSize));
        desc->Length = (uint)frame.Length;
        desc->Flags = 0;
        desc->Region = 0;

        _txHead = (ushort)(head + 1);
        Volatile.Write(ref ring->Head, _txHead); // release:数据/desc 写入先于 head 可见

        // 消费方(VPP)处于中断模式(未置 MASK_INT)时,生产方必须写 eventfd 触发收包
        if ((Volatile.Read(ref ring->Flags) & MemifConstants.RingFlagMaskInt) == 0)
            SignalEventFd(_s2mIntFd);
        return true;
    }

    /// <summary>
    /// 测试专用:模拟 VPP master 经 M2S ring 向 slave 投递一帧(等价 classify→memif TX).
    /// </summary>
    internal unsafe bool TryInjectMasterToSlave(ReadOnlySpan<byte> frame)
    {
        if (!_connected || frame.Length == 0 || frame.Length > _bufferSize)
            return false;

        var ring = (MemifRingHeader*)_m2sRing;
        var head = Volatile.Read(ref ring->Head);
        var tail = Volatile.Read(ref ring->Tail);
        // slave 已 post 的空缓冲 = head - tail;为 0 时 master 无法生产
        if ((ushort)(head - tail) == 0)
            return false;

        var desc = MemifLayout.Descriptor((byte*)_m2sRing, tail & _ringMask);
        frame.CopyTo(new Span<byte>(_region!.Base + desc->Offset, frame.Length));
        desc->Length = (uint)frame.Length;
        desc->Flags = 0;
        Volatile.Write(ref ring->Tail, (ushort)(tail + 1));
        return true;
    }

    private static unsafe void SignalEventFd(int fd)
    {
        if (fd < 0)
            return;
        ulong one = 1;
        _ = write(fd, &one, 8);
    }

    public ValueTask DisposeAsync()
    {
        _connected = false;
        _socket.Dispose();
        CloseFd(ref _s2mIntFd);
        CloseFd(ref _m2sIntFd);
        _region?.Dispose();
        _region = null;
        _s2mRing = 0;
        _m2sRing = 0;
        return ValueTask.CompletedTask;
    }

    // ---- 握手(libmemif 协议:HELLO → INIT/ACK → ADD_REGION/ACK → ADD_RING×2/ACK → CONNECT → CONNECTED) ----

    private unsafe void Handshake(MemifSlaveOptions options, CancellationToken cancellationToken)
    {
        Span<byte> msg = stackalloc byte[MemifConstants.MessageSize];

        ReceiveMessage(msg, cancellationToken);
        ParseHello(msg, options);

        SendInit(options);
        ExpectAck(msg, cancellationToken);

        AllocateRegionAndRings(options);

        SendAddRegion(_region!.Fd, (ulong)_region.Size);
        ExpectAck(msg, cancellationToken);

        var log2 = (byte)MemifLayout.Log2RingSize(_ringEntries);
        SendAddRing(ringIndex: 0, regionIndex: 0, (uint)(_s2mRing - (nint)_region.Base), log2, s2m: true, _s2mIntFd);
        ExpectAck(msg, cancellationToken);
        SendAddRing(ringIndex: 0, regionIndex: 0, (uint)(_m2sRing - (nint)_region.Base), log2, s2m: false, _m2sIntFd);
        ExpectAck(msg, cancellationToken);

        SendConnect(options.Name);
        var type = ReceiveMessage(msg, cancellationToken);
        if (type != MemifMsgType.Connected)
            throw new InvalidOperationException($"expected CONNECTED, got {type}");
    }

    private void ParseHello(ReadOnlySpan<byte> msg, MemifSlaveOptions options)
    {
        var type = (MemifMsgType)BinaryPrimitives.ReadUInt16LittleEndian(msg);
        if (type != MemifMsgType.Hello)
            throw new InvalidOperationException($"expected HELLO, got {type}");

        // memif_msg_hello_t(packed): name[32]@2 min@34 max@36 max_region@38 max_m2s@40 max_s2m@42 max_log2@44
        var minVersion = BinaryPrimitives.ReadUInt16LittleEndian(msg[34..]);
        var maxVersion = BinaryPrimitives.ReadUInt16LittleEndian(msg[36..]);
        var maxM2SRing = BinaryPrimitives.ReadUInt16LittleEndian(msg[40..]);
        var maxS2MRing = BinaryPrimitives.ReadUInt16LittleEndian(msg[42..]);
        var maxLog2 = msg[44];

        if (MemifConstants.Version < minVersion || MemifConstants.Version > maxVersion)
            throw new InvalidOperationException(
                $"memif version mismatch: peer supports {minVersion:x4}-{maxVersion:x4}");
        if (MemifLayout.Log2RingSize(options.RingEntries) > maxLog2)
            throw new InvalidOperationException($"ring entries {options.RingEntries} exceed peer max log2 {maxLog2}");
        // maxM2SRing/maxS2MRing 表示最大 ring 下标;单队列(index 0)恒可用
        _ = maxM2SRing;
        _ = maxS2MRing;
    }

    private unsafe void AllocateRegionAndRings(MemifSlaveOptions options)
    {
        var ringBytes = MemifLayout.RingBytes(_ringEntries);
        var regionSize = NativeMmap.AlignMapLength(MemifLayout.RegionBytes(_ringEntries, _bufferSize));
        var fd = NativeMmap.CreateAnonymousRegion(regionSize);
        byte* basePtr;
        try
        {
            basePtr = (byte*)NativeMmap.MapReadWrite(fd, regionSize);
        }
        catch
        {
            LibcClose(fd);
            throw;
        }

        _region = new MemifMappedRegion(fd, basePtr, regionSize);

        _s2mRing = (nint)basePtr;
        MemifLayout.InitRing(basePtr, flags: 0);
        _m2sRing = (nint)(basePtr + ringBytes);
        // 本端轮询消费 M2S ring,置 MASK_INT 告知 master 无需触发中断 eventfd
        MemifLayout.InitRing(basePtr + ringBytes, flags: MemifConstants.RingFlagMaskInt);

        var bufferOffset = ringBytes * 2;
        InitBufferDescriptors(basePtr, ref bufferOffset, initialLength: 0);
        InitBufferDescriptors(basePtr + ringBytes, ref bufferOffset, initialLength: (uint)_bufferSize);

        _s2mIntFd = CreateEventFd();
        _m2sIntFd = CreateEventFd();
        _txHead = 0;
        _rxNext = 0;

        // 初始 refill:把整环空缓冲 post 给 master(等价 libmemif memif_refill_queue 全量),
        // 否则 master 视 head-tail==0 为无可用缓冲,报 "no free tx slots"
        _rxHead = (ushort)_ringEntries;
        ((MemifRingHeader*)_m2sRing)->Head = _rxHead;
    }

    private unsafe void InitBufferDescriptors(byte* ringPtr, ref int offset, uint initialLength)
    {
        for (var i = 0; i < _ringEntries; i++)
        {
            var desc = MemifLayout.Descriptor(ringPtr, i);
            desc->Flags = 0;
            desc->Region = 0;
            desc->Offset = (uint)offset;
            desc->Length = initialLength;
            desc->Metadata = 0;
            offset += _bufferSize;
        }
    }

    // ---- 控制消息编码(memif_msg_t:type u16 @0,body @2,总长恒 128B) ----

    private void SendInit(MemifSlaveOptions options)
    {
        Span<byte> msg = stackalloc byte[MemifConstants.MessageSize];
        msg.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(msg, (ushort)MemifMsgType.Init);
        BinaryPrimitives.WriteUInt16LittleEndian(msg[2..], MemifConstants.Version);
        BinaryPrimitives.WriteUInt32LittleEndian(msg[4..], options.Id);
        msg[8] = (byte)MemifInterfaceMode.Ethernet;
        CopyAsciiFixed(msg[9..33], options.Secret);
        CopyAsciiFixed(msg[33..65], options.Name);
        SendMessage(msg);
    }

    private void SendAddRegion(int fd, ulong size)
    {
        Span<byte> msg = stackalloc byte[MemifConstants.MessageSize];
        msg.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(msg, (ushort)MemifMsgType.AddRegion);
        BinaryPrimitives.WriteUInt16LittleEndian(msg[2..], 0); // region index 0(必须从 0 连续)
        BinaryPrimitives.WriteUInt64LittleEndian(msg[4..], size);
        UnixScmRights.SendSocketHandle(_socket, msg, fd);
    }

    private void SendAddRing(ushort ringIndex, ushort regionIndex, uint offset, byte log2, bool s2m, int interruptFd)
    {
        Span<byte> msg = stackalloc byte[MemifConstants.MessageSize];
        msg.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(msg, (ushort)MemifMsgType.AddRing);
        var flags = s2m ? (ushort)MemifAddRingFlags.SlaveToMaster : (ushort)0;
        BinaryPrimitives.WriteUInt16LittleEndian(msg[2..], flags);
        BinaryPrimitives.WriteUInt16LittleEndian(msg[4..], ringIndex);
        BinaryPrimitives.WriteUInt16LittleEndian(msg[6..], regionIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(msg[8..], offset);
        msg[12] = log2;
        BinaryPrimitives.WriteUInt16LittleEndian(msg[13..], 0); // private_hdr_size
        // VPP master 要求 ADD_RING 必须附带中断 eventfd(即便轮询模式)
        UnixScmRights.SendSocketHandle(_socket, msg, interruptFd);
    }

    private void SendConnect(string name)
    {
        Span<byte> msg = stackalloc byte[MemifConstants.MessageSize];
        msg.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(msg, (ushort)MemifMsgType.Connect);
        CopyAsciiFixed(msg[2..34], name);
        SendMessage(msg);
    }

    private void ExpectAck(Span<byte> scratch, CancellationToken cancellationToken)
    {
        var type = ReceiveMessage(scratch, cancellationToken);
        if (type != MemifMsgType.Ack)
            throw new InvalidOperationException($"expected ACK, got {type}");
    }

    private MemifMsgType ReceiveMessage(Span<byte> buffer, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var read = _socket.Receive(buffer, SocketFlags.None);
        if (read == 0)
            throw new EndOfStreamException("memif control channel closed");
        if (read != MemifConstants.MessageSize)
            throw new InvalidDataException($"memif message size {read}, expected {MemifConstants.MessageSize}");

        var type = (MemifMsgType)BinaryPrimitives.ReadUInt16LittleEndian(buffer);
        if (type == MemifMsgType.Disconnect)
            throw new InvalidOperationException($"memif master disconnected: {ParseDisconnect(buffer)}");
        return type;
    }

    private static string ParseDisconnect(ReadOnlySpan<byte> msg)
    {
        var code = BinaryPrimitives.ReadUInt32LittleEndian(msg[2..]);
        var text = msg[6..102];
        var nul = text.IndexOf((byte)0);
        var reason = Encoding.UTF8.GetString(nul >= 0 ? text[..nul] : text);
        return $"code={code} {reason}";
    }

    private void SendMessage(ReadOnlySpan<byte> message)
    {
        if (_socket.Send(message, SocketFlags.None) != message.Length)
            throw new IOException("memif send truncated");
    }

    private static void CopyAsciiFixed(Span<byte> dest, string value)
    {
        dest.Clear();
        var bytes = Encoding.UTF8.GetBytes(value);
        bytes.AsSpan(0, Math.Min(bytes.Length, dest.Length)).CopyTo(dest);
    }

    private static int CreateEventFd()
    {
        var fd = eventfd(0, EfdNonblock | EfdCloexec);
        if (fd < 0)
            throw new IOException($"eventfd failed: {Marshal.GetLastWin32Error()}");
        return fd;
    }

    private static void CloseFd(ref int fd)
    {
        if (fd >= 0)
        {
            LibcClose(fd);
            fd = -1;
        }
    }

    private const int EfdNonblock = 0x800;
    private const int EfdCloexec = 0x80000;

    [DllImport("libc", EntryPoint = "eventfd", SetLastError = true)]
    private static extern int eventfd(uint initval, int flags);

    [DllImport("libc", SetLastError = true)]
    private static extern unsafe nint write(int fd, void* buffer, nuint count);

    [DllImport("libc", EntryPoint = "close", SetLastError = true)]
    private static extern int LibcClose(int fd);

    private sealed unsafe class MemifMappedRegion : IDisposable
    {
        public MemifMappedRegion(int fd, byte* basePtr, long size)
        {
            Fd = fd;
            Base = basePtr;
            Size = size;
        }

        public int Fd { get; }
        public byte* Base { get; }
        public long Size { get; }

        public void Dispose()
        {
            NativeMmap.Unmap(Base, Size);
            LibcClose(Fd);
        }
    }
}
