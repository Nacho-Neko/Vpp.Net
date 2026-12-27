namespace Vpp.Net.Api;

/// <summary>Create or remove named socket file for memif interfaces</summary>
/// <remarks>
/// plugins/memif/memif.api (VPP 26.06), CRC 0x34223bdf
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_memif_socket_filename_add_del_v2 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_add;
///     u32 socket_id;
///     vl_api_string_t socket_filename;
/// } vl_api_memif_socket_filename_add_del_v2_t;
/// </code>
/// </remarks>
[VppMessage("memif_socket_filename_add_del_v2", 0x34223bdf, Reply = typeof(MemifSocketFilenameAddDelV2Reply))]
public partial record struct MemifSocketFilenameAddDelV2()
{
    /// <summary>0 = remove, 1 = add association</summary>
    public bool IsAdd { get; init; }

    /// <summary>non-0 32-bit integer used to identify a socket file ~0 means autogenerate</summary>
    public uint SocketId { get; init; } = uint.MaxValue;

    /// <summary>filename of the socket to be used for connection establishment; id 0 always maps to default "/var/vpp/memif.sock"; no socket filename needed when is_add == 0. socket_filename starting with '@' will create an abstract socket in the given namespace</summary>
    public string SocketFilename { get; init; } = "";
}
