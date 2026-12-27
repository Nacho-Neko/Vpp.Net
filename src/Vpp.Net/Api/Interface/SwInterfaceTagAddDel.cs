namespace Vpp.Net.Api;

/// <summary>Set / clear software interface tag</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x426f8bc1
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_tag_add_del {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     vl_api_interface_index_t sw_if_index;
///     u8 tag[64];
/// } vl_api_sw_interface_tag_add_del_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_tag_add_del", 0x426f8bc1)]
public partial record struct SwInterfaceTagAddDel()
{
    public bool IsAdd { get; init; }

    /// <summary>the interface</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>an ascii tag</summary>
    [VppFixed(64)]
    public string Tag { get; init; } = "";
}
