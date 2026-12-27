namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip.api (VPP 26.06), CRC 0x2d033de4
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_ip_address_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     bool is_ipv6;
/// } vl_api_ip_address_dump_t;
/// </code>
/// </remarks>
[VppMessage("ip_address_dump", 0x2d033de4, Details = typeof(IpAddressDetails))]
public partial record struct IpAddressDump
{
    public uint SwIfIndex { get; init; }

    public bool IsIpv6 { get; init; }
}
