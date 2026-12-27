namespace Vpp.Net.Api;

/// <summary>Create memory interface response</summary>
/// <remarks>
/// plugins/memif/memif.api (VPP 26.06), CRC 0x5383d31f
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_memif_create_v2_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_memif_create_v2_reply_t;
/// </code>
/// </remarks>
[VppMessage("memif_create_v2_reply", 0x5383d31f)]
public partial record struct MemifCreateV2Reply
{
    /// <summary>software index of the newly created interface</summary>
    public uint SwIfIndex { get; init; }
}
