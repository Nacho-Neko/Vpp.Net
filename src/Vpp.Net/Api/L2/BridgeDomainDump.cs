namespace Vpp.Net.Api;

/// <summary>L2 bridge domain request operational state details</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0x74396a43
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_bridge_domain_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 bd_id;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_bridge_domain_dump_t;
/// </code>
/// </remarks>
[VppMessage("bridge_domain_dump", 0x74396a43, Details = typeof(BridgeDomainDetails))]
public partial record struct BridgeDomainDump()
{
    /// <summary>the bridge domain id desired or ~0 to request all bds</summary>
    public uint BdId { get; init; } = uint.MaxValue;

    /// <summary>filter by sw_if_index UNIMPLEMENTED</summary>
    public uint SwIfIndex { get; init; } = uint.MaxValue;
}
