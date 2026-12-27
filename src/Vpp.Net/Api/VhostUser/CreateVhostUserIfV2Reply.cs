namespace Vpp.Net.Api;

/// <summary>vhost-user interface create response</summary>
/// <remarks>
/// plugins/vhost/vhost_user.api (VPP 26.06), CRC 0x5383d31f
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_create_vhost_user_if_v2_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_create_vhost_user_if_v2_reply_t;
/// </code>
/// </remarks>
[VppMessage("create_vhost_user_if_v2_reply", 0x5383d31f)]
public partial record struct CreateVhostUserIfV2Reply
{
    /// <summary>interface the operation is applied to</summary>
    public uint SwIfIndex { get; init; }
}
