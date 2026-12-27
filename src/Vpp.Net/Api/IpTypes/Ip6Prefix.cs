namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip6_prefix {
///     vl_api_ip6_address_t address;
///     u8 len;
/// } vl_api_ip6_prefix_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct Ip6Prefix
{
    public Ip6Address Address { get; init; }

    public byte Len { get; init; }
}
