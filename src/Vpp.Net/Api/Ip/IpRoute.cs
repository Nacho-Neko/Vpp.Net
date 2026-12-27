namespace Vpp.Net.Api;

/// <summary>An IP route</summary>
/// <remarks>
/// vnet/ip/ip.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_route {
///     u32 table_id;
///     u32 stats_index;
///     vl_api_prefix_t prefix;
///     u8 n_paths;
///     vl_api_fib_path_t paths[0];
/// } vl_api_ip_route_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct IpRoute()
{
    /// <summary>The IP table the route is in</summary>
    public uint TableId { get; init; }

    /// <summary>The index of the route in the stats segment</summary>
    public uint StatsIndex { get; init; }

    /// <summary>the prefix for the route</summary>
    public Prefix Prefix { get; init; }

    /// <summary>The paths of the route</summary>
    [VppVector(sizeof(byte))]
    public FibPath[] Paths { get; init; } = [];
}
