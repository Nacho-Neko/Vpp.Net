namespace Vpp.Net.Api;

/// <summary>Add/Delete classification table response</summary>
/// <remarks>
/// vnet/classify/classify.api (VPP 26.06), CRC 0x05486349
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_classify_add_del_table_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u32 new_table_index;
///     u32 skip_n_vectors;
///     u32 match_n_vectors;
/// } vl_api_classify_add_del_table_reply_t;
/// </code>
/// </remarks>
[VppMessage("classify_add_del_table_reply", 0x05486349)]
public partial record struct ClassifyAddDelTableReply
{
    /// <summary>for add, returned index of the new table</summary>
    public uint NewTableIndex { get; init; }

    /// <summary>for add, returned value of skip_n_vectors in table</summary>
    public uint SkipNVectors { get; init; }

    /// <summary>for add, returned value of match_n_vectors in table</summary>
    public uint MatchNVectors { get; init; }
}
