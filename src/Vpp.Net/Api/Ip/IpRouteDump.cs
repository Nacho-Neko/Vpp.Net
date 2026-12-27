namespace Vpp.Net.Api;

/// <summary>Dump IP routes from a table</summary>
/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0xb9d2e09e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_route_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_ip_table_t table;
/// } vl_api_ip_route_dump_t;
/// </code>
/// </remarks>
[VppMessage("ip_route_dump", 0xb9d2e09e, Details = typeof(IpRouteDetails))]
public partial record struct IpRouteDump
{
    /// <summary>The table from which to dump routes (ony ID an AF are needed)</summary>
    public IpTable Table { get; init; }
}
