namespace Vpp.Net.Api;

/// <remarks>
/// vnet/interface_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     IF_STATUS_API_FLAG_ADMIN_UP = 1,
///     IF_STATUS_API_FLAG_LINK_UP = 2,
/// } vl_api_if_status_flags_t;
/// </code>
/// </remarks>
public enum IfStatusFlags : uint
{
    /// <summary>IF_STATUS_API_FLAG_ADMIN_UP</summary>
    AdminUp = 1,
    /// <summary>IF_STATUS_API_FLAG_LINK_UP</summary>
    LinkUp = 2,
}
