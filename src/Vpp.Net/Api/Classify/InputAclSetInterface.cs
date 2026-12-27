namespace Vpp.Net.Api;

/// <summary>Set/unset input ACL interface</summary>
/// <remarks>
/// vnet/classify/classify.api (VPP 26.06), CRC 0xde7ad708
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_input_acl_set_interface {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     u32 ip4_table_index;
///     u32 ip6_table_index;
///     u32 l2_table_index;
///     bool is_add;
/// } vl_api_input_acl_set_interface_t;
/// </code>
/// </remarks>
[VppMessage("input_acl_set_interface", 0xde7ad708)]
public partial record struct InputAclSetInterface
{
    /// <summary>interface to set/unset input ACL</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>ip4 classify table index (~0 for skip)</summary>
    public uint Ip4TableIndex { get; init; }

    /// <summary>ip6 classify table index (~0 for skip)</summary>
    public uint Ip6TableIndex { get; init; }

    /// <summary>l2 classify table index (~0 for skip)</summary>
    public uint L2TableIndex { get; init; }

    /// <summary>Set input ACL if non-zero, else unset Note: User is recommended to use just one valid table_index per call. (ip4_table_index, ip6_table_index, or l2_table_index)</summary>
    public bool IsAdd { get; init; }
}
