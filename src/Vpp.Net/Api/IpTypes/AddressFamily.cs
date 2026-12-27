namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef enum __attribute__((packed)) {
///     ADDRESS_IP4 = 0,
///     ADDRESS_IP6 = 1,
/// } vl_api_address_family_t;
/// </code>
/// </remarks>
public enum AddressFamily : byte
{
    /// <summary>ADDRESS_IP4</summary>
    Ip4 = 0,
    /// <summary>ADDRESS_IP6</summary>
    Ip6 = 1,
}
