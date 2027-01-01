namespace Vpp.Net.Api;

/// <summary>Set an interface's rx-mode</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xb04d1cfe
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_set_rx_mode {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     bool queue_id_valid;
///     u32 queue_id;
///     vl_api_rx_mode_t mode;
/// } vl_api_sw_interface_set_rx_mode_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_set_rx_mode", 0xb04d1cfe)]
public partial record struct SwInterfaceSetRxMode
{
    /// <summary>the interface whose rx-mode will be set</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>1 = the queue_id field is valid. 0 means all queue_id's</summary>
    public bool QueueIdValid { get; init; }

    /// <summary>the queue number whose rx-mode will be set. Only valid if queue_id_valid is 1</summary>
    public uint QueueId { get; init; }

    /// <summary>polling=1, interrupt=2, adaptive=3</summary>
    public RxMode Mode { get; init; }
}
