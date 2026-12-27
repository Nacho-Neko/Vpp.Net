namespace Vpp.Net.Api;

/// <summary>FIB path</summary>
/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_fib_path {
///     u32 sw_if_index;
///     u32 table_id;
///     u32 rpf_id;
///     u8 weight;
///     u8 preference;
///     vl_api_fib_path_type_t type;
///     vl_api_fib_path_flags_t flags;
///     vl_api_fib_path_nh_proto_t proto;
///     vl_api_fib_path_nh_t nh;
///     u8 n_labels;
///     vl_api_fib_mpls_label_t label_stack[16];
/// } vl_api_fib_path_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct FibPath()
{
    /// <summary>index of the interface</summary>
    public uint SwIfIndex { get; init; }

    /// <summary>The table ID in which to find the next-hop address (for recursive routes, i.e. when the interface is not given)</summary>
    public uint TableId { get; init; }

    public uint RpfId { get; init; }

    /// <summary>The weight, for UCMP</summary>
    public byte Weight { get; init; }

    /// <summary>The preference of the path. lowest preference is preferred</summary>
    public byte Preference { get; init; }

    /// <summary>the path type</summary>
    public FibPathType Type { get; init; }

    /// <summary>path flags</summary>
    public FibPathFlags Flags { get; init; }

    /// <summary>protocol that describes the next-hop address</summary>
    public FibPathNhProto Proto { get; init; }

    /// <summary>the next-hop/net resolving object</summary>
    public FibPathNh Nh { get; init; }

    /// <summary>the number of labels present in the stack</summary>
    public byte NLabels { get; init; }

    /// <summary>a stack of MPLS labels</summary>
    [VppFixed(16)]
    public FibMplsLabel[] LabelStack { get; init; } = [];
}
