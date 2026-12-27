namespace Vpp.Net.Api;

/// <summary>Request all or filtered subset of sw_interface_details</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xaa610c27
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     bool name_filter_valid;
///     vl_api_string_t name_filter;
/// } vl_api_sw_interface_dump_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_dump", 0xaa610c27, Details = typeof(SwInterfaceDetails))]
public partial record struct SwInterfaceDump()
{
    /// <summary>index of the interface to dump info on, 0 or ~0 if on all TODO: Support selecting only index==0 when CSIT is ready.</summary>
    public uint SwIfIndex { get; init; } = uint.MaxValue;

    /// <summary>1 if requesting a filtered subset of records else 0 if name filter is set as valid, sw_if_index value is ignored and all interfaces are examined</summary>
    public bool NameFilterValid { get; init; }

    /// <summary>interface name substring filter. Eg. loop1 returns [loop1, loop10]</summary>
    public string NameFilter { get; init; } = "";
}
