namespace Vpp.Net.Api;

/// <summary>Classify add / del session request</summary>
/// <remarks>
/// vnet/classify/classify.api (VPP 26.06), CRC 0xf20879f0
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_classify_add_del_session {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     u32 table_index;
///     u32 hit_next_index;
///     u32 opaque_index;
///     i32 advance;
///     vl_api_classify_action_t action;
///     u32 metadata;
///     u32 match_len;
///     u8 match[0];
/// } vl_api_classify_add_del_session_t;
/// </code>
/// </remarks>
[VppMessage("classify_add_del_session", 0xf20879f0)]
public partial record struct ClassifyAddDelSession()
{
    /// <summary>add session if non-zero, else delete</summary>
    public bool IsAdd { get; init; }

    /// <summary>index of the table to add/del the session, required</summary>
    public uint TableIndex { get; init; }

    /// <summary>for add, hit_next_index of new session, required</summary>
    public uint HitNextIndex { get; init; } = uint.MaxValue;

    /// <summary>for add, opaque_index of new session</summary>
    public uint OpaqueIndex { get; init; } = uint.MaxValue;

    /// <summary>for add, advance value for session</summary>
    public int Advance { get; init; }

    /// <summary>0: no action (by default) metadata is not used. 1: Classified IP packets will be looked up from the specified ipv4 fib table (configured by metadata as VRF id). Only valid for L3 input ACL node 2: Classified IP packets will be looked up from the specified ipv6 fib table (configured by metadata as VRF id). Only valid for L3 input ACL node 3: Classified packet will be steered to source routing policy of given index (in metadata). This is only valid for IPv6 packets redirected to a source routing node.</summary>
    public ClassifyAction Action { get; init; }

    /// <summary>valid only if action != 0 VRF id if action is 1 or 2. sr policy index if action is 3.</summary>
    public uint Metadata { get; init; }

    /// <summary>for add, match value for session, required, needs to include bytes in front with length of skip_n_vectors of target table times sizeof (u32x4) (values of those bytes will be ignored)</summary>
    [VppVector(sizeof(uint))]
    public byte[] Match { get; init; } = [];
}
