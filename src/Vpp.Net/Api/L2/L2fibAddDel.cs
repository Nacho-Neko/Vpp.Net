namespace Vpp.Net.Api;

/// <summary>L2 FIB add entry request</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0xeddda487
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_l2fib_add_del {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_mac_address_t mac;
///     u32 bd_id;
///     vl_api_interface_index_t sw_if_index;
///     bool is_add;
///     bool static_mac;
///     bool filter_mac;
///     bool bvi_mac;
/// } vl_api_l2fib_add_del_t;
/// </code>
/// </remarks>
[VppMessage("l2fib_add_del", 0xeddda487)]
public partial record struct L2fibAddDel()
{
    /// <summary>the entry's mac address</summary>
    public MacAddress Mac { get; init; }

    /// <summary>the entry's bridge domain id</summary>
    public uint BdId { get; init; }

    /// <summary>the interface</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>If non zero add the entry, else delete it</summary>
    public bool IsAdd { get; init; } = true;

    public bool StaticMac { get; init; }

    public bool FilterMac { get; init; }

    public bool BviMac { get; init; }
}
