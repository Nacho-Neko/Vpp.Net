namespace Vpp.Net.Api;

/// <summary>Set/unset the classification table for an interface request</summary>
/// <remarks>
/// vnet/classify/classify.api (VPP 26.06), CRC 0xe0b097c7
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_classify_set_interface_ip_table {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_ipv6;
///     vl_api_interface_index_t sw_if_index;
///     u32 table_index;
/// } vl_api_classify_set_interface_ip_table_t;
/// </code>
/// </remarks>
[VppMessage("classify_set_interface_ip_table", 0xe0b097c7)]
public partial record struct ClassifySetInterfaceIpTable
{
    /// <summary>ipv6 if non-zero, else ipv4</summary>
    public bool IsIpv6 { get; init; }

    /// <summary>interface to associate with the table</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>index of the table, if ~0 unset the table</summary>
    public uint TableIndex { get; init; }
}
