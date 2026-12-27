namespace Vpp.Net.Api;

/// <summary>show version response</summary>
/// <remarks>
/// vpp/api/vpe.api (VPP 26.06), CRC 0xc919bde1
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_show_version_reply {
///     u16 _vl_msg_id;
///     u32 context;
///     i32 retval;
///     u8 program[32];
///     u8 version[32];
///     u8 build_date[32];
///     u8 build_directory[256];
/// } vl_api_show_version_reply_t;
/// </code>
/// </remarks>
[VppMessage("show_version_reply", 0xc919bde1)]
public partial record struct ShowVersionReply()
{
    /// <summary>name of the program (vpe)</summary>
    [VppFixed(32)]
    public string Program { get; init; } = "";

    /// <summary>version of the program</summary>
    [VppFixed(32)]
    public string Version { get; init; } = "";

    [VppFixed(32)]
    public string BuildDate { get; init; } = "";

    /// <summary>root of the workspace where the program was built</summary>
    [VppFixed(256)]
    public string BuildDirectory { get; init; } = "";
}
