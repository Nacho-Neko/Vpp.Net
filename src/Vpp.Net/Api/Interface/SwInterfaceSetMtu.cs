namespace Vpp.Net.Api;

/// <summary>Set interface L3 MTU</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x5cbe85e5
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_set_mtu {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u32 mtu[4];
/// } vl_api_sw_interface_set_mtu_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_set_mtu", 0x5cbe85e5)]
public partial record struct SwInterfaceSetMtu
{
    public uint SwIfIndex { get; init; }

    public Mtu Mtu { get; init; }
}
