namespace Vpp.Net.Api;

/// <summary>Set flags on the interface</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xf5aec1b8
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_set_flags {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     vl_api_if_status_flags_t flags;
/// } vl_api_sw_interface_set_flags_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_set_flags", 0xf5aec1b8)]
public partial record struct SwInterfaceSetFlags
{
    /// <summary>index of the interface to set flags on</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>interface_status flags (only IF_STATUS_API_FLAG_ADMIN_UP used in config)</summary>
    public IfStatusFlags Flags { get; init; }
}
