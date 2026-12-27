namespace Vpp.Net.Api;

/// <summary>show version</summary>
/// <remarks>
/// vpp/api/vpe.api (VPP 26.06), CRC 0x51077d14
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_show_version {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
/// } vl_api_show_version_t;
/// </code>
/// </remarks>
[VppMessage("show_version", 0x51077d14, Reply = typeof(ShowVersionReply))]
public partial record struct ShowVersion;
