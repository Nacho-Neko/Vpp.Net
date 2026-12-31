namespace Vpp.Net.Api;

/// <summary>Create a pipe between two interfaces</summary>
/// <remarks>
/// vnet/devices/pipe/pipe.api (VPP 26.06), CRC 0xbb263bd3
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_pipe_create {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_specified;
///     u32 user_instance;
/// } vl_api_pipe_create_t;
/// </code>
/// </remarks>
[VppMessage("pipe_create", 0xbb263bd3, Reply = typeof(PipeCreateReply))]
public partial record struct PipeCreate
{
    /// <summary>if non-0, a specific user_instance is being requested</summary>
    public bool IsSpecified { get; init; }

    /// <summary>requested instance, ~0 =&gt; dynamically allocate</summary>
    public uint UserInstance { get; init; }
}
