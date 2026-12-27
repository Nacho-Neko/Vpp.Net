namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0xef34fea4
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_del {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 acl_index;
/// } vl_api_acl_del_t;
/// </code>
/// </remarks>
[VppMessage("acl_del", 0xef34fea4)]
public partial record struct AclDel
{
    public uint AclIndex { get; init; }
}
