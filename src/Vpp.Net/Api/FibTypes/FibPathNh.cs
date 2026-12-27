namespace Vpp.Net.Api;

/// <summary>A description of the 'next-hop' for a path * this can be something that needs resolving like an IP address * (into an adjacency or another FIB entry) or the index of another * VPP object that was previously created (i.e. a UDP encap object)</summary>
/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_fib_path_nh {
///     vl_api_address_union_t address;
///     u32 via_label;
///     u32 obj_id;
///     u32 classify_table_index;
/// } vl_api_fib_path_nh_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct FibPathNh
{
    public AddressUnion Address { get; init; }

    public uint ViaLabel { get; init; }

    public uint ObjId { get; init; }

    public uint ClassifyTableIndex { get; init; }
}
