namespace Vpp.Net.Api;

/// <summary>Delete loopback interface request</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_delete_loopback {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_delete_loopback_t;
/// </code>
/// </remarks>
[VppMessage("delete_loopback", 0xf9e6675e)]
public partial record struct DeleteLoopback
{
    /// <summary>sw index of the interface that was created</summary>
    public uint SwIfIndex { get; init; }
}
