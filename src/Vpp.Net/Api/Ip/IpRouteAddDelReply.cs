namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0x1992deab
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_route_add_del_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u32 stats_index;
/// } vl_api_ip_route_add_del_reply_t;
/// </code>
/// </remarks>
[VppMessage("ip_route_add_del_reply", 0x1992deab)]
public partial record struct IpRouteAddDelReply
{
    public uint StatsIndex { get; init; }
}
