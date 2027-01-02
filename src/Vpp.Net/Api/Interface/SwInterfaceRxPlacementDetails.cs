namespace Vpp.Net.Api;

/// <summary>show the interface's queue - thread placement</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x9e44a7ce
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_rx_placement_details {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u32 queue_id;
///     u32 worker_id;
///     vl_api_rx_mode_t mode;
/// } vl_api_sw_interface_rx_placement_details_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_rx_placement_details", 0x9e44a7ce, ClientIndex = true)]
public partial record struct SwInterfaceRxPlacementDetails
{
    /// <summary>the interface whose rx-placement will be dumped</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>the queue id</summary>
    public uint QueueId { get; init; }

    /// <summary>the worker id on which queue_id is placed, worker_id = 0 means main thread.</summary>
    public uint WorkerId { get; init; }

    /// <summary>polling=1, interrupt=2, adaptive=3</summary>
    public RxMode Mode { get; init; }
}
