namespace Vpp.Net.Sdk.Memif;

public static class MemifConstants
{
    public const uint Cookie = 0x3E31F20;
    public const ushort Version = (2 << 8) | 0;
    public const int MessageSize = 128;
    public const int SecretSize = 24;
    public const int DefaultBufferSize = 2048;
    public const int DefaultRingEntries = 512;
    /// <summary>memif_ring_t 头大小(cookie/flags/head 在 cacheline0,tail 在 cacheline1,desc 自 128 起).</summary>
    public const int RingHeaderBytes = 128;
    public const int DescriptorBytes = 16;
    public const ushort DescFlagNext = 1;
    /// <summary>MEMIF_RING_FLAG_MASK_INT:消费方轮询,生产方无需写中断 eventfd.</summary>
    public const ushort RingFlagMaskInt = 1;
}

public enum MemifMsgType : ushort
{
    None = 0,
    Ack = 1,
    Hello = 2,
    Init = 3,
    AddRegion = 4,
    AddRing = 5,
    Connect = 6,
    Connected = 7,
    Disconnect = 8,
}

public enum MemifInterfaceMode : byte
{
    Ethernet = 0,
    Ip = 1,
    PuntInject = 2,
}

public enum MemifRingDirection : byte
{
    SlaveToMaster = 0,
    MasterToSlave = 1,
}

[Flags]
public enum MemifAddRingFlags : ushort
{
    SlaveToMaster = 1 << 0,
}

public readonly record struct MemifSlaveOptions(
    string SocketPath,
    uint Id = 1,
    int RingEntries = MemifConstants.DefaultRingEntries,
    int BufferSize = MemifConstants.DefaultBufferSize,
    string Secret = "",
    string Name = "vpp.net.memif");

public readonly record struct MemifMasterOptions(
    uint Id,
    string SocketPath,
    int RingEntries = MemifConstants.DefaultRingEntries,
    int BufferSize = MemifConstants.DefaultBufferSize,
    uint SocketId = 1,
    string Secret = "");
