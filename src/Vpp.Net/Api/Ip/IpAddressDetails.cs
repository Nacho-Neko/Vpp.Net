namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0xee29b797
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_address_details {
///     u16 _vl_msg_id;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     vl_api_address_with_prefix_t prefix;
/// } vl_api_ip_address_details_t;
/// </code>
/// </remarks>
[VppMessage("ip_address_details", 0xee29b797)]
public partial record struct IpAddressDetails
{
    public uint SwIfIndex { get; init; }

    public Prefix Prefix { get; init; }
}
