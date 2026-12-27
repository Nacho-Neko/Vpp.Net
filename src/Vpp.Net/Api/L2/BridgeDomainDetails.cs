namespace Vpp.Net.Api;

/// <summary>L2 bridge domain operational state response</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0x0fa506fd
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_bridge_domain_details {
///     u16 _vl_msg_id;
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
///     vl_api_interface_index_t bvi_sw_if_index;
///     vl_api_interface_index_t uu_fwd_sw_if_index;
///     u32 n_sw_ifs;
///     vl_api_bridge_domain_sw_if_t sw_if_details[0];
/// } vl_api_bridge_domain_details_t;
/// </code>
/// </remarks>
[VppMessage("bridge_domain_details", 0x0fa506fd)]
public partial record struct BridgeDomainDetails()
{
    /// <summary>the bridge domain id</summary>
    public uint BdId { get; init; }

    /// <summary>bcast/mcast flooding state on all interfaces in the bd</summary>
    public bool Flood { get; init; }

    /// <summary>unknown unicast flooding state on all interfaces in the bd</summary>
    public bool UuFlood { get; init; }

    /// <summary>forwarding state on all interfaces in the bd</summary>
    public bool Forward { get; init; }

    /// <summary>learning state on all interfaces in the bd</summary>
    public bool Learn { get; init; }

    /// <summary>arp termination state on all interfaces in the bd</summary>
    public bool ArpTerm { get; init; }

    /// <summary>arp unicast forwarding state on all interfaces in the bd</summary>
    public bool ArpUfwd { get; init; }

    /// <summary>mac aging time in min, 0 for disabled</summary>
    public byte MacAge { get; init; }

    /// <summary>optional textual tag for the bridge domain</summary>
    [VppFixed(64)]
    public string BdTag { get; init; } = "";

    public uint BviSwIfIndex { get; init; }

    public uint UuFwdSwIfIndex { get; init; }

    [VppVector(sizeof(uint))]
    public BridgeDomainSwIf[] SwIfDetails { get; init; } = [];
}
