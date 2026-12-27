namespace Vpp.Net.Api;

/// <summary>vhost-user interface create request</summary>
/// <remarks>
/// plugins/vhost/vhost_user.api (VPP 26.06), CRC 0xdba1cc1d
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_create_vhost_user_if_v2 {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     bool is_server;
///     u8 sock_filename[256];
///     bool renumber;
///     bool disable_mrg_rxbuf;
///     bool disable_indirect_desc;
///     bool enable_gso;
///     bool enable_packed;
///     bool enable_event_idx;
///     u32 custom_dev_instance;
///     bool use_custom_mac;
///     vl_api_mac_address_t mac_address;
///     u8 tag[64];
/// } vl_api_create_vhost_user_if_v2_t;
/// </code>
/// </remarks>
[VppMessage("create_vhost_user_if_v2", 0xdba1cc1d, Reply = typeof(CreateVhostUserIfV2Reply))]
public partial record struct CreateVhostUserIfV2()
{
    /// <summary>our side is socket server</summary>
    public bool IsServer { get; init; }

    /// <summary>unix socket filename, used to speak with frontend</summary>
    [VppFixed(256)]
    public string SockFilename { get; init; } = "";

    /// <summary>if true, use custom_dev_instance is valid</summary>
    public bool Renumber { get; init; }

    /// <summary>disable the use of merge receive buffers</summary>
    public bool DisableMrgRxbuf { get; init; }

    /// <summary>disable the use of indirect descriptors which driver can use</summary>
    public bool DisableIndirectDesc { get; init; }

    /// <summary>enable gso support (default 0)</summary>
    public bool EnableGso { get; init; }

    /// <summary>enable packed ring support (default 0)</summary>
    public bool EnablePacked { get; init; }

    /// <summary>enable event_idx support (default 0)</summary>
    public bool EnableEventIdx { get; init; }

    /// <summary>custom device instance number</summary>
    public uint CustomDevInstance { get; init; }

    /// <summary>enable or disable the use of the provided hardware address</summary>
    public bool UseCustomMac { get; init; }

    /// <summary>hardware address to use if 'use_custom_mac' is set</summary>
    public MacAddress MacAddress { get; init; }

    [VppFixed(64)]
    public string Tag { get; init; } = "";
}
