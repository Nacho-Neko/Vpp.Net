namespace Vpp.Net.Api;

/// <remarks>
/// plugins/vxlan/vxlan.api (VPP 26.06), CRC 0x5383d31f
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_vxlan_add_del_tunnel_v3_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_vxlan_add_del_tunnel_v3_reply_t;
/// </code>
/// </remarks>
[VppMessage("vxlan_add_del_tunnel_v3_reply", 0x5383d31f)]
public partial record struct VxlanAddDelTunnelV3Reply
{
    public uint SwIfIndex { get; init; }
}
