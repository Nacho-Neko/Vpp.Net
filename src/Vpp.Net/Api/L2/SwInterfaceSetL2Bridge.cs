namespace Vpp.Net.Api;

/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0xd0678b13
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_set_l2_bridge {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t rx_sw_if_index;
///     u32 bd_id;
///     vl_api_l2_port_type_t port_type;
///     u8 shg;
///     bool enable;
/// } vl_api_sw_interface_set_l2_bridge_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_set_l2_bridge", 0xd0678b13)]
public partial record struct SwInterfaceSetL2Bridge()
{
    public uint RxSwIfIndex { get; init; }

    public uint BdId { get; init; }

    public L2PortType PortType { get; init; }

    public byte Shg { get; init; }

    public bool Enable { get; init; } = true;
}
