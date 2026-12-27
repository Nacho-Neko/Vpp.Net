namespace Vpp.Net.Api;

/// <summary>Delete memory interface</summary>
/// <remarks>
/// plugins/memif/memif.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_memif_delete {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_memif_delete_t;
/// </code>
/// </remarks>
[VppMessage("memif_delete", 0xf9e6675e)]
public partial record struct MemifDelete
{
    /// <summary>software index of the interface to delete</summary>
    public uint SwIfIndex { get; init; }
}
