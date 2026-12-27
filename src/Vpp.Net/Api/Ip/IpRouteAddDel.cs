namespace Vpp.Net.Api;

/// <summary>Add / del route request</summary>
/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0xb8ecfe0d
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_route_add_del {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     bool is_multipath;
///     vl_api_ip_route_t route;
/// } vl_api_ip_route_add_del_t;
/// </code>
/// </remarks>
[VppMessage("ip_route_add_del", 0xb8ecfe0d, Reply = typeof(IpRouteAddDelReply))]
public partial record struct IpRouteAddDel()
{
    /// <summary>Are the paths being added or removed</summary>
    public bool IsAdd { get; init; } = true;

    /// <summary>Set to 1 if these paths will be added/removed to/from the existing set, or 0 to replace the existing set. is_add=0 &amp; is_multipath=0 implies delete all paths</summary>
    public bool IsMultipath { get; init; }

    public IpRoute Route { get; init; }
}
