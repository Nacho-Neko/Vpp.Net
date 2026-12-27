namespace Vpp.Net.Api;

/// <summary>L2 bridge domain add delete version 2 response</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0xfcb1e980
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_bridge_domain_add_del_v2_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u32 bd_id;
/// } vl_api_bridge_domain_add_del_v2_reply_t;
/// </code>
/// </remarks>
[VppMessage("bridge_domain_add_del_v2_reply", 0xfcb1e980)]
public partial record struct BridgeDomainAddDelV2Reply
{
    public uint BdId { get; init; }
}
