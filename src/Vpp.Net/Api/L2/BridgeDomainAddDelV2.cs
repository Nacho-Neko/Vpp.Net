namespace Vpp.Net.Api;

/// <summary>L2 bridge domain add delete request version 2</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0x600b7170
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_bridge_domain_add_del_v2 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 bd_id;
///     bool flood;
///     bool uu_flood;
///     bool forward;
///     bool learn;
///     bool arp_term;
///     bool arp_ufwd;
///     u8 mac_age;
///     u8 bd_tag[64];
///     bool is_add;
/// } vl_api_bridge_domain_add_del_v2_t;
/// </code>
/// </remarks>
[VppMessage("bridge_domain_add_del_v2", 0x600b7170, Reply = typeof(BridgeDomainAddDelV2Reply))]
public partial record struct BridgeDomainAddDelV2()
{
    /// <summary>if the id == ~0 creates a bridge domain with an unused id if the id != ~0 the id of the bridge domain to create/delete</summary>
    public uint BdId { get; init; }

    /// <summary>enable/disable bcast/mcast flooding in the bd</summary>
    public bool Flood { get; init; }

    /// <summary>enable/disable unknown unicast flood in the bd</summary>
    public bool UuFlood { get; init; }

    /// <summary>enable/disable forwarding on all interfaces in the bd</summary>
    public bool Forward { get; init; }

    /// <summary>enable/disable learning on all interfaces in the bd</summary>
    public bool Learn { get; init; }

    /// <summary>enable/disable arp termination in the bd</summary>
    public bool ArpTerm { get; init; }

    /// <summary>enable/disable arp unicast forwarding in the bd</summary>
    public bool ArpUfwd { get; init; }

    /// <summary>mac aging time in min, 0 for disabled</summary>
    public byte MacAge { get; init; }

    [VppFixed(64)]
    public string BdTag { get; init; } = "";

    /// <summary>add or delete flag</summary>
    public bool IsAdd { get; init; } = true;
}
