namespace Vpp.Net.Api;

/// <summary>Delete pipe interface</summary>
/// <remarks>
/// vnet/devices/pipe/pipe.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_pipe_delete {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_pipe_delete_t;
/// </code>
/// </remarks>
[VppMessage("pipe_delete", 0xf9e6675e)]
public partial record struct PipeDelete
{
    /// <summary>the parent interface of the pipe</summary>
    public uint SwIfIndex { get; init; }
}
