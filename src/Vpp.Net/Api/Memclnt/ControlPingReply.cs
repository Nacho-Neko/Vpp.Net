namespace Vpp.Net.Api;

/// <summary>Control ping from the client to the server response</summary>
/// <remarks>
/// vlibmemory/memclnt.api (VPP 26.06), CRC 0xf6b0b8ca
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_control_ping_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u32 client_index;
///     u32 vpe_pid;
/// } vl_api_control_ping_reply_t;
/// </code>
/// </remarks>
[VppMessage("control_ping_reply", 0xf6b0b8ca)]
public partial record struct ControlPingReply
{
    /// <summary>opaque cookie to identify the sender</summary>
    public uint ClientIndex { get; init; }

    /// <summary>the pid of the vpe, returned by the server</summary>
    public uint VpePid { get; init; }
}
