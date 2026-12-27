namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl.api (VPP 26.06), CRC 0x95babae0
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_details {
///     u16 _vl_msg_id;
///     u32 context;
///     u32 acl_index;
///     u8 tag[64];
///     u32 count;
///     vl_api_acl_rule_t r[0];
/// } vl_api_acl_details_t;
/// </code>
/// </remarks>
[VppMessage("acl_details", 0x95babae0)]
public partial record struct AclDetails()
{
    public uint AclIndex { get; init; }

    [VppFixed(64)]
    public string Tag { get; init; } = "";

    [VppVector(sizeof(uint))]
    public AclRule[] R { get; init; } = [];
}
