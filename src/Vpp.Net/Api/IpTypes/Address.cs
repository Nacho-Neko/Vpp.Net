namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_address {
///     vl_api_address_family_t af;
///     vl_api_address_union_t un;
/// } vl_api_address_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct Address
{
    public AddressFamily Af { get; init; }

    public AddressUnion Un { get; init; }
}
