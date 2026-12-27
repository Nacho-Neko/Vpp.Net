namespace Vpp.Net.Api;

/// <summary>Dump l2 fib (aka bridge domain) table</summary>
/// <remarks>
/// vnet/l2/l2.api (VPP 26.06), CRC 0xc25fdce6
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_l2_fib_table_dump {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 bd_id;
/// } vl_api_l2_fib_table_dump_t;
/// </code>
/// </remarks>
[VppMessage("l2_fib_table_dump", 0xc25fdce6, Details = typeof(L2FibTableDetails))]
public partial record struct L2FibTableDump
{
    /// <summary>the l2 fib / bridge domain table identifier</summary>
    public uint BdId { get; init; }
}
