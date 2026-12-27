namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_prefix {
///     vl_api_address_t address;
///     u8 len;
/// } vl_api_prefix_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct Prefix
{
    public Address Address { get; init; }

    public byte Len { get; init; }
}
