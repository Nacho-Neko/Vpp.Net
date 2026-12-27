namespace Vpp.Net.Api;

/// <remarks>
/// vnet/classify/classify.api (VPP 26.06)
/// <code>
/// typedef enum __attribute__((packed)) {
///     CLASSIFY_API_ACTION_NONE = 0,
///     CLASSIFY_API_ACTION_SET_IP4_FIB_INDEX = 1,
///     CLASSIFY_API_ACTION_SET_IP6_FIB_INDEX = 2,
///     CLASSIFY_API_ACTION_SET_METADATA = 3,
/// } vl_api_classify_action_t;
/// </code>
/// </remarks>
public enum ClassifyAction : byte
{
    /// <summary>CLASSIFY_API_ACTION_NONE</summary>
    None = 0,
    /// <summary>CLASSIFY_API_ACTION_SET_IP4_FIB_INDEX</summary>
    SetIp4FibIndex = 1,
    /// <summary>CLASSIFY_API_ACTION_SET_IP6_FIB_INDEX</summary>
    SetIp6FibIndex = 2,
    /// <summary>CLASSIFY_API_ACTION_SET_METADATA</summary>
    SetMetadata = 3,
}
