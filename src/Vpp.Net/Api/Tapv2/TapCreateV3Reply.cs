namespace Vpp.Net.Api;

/// <summary>Reply for tap create reply</summary>
/// <remarks>
/// plugins/tap/tapv2.api (VPP 26.06), CRC 0x5383d31f
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_tap_create_v3_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_tap_create_v3_reply_t;
/// </code>
/// </remarks>
[VppMessage("tap_create_v3_reply", 0x5383d31f)]
public partial record struct TapCreateV3Reply
{
    /// <summary>software index allocated for the new tap interface</summary>
    public uint SwIfIndex { get; init; }
}
