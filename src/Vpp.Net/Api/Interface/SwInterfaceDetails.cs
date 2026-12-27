namespace Vpp.Net.Api;

/// <summary>Interface details structure (fix this)</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x6c221fc7
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_details {
///     u16 _vl_msg_id;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u32 sup_sw_if_index;
///     vl_api_mac_address_t l2_address;
///     vl_api_if_status_flags_t flags;
///     vl_api_if_type_t type;
///     vl_api_link_duplex_t link_duplex;
///     u32 link_speed;
///     u16 link_mtu;
///     u32 mtu[4];
///     u32 sub_id;
///     u8 sub_number_of_tags;
///     u16 sub_outer_vlan_id;
///     u16 sub_inner_vlan_id;
///     vl_api_sub_if_flags_t sub_if_flags;
///     u32 vtr_op;
///     u32 vtr_push_dot1q;
///     u32 vtr_tag1;
///     u32 vtr_tag2;
///     u16 outer_tag;
///     vl_api_mac_address_t b_dmac;
///     vl_api_mac_address_t b_smac;
///     u16 b_vlanid;
///     u32 i_sid;
///     u8 interface_name[64];
///     u8 interface_dev_type[64];
///     u8 tag[64];
/// } vl_api_sw_interface_details_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_details", 0x6c221fc7)]
public partial record struct SwInterfaceDetails()
{
    /// <summary>index of the interface</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>index of parent interface if any, else same as sw_if_index</summary>
    public uint SupSwIfIndex { get; init; }

    /// <summary>the interface's l2 address</summary>
    public MacAddress L2Address { get; init; }

    /// <summary>interface_status flags</summary>
    public IfStatusFlags Flags { get; init; }

    /// <summary>interface type</summary>
    public IfType Type { get; init; }

    /// <summary>1 if half duplex, 2 if full duplex</summary>
    public LinkDuplex LinkDuplex { get; init; }

    /// <summary>value in kbps</summary>
    public uint LinkSpeed { get; init; }

    public ushort LinkMtu { get; init; }

    public Mtu Mtu { get; init; }

    /// <summary>A number 0-N to uniquely identify this subif on super if</summary>
    public uint SubId { get; init; }

    /// <summary>Number of tags (0 - 2)</summary>
    public byte SubNumberOfTags { get; init; }

    public ushort SubOuterVlanId { get; init; }

    public ushort SubInnerVlanId { get; init; }

    /// <summary>sub interface flags</summary>
    public SubIfFlags SubIfFlags { get; init; }

    /// <summary>vlan tag rewrite operation</summary>
    public uint VtrOp { get; init; }

    public uint VtrPushDot1q { get; init; }

    public uint VtrTag1 { get; init; }

    public uint VtrTag2 { get; init; }

    public ushort OuterTag { get; init; }

    public MacAddress BDmac { get; init; }

    public MacAddress BSmac { get; init; }

    public ushort BVlanid { get; init; }

    public uint ISid { get; init; }

    /// <summary>name of the interface</summary>
    [VppFixed(64)]
    public string InterfaceName { get; init; } = "";

    /// <summary>device type of the interface</summary>
    [VppFixed(64)]
    public string InterfaceDevType { get; init; } = "";

    /// <summary>an ascii tag</summary>
    [VppFixed(64)]
    public string Tag { get; init; } = "";
}
