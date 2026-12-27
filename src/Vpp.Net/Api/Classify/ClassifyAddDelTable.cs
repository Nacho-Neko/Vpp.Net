namespace Vpp.Net.Api;

/// <summary>Add/Delete classification table request</summary>
/// <remarks>
/// vnet/classify/classify.api (VPP 26.06), CRC 0x6849e39e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_classify_add_del_table {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     bool del_chain;
///     u32 table_index;
///     u32 nbuckets;
///     u32 memory_size;
///     u32 skip_n_vectors;
///     u32 match_n_vectors;
///     u32 next_table_index;
///     u32 miss_next_index;
///     u8 current_data_flag;
///     i16 current_data_offset;
///     u32 mask_len;
///     u8 mask[0];
/// } vl_api_classify_add_del_table_t;
/// </code>
/// </remarks>
[VppMessage("classify_add_del_table", 0x6849e39e, Reply = typeof(ClassifyAddDelTableReply))]
public partial record struct ClassifyAddDelTable()
{
    /// <summary>if non-zero add the table, else delete it</summary>
    public bool IsAdd { get; init; }

    /// <summary>if non-zero delete the whole chain of tables</summary>
    public bool DelChain { get; init; }

    /// <summary>if add, returns index of the created table, else specifies the table to delete</summary>
    public uint TableIndex { get; init; } = uint.MaxValue;

    /// <summary>number of buckets when adding a table</summary>
    public uint Nbuckets { get; init; } = 2;

    /// <summary>memory size when adding a table</summary>
    public uint MemorySize { get; init; } = 2097152;

    public uint SkipNVectors { get; init; }

    /// <summary>number of match vectors</summary>
    public uint MatchNVectors { get; init; } = 1;

    /// <summary>index of next table</summary>
    public uint NextTableIndex { get; init; } = uint.MaxValue;

    /// <summary>index of miss table</summary>
    public uint MissNextIndex { get; init; } = uint.MaxValue;

    /// <summary>option to use current node's packet payload as the starting point from where packets are classified, This option is only valid for L2/L3 input ACL for now. 0: by default, classify data from the buffer's start location 1: classify packets from VPP node’s current data pointer</summary>
    public byte CurrentDataFlag { get; init; }

    /// <summary>a signed value to shift the start location of the packet to be classified For example, if input IP ACL node is used, L2 header’s first byte can be accessible by configuring current_data_offset to -14 if there is no vlan tag. This is valid only if current_data_flag is set to 1.</summary>
    public short CurrentDataOffset { get; init; }

    /// <summary>match mask</summary>
    [VppVector(sizeof(uint))]
    public byte[] Mask { get; init; } = [];
}
