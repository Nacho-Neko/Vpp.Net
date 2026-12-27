namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_interface_list_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_acl_interface_list_dump_t;
/// </code>
/// </remarks>
[VppMessage("acl_interface_list_dump", 0xf9e6675e, Details = typeof(AclInterfaceListDetails))]
public partial record struct AclInterfaceListDump()
{
    public uint SwIfIndex { get; init; } = uint.MaxValue;
}
