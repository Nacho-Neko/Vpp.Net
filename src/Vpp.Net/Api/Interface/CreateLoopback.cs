namespace Vpp.Net.Api;

/// <summary>Create loopback interface request</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0x42bb5d22
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_create_loopback {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_mac_address_t mac_address;
/// } vl_api_create_loopback_t;
/// </code>
/// </remarks>
[VppMessage("create_loopback", 0x42bb5d22, Reply = typeof(CreateLoopbackReply))]
public partial record struct CreateLoopback
{
    /// <summary>mac addr to assign to the interface if none-zero</summary>
    public MacAddress MacAddress { get; init; }
}
