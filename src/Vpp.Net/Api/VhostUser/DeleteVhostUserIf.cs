namespace Vpp.Net.Api;

/// <summary>vhost-user interface delete request</summary>
/// <remarks>
/// plugins/vhost/vhost_user.api (VPP 26.06), CRC 0xf9e6675e
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_delete_vhost_user_if {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
/// } vl_api_delete_vhost_user_if_t;
/// </code>
/// </remarks>
[VppMessage("delete_vhost_user_if", 0xf9e6675e)]
public partial record struct DeleteVhostUserIf
{
    public uint SwIfIndex { get; init; }
}
