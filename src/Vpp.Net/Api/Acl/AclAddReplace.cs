namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0xee5c2f18
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_add_replace {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 acl_index;
///     u8 tag[64];
///     u32 count;
///     vl_api_acl_rule_t r[0];
/// } vl_api_acl_add_replace_t;
/// </code>
/// </remarks>
[VppMessage("acl_add_replace", 0xee5c2f18, Reply = typeof(AclAddReplaceReply))]
public partial record struct AclAddReplace()
{
    public uint AclIndex { get; init; }

    [VppFixed(64)]
    public string Tag { get; init; } = "";

    [VppVector(sizeof(uint))]
    public AclRule[] R { get; init; } = [];
}
