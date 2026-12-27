namespace Vpp.Net.Api;

/// <remarks>
/// vnet/interface_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     IF_API_TYPE_HARDWARE = 0,
///     IF_API_TYPE_SUB = 1,
///     IF_API_TYPE_P2P = 2,
///     IF_API_TYPE_PIPE = 3,
/// } vl_api_if_type_t;
/// </code>
/// </remarks>
public enum IfType : uint
{
    /// <summary>IF_API_TYPE_HARDWARE</summary>
    Hardware = 0,
    /// <summary>IF_API_TYPE_SUB</summary>
    Sub = 1,
    /// <summary>IF_API_TYPE_P2P</summary>
    P2p = 2,
    /// <summary>IF_API_TYPE_PIPE</summary>
    Pipe = 3,
}
