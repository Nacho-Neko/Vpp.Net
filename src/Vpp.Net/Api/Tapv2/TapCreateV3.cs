namespace Vpp.Net.Api;

/// <summary>Initialize a new tap interface with the given parameters</summary>
/// <remarks>
/// plugins/tap/tapv2.api (VPP 26.06), CRC 0x3f3fd1df
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_tap_create_v3 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 id;
///     bool use_random_mac;
///     vl_api_mac_address_t mac_address;
///     u16 num_rx_queues;
///     u16 num_tx_queues;
///     u16 tx_ring_sz;
///     u16 rx_ring_sz;
///     bool host_mtu_set;
///     u32 host_mtu_size;
///     bool host_mac_addr_set;
///     vl_api_mac_address_t host_mac_addr;
///     bool host_ip4_prefix_set;
///     vl_api_ip4_address_with_prefix_t host_ip4_prefix;
///     bool host_ip6_prefix_set;
///     vl_api_ip6_address_with_prefix_t host_ip6_prefix;
///     bool host_ip4_gw_set;
///     vl_api_ip4_address_t host_ip4_gw;
///     bool host_ip6_gw_set;
///     vl_api_ip6_address_t host_ip6_gw;
///     vl_api_tap_flags_t tap_flags;
///     bool host_namespace_set;
///     u8 host_namespace[64];
///     bool host_if_name_set;
///     u8 host_if_name[64];
///     bool host_bridge_set;
///     u8 host_bridge[64];
///     vl_api_string_t tag;
/// } vl_api_tap_create_v3_t;
/// </code>
/// </remarks>
[VppMessage("tap_create_v3", 0x3f3fd1df, Reply = typeof(TapCreateV3Reply))]
public partial record struct TapCreateV3()
{
    /// <summary>interface id, 0xffffffff means auto</summary>
    public uint Id { get; init; } = uint.MaxValue;

    /// <summary>let the system generate a unique mac address</summary>
    public bool UseRandomMac { get; init; } = true;

    /// <summary>mac addr to assign to the interface if use_random not set</summary>
    public MacAddress MacAddress { get; init; }

    /// <summary>number of rx queues</summary>
    public ushort NumRxQueues { get; init; } = 1;

    /// <summary>number of tx queues</summary>
    public ushort NumTxQueues { get; init; } = 1;

    /// <summary>the number of entries of TX ring, optional, default is 256 entries, must be power of 2</summary>
    public ushort TxRingSz { get; init; } = 256;

    /// <summary>the number of entries of RX ring, optional, default is 256 entries, must be power of 2</summary>
    public ushort RxRingSz { get; init; } = 256;

    /// <summary>host MTU should be set</summary>
    public bool HostMtuSet { get; init; }

    /// <summary>host MTU size</summary>
    public uint HostMtuSize { get; init; }

    /// <summary>host side interface mac address should be set</summary>
    public bool HostMacAddrSet { get; init; }

    /// <summary>host side interface mac address</summary>
    public MacAddress HostMacAddr { get; init; }

    /// <summary>host IPv4 ip address should be set</summary>
    public bool HostIp4PrefixSet { get; init; }

    /// <summary>host IPv4 ip address</summary>
    public Ip4Prefix HostIp4Prefix { get; init; }

    /// <summary>host IPv6 ip address should be set</summary>
    public bool HostIp6PrefixSet { get; init; }

    /// <summary>host IPv6 ip address</summary>
    public Ip6Prefix HostIp6Prefix { get; init; }

    /// <summary>host IPv4 default gateway should be set</summary>
    public bool HostIp4GwSet { get; init; }

    /// <summary>host IPv4 default gateway</summary>
    public Ip4Address HostIp4Gw { get; init; }

    /// <summary>host IPv6 default gateway should be set</summary>
    public bool HostIp6GwSet { get; init; }

    /// <summary>host IPv6 default gateway</summary>
    public Ip6Address HostIp6Gw { get; init; }

    /// <summary>flags for the TAP interface creation</summary>
    public TapFlags TapFlags { get; init; }

    /// <summary>host namespace should be set</summary>
    public bool HostNamespaceSet { get; init; }

    /// <summary>host namespace to attach interface to</summary>
    [VppFixed(64)]
    public string HostNamespace { get; init; } = "";

    /// <summary>host side interface name should be set</summary>
    public bool HostIfNameSet { get; init; }

    /// <summary>host side interface name</summary>
    [VppFixed(64)]
    public string HostIfName { get; init; } = "";

    /// <summary>host bridge should be set</summary>
    public bool HostBridgeSet { get; init; }

    /// <summary>host bridge to attach interface to</summary>
    [VppFixed(64)]
    public string HostBridge { get; init; } = "";

    /// <summary>tag</summary>
    public string Tag { get; init; } = "";
}
