namespace Vpp.Net.Api;

/// <summary>Control ping from client to api server request</summary>
/// <remarks>
/// vlibmemory/memclnt.api (VPP 26.06), CRC 0x51077d14
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_control_ping {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
/// } vl_api_control_ping_t;
/// </code>
/// </remarks>
[VppMessage("control_ping", 0x51077d14, Reply = typeof(ControlPingReply))]
public partial record struct ControlPing;
