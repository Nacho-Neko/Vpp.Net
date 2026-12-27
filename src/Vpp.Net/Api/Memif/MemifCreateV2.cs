namespace Vpp.Net.Api;

/// <summary>Create memory interface</summary>
/// <remarks>
/// plugins/memif/memif.api (VPP 26.06), CRC 0x8c7de5f7
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_memif_create_v2 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_memif_role_t role;
///     vl_api_memif_mode_t mode;
///     u8 rx_queues;
///     u8 tx_queues;
///     u32 id;
///     u32 socket_id;
///     u32 ring_size;
///     u16 buffer_size;
///     bool no_zero_copy;
///     bool use_dma;
///     vl_api_mac_address_t hw_addr;
///     u8 secret[24];
/// } vl_api_memif_create_v2_t;
/// </code>
/// </remarks>
[VppMessage("memif_create_v2", 0x8c7de5f7, Reply = typeof(MemifCreateV2Reply))]
public partial record struct MemifCreateV2()
{
    /// <summary>role of the interface in the connection (master/slave)</summary>
    public MemifRole Role { get; init; }

    /// <summary>interface mode</summary>
    public MemifMode Mode { get; init; }

    /// <summary>number of rx queues (only valid for slave)</summary>
    public byte RxQueues { get; init; }

    /// <summary>number of tx queues (only valid for slave)</summary>
    public byte TxQueues { get; init; }

    /// <summary>32bit integer used to authenticate and match opposite sides of the connection</summary>
    public uint Id { get; init; }

    /// <summary>socket filename id to be used for connection establishment</summary>
    public uint SocketId { get; init; }

    /// <summary>the number of entries of RX/TX rings</summary>
    public uint RingSize { get; init; }

    /// <summary>size of the buffer allocated for each ring entry</summary>
    public ushort BufferSize { get; init; }

    /// <summary>if true, disable zero copy</summary>
    public bool NoZeroCopy { get; init; }

    /// <summary>if true, use dma accelerate memory copy</summary>
    public bool UseDma { get; init; }

    /// <summary>interface MAC address</summary>
    public MacAddress HwAddr { get; init; }

    /// <summary>optional, default is "", max length 24</summary>
    [VppFixed(24)]
    public string Secret { get; init; } = "";
}
