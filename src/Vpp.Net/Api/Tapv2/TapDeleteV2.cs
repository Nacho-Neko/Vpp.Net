namespace Vpp.Net.Api;

/// <summary>Delete tap interface</summary>
/// <remarks>
/// plugins/tap/tapv2.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_tap_delete_v2 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_tap_delete_v2_t;
/// </code>
/// </remarks>
[VppMessage("tap_delete_v2", 0xf9e6675e)]
public partial record struct TapDeleteV2
{
    /// <summary>interface index of existing tap interface</summary>
    public uint SwIfIndex { get; init; }
}
