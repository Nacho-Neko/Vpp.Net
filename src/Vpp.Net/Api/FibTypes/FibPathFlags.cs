namespace Vpp.Net.Api;

/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     FIB_API_PATH_FLAG_NONE = 0,
///     FIB_API_PATH_FLAG_RESOLVE_VIA_ATTACHED = 1,
///     FIB_API_PATH_FLAG_RESOLVE_VIA_HOST = 2,
///     FIB_API_PATH_FLAG_POP_PW_CW = 4,
/// } vl_api_fib_path_flags_t;
/// </code>
/// </remarks>
public enum FibPathFlags : uint
{
    /// <summary>FIB_API_PATH_FLAG_NONE</summary>
    None = 0,
    /// <summary>FIB_API_PATH_FLAG_RESOLVE_VIA_ATTACHED</summary>
    ResolveViaAttached = 1,
    /// <summary>FIB_API_PATH_FLAG_RESOLVE_VIA_HOST</summary>
    ResolveViaHost = 2,
    /// <summary>FIB_API_PATH_FLAG_POP_PW_CW</summary>
    PopPwCw = 4,
}
