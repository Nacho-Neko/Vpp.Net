namespace Vpp.Net.Api;

/// <summary>An IP table</summary>
/// <remarks>
/// vnet/ip/ip.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_table {
///     u32 table_id;
///     bool is_ip6;
///     u8 name[64];
/// } vl_api_ip_table_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct IpTable()
{
    /// <summary>table ID associated with the route This table ID will apply to both the unicast and multicast FIBs</summary>
    public uint TableId { get; init; }

    public bool IsIp6 { get; init; }

    /// <summary>A client provided name/tag for the table. If this is not set by the client, then VPP will generate something meaningful.</summary>
    [VppFixed(64)]
    public string Name { get; init; } = "";
}
