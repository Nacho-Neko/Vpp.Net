namespace Vpp.Net.Api;

/// <summary>dump the rx queue placement of interface(s)</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_rx_placement_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_sw_interface_rx_placement_dump_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_rx_placement_dump", 0xf9e6675e, Details = typeof(SwInterfaceRxPlacementDetails))]
public partial record struct SwInterfaceRxPlacementDump()
{
    /// <summary>optional interface index for which queue placement to be requested. sw_if_index = ~0 will dump placement information for all interfaces. It will not dump information related to sub-interfaces, p2p and pipe interfaces.</summary>
    public uint SwIfIndex { get; init; } = uint.MaxValue;
}
