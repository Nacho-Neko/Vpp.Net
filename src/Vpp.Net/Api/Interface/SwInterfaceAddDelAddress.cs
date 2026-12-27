namespace Vpp.Net.Api;

/// <summary>Set or delete one or all ip addresses on a specified interface</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x5463d73b
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_add_del_address {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     bool is_add;
///     bool del_all;
///     vl_api_address_with_prefix_t prefix;
/// } vl_api_sw_interface_add_del_address_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_add_del_address", 0x5463d73b)]
public partial record struct SwInterfaceAddDelAddress
{
    /// <summary>index of the interface to add/del addresses</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>add address if non-zero, else delete</summary>
    public bool IsAdd { get; init; }

    /// <summary>if non-zero delete all addresses on the interface</summary>
    public bool DelAll { get; init; }

    /// <summary>address + a prefix length for the implied connected route</summary>
    public Prefix Prefix { get; init; }
}
