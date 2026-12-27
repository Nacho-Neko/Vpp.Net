namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_acl_rule {
///     vl_api_acl_action_t is_permit;
///     vl_api_prefix_t src_prefix;
///     vl_api_prefix_t dst_prefix;
///     vl_api_ip_proto_t proto;
///     u16 srcport_or_icmptype_first;
///     u16 srcport_or_icmptype_last;
///     u16 dstport_or_icmpcode_first;
///     u16 dstport_or_icmpcode_last;
///     u8 tcp_flags_mask;
///     u8 tcp_flags_value;
/// } vl_api_acl_rule_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct AclRule
{
    public AclAction IsPermit { get; init; }

    public Prefix SrcPrefix { get; init; }

    public Prefix DstPrefix { get; init; }

    public IpProto Proto { get; init; }

    public ushort SrcportOrIcmptypeFirst { get; init; }

    public ushort SrcportOrIcmptypeLast { get; init; }

    public ushort DstportOrIcmpcodeFirst { get; init; }

    public ushort DstportOrIcmpcodeLast { get; init; }

    public byte TcpFlagsMask { get; init; }

    public byte TcpFlagsValue { get; init; }
}
