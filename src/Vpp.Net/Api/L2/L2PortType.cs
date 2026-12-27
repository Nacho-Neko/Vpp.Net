namespace Vpp.Net.Api;

/// <remarks>
/// vnet/l2/l2.api (VPP 26.06)
/// <code>
/// typedef enum {
///     L2_API_PORT_TYPE_NORMAL = 0,
///     L2_API_PORT_TYPE_BVI = 1,
///     L2_API_PORT_TYPE_UU_FWD = 2,
/// } vl_api_l2_port_type_t;
/// </code>
/// </remarks>
public enum L2PortType : uint
{
    /// <summary>L2_API_PORT_TYPE_NORMAL</summary>
    Normal = 0,
    /// <summary>L2_API_PORT_TYPE_BVI</summary>
    Bvi = 1,
    /// <summary>L2_API_PORT_TYPE_UU_FWD</summary>
    UuFwd = 2,
}
