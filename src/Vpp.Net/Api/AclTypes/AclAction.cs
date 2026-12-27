namespace Vpp.Net.Api;

/// <remarks>
/// plugins/acl/acl_types.api (VPP 26.06)
/// <code>
/// typedef enum __attribute__((packed)) {
///     ACL_ACTION_API_DENY = 0,
///     ACL_ACTION_API_PERMIT = 1,
///     ACL_ACTION_API_PERMIT_REFLECT = 2,
/// } vl_api_acl_action_t;
/// </code>
/// </remarks>
public enum AclAction : byte
{
    /// <summary>ACL_ACTION_API_DENY</summary>
    Deny = 0,
    /// <summary>ACL_ACTION_API_PERMIT</summary>
    Permit = 1,
    /// <summary>ACL_ACTION_API_PERMIT_REFLECT</summary>
    PermitReflect = 2,
}
