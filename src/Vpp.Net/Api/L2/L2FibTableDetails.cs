namespace Vpp.Net.Api;

/// <summary>l2 fib table details structure</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0xa44ef6b8
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_l2_fib_table_details {
///     u16 _vl_msg_id;
///     u32 context;
///     u32 bd_id;
///     vl_api_mac_address_t mac;
///     vl_api_interface_index_t sw_if_index;
///     bool static_mac;
///     bool filter_mac;
///     bool bvi_mac;
/// } vl_api_l2_fib_table_details_t;
/// </code>
/// </remarks>
[VppMessage("l2_fib_table_details", 0xa44ef6b8)]
public partial record struct L2FibTableDetails
{
    /// <summary>the l2 fib / bridge domain table id</summary>
    public uint BdId { get; init; }

    /// <summary>the entry's mac address</summary>
    public MacAddress Mac { get; init; }

    /// <summary>index of the interface</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>the entry is statically configured.</summary>
    public bool StaticMac { get; init; }

    /// <summary>the entry is a mac filter entry.</summary>
    public bool FilterMac { get; init; }

    /// <summary>the mac address is a bridge virtual interface</summary>
    public bool BviMac { get; init; }
}
