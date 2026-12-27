namespace Vpp.Net.Api;

/// <summary>IP FIB table entry response</summary>
/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0xbda8f315
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_route_details {
///     u16 _vl_msg_id;
///     u32 context;
///     vl_api_ip_route_t route;
/// } vl_api_ip_route_details_t;
/// </code>
/// </remarks>
[VppMessage("ip_route_details", 0xbda8f315)]
public partial record struct IpRouteDetails
{
    /// <summary>The route entry in the table</summary>
    public IpRoute Route { get; init; }
}
