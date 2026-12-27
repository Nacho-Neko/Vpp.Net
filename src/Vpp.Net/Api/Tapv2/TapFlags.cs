namespace Vpp.Net.Api;

/// <remarks>
/// plugins/tap/tapv2.api (VPP 26.06)
/// <code>
/// typedef enum {
///     TAP_API_FLAG_GSO = 1,
///     TAP_API_FLAG_CSUM_OFFLOAD = 2,
///     TAP_API_FLAG_PERSIST = 4,
///     TAP_API_FLAG_ATTACH = 8,
///     TAP_API_FLAG_TUN = 16,
///     TAP_API_FLAG_GRO_COALESCE = 32,
///     TAP_API_FLAG_PACKED = 64,
///     TAP_API_FLAG_IN_ORDER = 128,
///     TAP_API_FLAG_CONSISTENT_QP = 256,
/// } vl_api_tap_flags_t;
/// </code>
/// </remarks>
public enum TapFlags : uint
{
    /// <summary>TAP_API_FLAG_GSO</summary>
    Gso = 1,
    /// <summary>TAP_API_FLAG_CSUM_OFFLOAD</summary>
    CsumOffload = 2,
    /// <summary>TAP_API_FLAG_PERSIST</summary>
    Persist = 4,
    /// <summary>TAP_API_FLAG_ATTACH</summary>
    Attach = 8,
    /// <summary>TAP_API_FLAG_TUN</summary>
    Tun = 16,
    /// <summary>TAP_API_FLAG_GRO_COALESCE</summary>
    GroCoalesce = 32,
    /// <summary>TAP_API_FLAG_PACKED</summary>
    Packed = 64,
    /// <summary>TAP_API_FLAG_IN_ORDER</summary>
    InOrder = 128,
    /// <summary>TAP_API_FLAG_CONSISTENT_QP</summary>
    ConsistentQp = 256,
}
