namespace Vpp.Net.Api;

/// <summary>Create loopback interface response</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x5383d31f
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_create_loopback_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_create_loopback_reply_t;
/// </code>
/// </remarks>
[VppMessage("create_loopback_reply", 0x5383d31f)]
public partial record struct CreateLoopbackReply
{
    /// <summary>sw index of the interface that was created</summary>
    public uint SwIfIndex { get; init; }
}
