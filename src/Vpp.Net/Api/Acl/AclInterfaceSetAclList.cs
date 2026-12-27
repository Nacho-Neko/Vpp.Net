namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0x473982bd
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_interface_set_acl_list {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u8 count;
///     u8 n_input;
///     u32 acls[0];
/// } vl_api_acl_interface_set_acl_list_t;
/// </code>
/// </remarks>
[VppMessage("acl_interface_set_acl_list", 0x473982bd)]
public partial record struct AclInterfaceSetAclList()
{
    public uint SwIfIndex { get; init; }

    public byte NInput { get; init; }

    [VppVector(sizeof(byte), Before = nameof(NInput))]
    public uint[] Acls { get; init; } = [];
}
