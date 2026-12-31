namespace Vpp.Net.Api;

/// <summary>Reply for pipe create</summary>
/// <remarks>
/// vnet/devices/pipe/pipe.api (VPP 26.06), CRC 0xb7ce310c
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_pipe_create_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     vl_api_interface_index_t sw_if_index;
///     vl_api_interface_index_t pipe_sw_if_index[2];
/// } vl_api_pipe_create_reply_t;
/// </code>
/// </remarks>
[VppMessage("pipe_create_reply", 0xb7ce310c)]
public partial record struct PipeCreateReply
{
    /// <summary>the parent interface; used for deleting the pipe</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>the two SW indices that form the ends of the pipe</summary>
    public PipeEnds PipeSwIfIndex { get; init; }
}
