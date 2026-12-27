namespace Vpp.Net.Api;

/// <summary>Create or delete a VXLAN tunnel</summary>
/// <remarks>
/// plugins/vxlan/vxlan.api (VPP 26.06), CRC 0x0072b037
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_vxlan_add_del_tunnel_v3 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     u32 instance;
///     vl_api_address_t src_address;
///     vl_api_address_t dst_address;
///     u16 src_port;
///     u16 dst_port;
///     vl_api_interface_index_t mcast_sw_if_index;
///     u32 encap_vrf_id;
///     u32 decap_next_index;
///     u32 vni;
///     bool is_l3;
/// } vl_api_vxlan_add_del_tunnel_v3_t;
/// </code>
/// </remarks>
[VppMessage("vxlan_add_del_tunnel_v3", 0x0072b037, Reply = typeof(VxlanAddDelTunnelV3Reply))]
public partial record struct VxlanAddDelTunnelV3()
{
    /// <summary>Use 1 to create the tunnel, 0 to remove it</summary>
    public bool IsAdd { get; init; } = true;

    /// <summary>optional unique custom device instance, else ~0.</summary>
    public uint Instance { get; init; } = uint.MaxValue;

    /// <summary>Source IP address</summary>
    public Address SrcAddress { get; init; }

    /// <summary>Destination IP address, can be multicast</summary>
    public Address DstAddress { get; init; }

    /// <summary>Source UDP port. It is not included in sent packets. Used only for port registration</summary>
    public ushort SrcPort { get; init; }

    /// <summary>Destination UDP port</summary>
    public ushort DstPort { get; init; }

    /// <summary>Interface for multicast destination</summary>
    public uint McastSwIfIndex { get; init; }

    /// <summary>Encap route table FIB index</summary>
    public uint EncapVrfId { get; init; }

    /// <summary>index of decap next graph node</summary>
    public uint DecapNextIndex { get; init; }

    /// <summary>The VXLAN Network Identifier, uint24</summary>
    public uint Vni { get; init; }

    /// <summary>if true, create the interface in L3 mode, w/o MAC</summary>
    public bool IsL3 { get; init; }
}
