namespace Vpp.Net.Api;

/// <summary>Delete a client registration</summary>
/// <remarks>
/// vlibmemory/memclnt.api (VPP 26.06), CRC 0x8ac76db6
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sockclnt_delete {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     u32 index;
/// } vl_api_sockclnt_delete_t;
/// </code>
/// 手写:它的回复 sockclnt_delete_reply 用 response 而不是 retval,不走一般的请求/回复;断开时发,不等回复.
/// </remarks>
[VppMessage("sockclnt_delete", 0x8ac76db6)]
internal partial record struct SockclntDelete
{
    /// <summary>index, used e.g. by API trace replay</summary>
    public uint Index { get; init; }
}
