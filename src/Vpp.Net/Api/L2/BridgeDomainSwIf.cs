namespace Vpp.Net.Api;

/// <summary>L2 bridge domain sw interface operational state response</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_bridge_domain_sw_if {
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u8 shg;
/// } vl_api_bridge_domain_sw_if_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct BridgeDomainSwIf
{
    public uint Context { get; init; }

    /// <summary>sw_if_index in the domain</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>split horizon group for the interface</summary>
    public byte Shg { get; init; }
}
