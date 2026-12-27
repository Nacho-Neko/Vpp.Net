namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0xac407b0c
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_add_replace_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     u32 acl_index;
///     i32 retval;
/// } vl_api_acl_add_replace_reply_t;
/// </code>
/// </remarks>
[VppMessage("acl_add_replace_reply", 0xac407b0c)]
public partial record struct AclAddReplaceReply
{
    public uint AclIndex { get; init; }

    public int Retval { get; init; }
}
