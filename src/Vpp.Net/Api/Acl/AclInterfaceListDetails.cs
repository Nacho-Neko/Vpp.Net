namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0xe695d256
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_interface_list_details {
///     u16 _vl_msg_id;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u8 count;
///     u8 n_input;
///     u32 acls[0];
/// } vl_api_acl_interface_list_details_t;
/// </code>
/// </remarks>
[VppMessage("acl_interface_list_details", 0xe695d256)]
public partial record struct AclInterfaceListDetails()
{
    public uint SwIfIndex { get; init; }

    public byte NInput { get; init; }

    [VppVector(sizeof(byte), Before = nameof(NInput))]
    public uint[] Acls { get; init; } = [];
}
