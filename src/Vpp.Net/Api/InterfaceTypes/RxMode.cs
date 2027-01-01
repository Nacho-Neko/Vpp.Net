namespace Vpp.Net.Api;

/// <remarks>
/// vnet/interface_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     RX_MODE_API_UNKNOWN = 0,
///     RX_MODE_API_POLLING = 1,
///     RX_MODE_API_INTERRUPT = 2,
///     RX_MODE_API_ADAPTIVE = 3,
///     RX_MODE_API_DEFAULT = 4,
/// } vl_api_rx_mode_t;
/// </code>
/// </remarks>
public enum RxMode : uint
{
    /// <summary>RX_MODE_API_UNKNOWN</summary>
    Unknown = 0,
    /// <summary>RX_MODE_API_POLLING</summary>
    Polling = 1,
    /// <summary>RX_MODE_API_INTERRUPT</summary>
    Interrupt = 2,
    /// <summary>RX_MODE_API_ADAPTIVE</summary>
    Adaptive = 3,
    /// <summary>RX_MODE_API_DEFAULT</summary>
    Default = 4,
}
