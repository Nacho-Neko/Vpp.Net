namespace Vpp.Net.Api;

/// <summary>Create memory interface socket file response</summary>
/// <remarks>
/// plugins/memif/memif.api (VPP 26.06), CRC 0x9f29bdb9
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_memif_socket_filename_add_del_v2_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u32 socket_id;
/// } vl_api_memif_socket_filename_add_del_v2_reply_t;
/// </code>
/// </remarks>
[VppMessage("memif_socket_filename_add_del_v2_reply", 0x9f29bdb9)]
public partial record struct MemifSocketFilenameAddDelV2Reply
{
    /// <summary>non-0 32-bit integer used to identify a socket file</summary>
    public uint SocketId { get; init; }
}
