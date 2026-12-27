namespace Vpp.Net.Api;

/// <summary>MPLS label</summary>
/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_fib_mpls_label {
///     u8 is_uniform;
///     u32 label;
///     u8 ttl;
///     u8 exp;
/// } vl_api_fib_mpls_label_t;
/// </code>
/// </remarks>
[VppType]
public partial record struct FibMplsLabel
{
    public byte IsUniform { get; init; }

    public uint Label { get; init; }

    public byte Ttl { get; init; }

    public byte Exp { get; init; }
}
