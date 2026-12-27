namespace Vpp.Net.Api;

/// <remarks>
/// plugins/memif/memif.api (VPP 26.06)
/// <code>
/// typedef enum {
///     MEMIF_MODE_API_ETHERNET = 0,
///     MEMIF_MODE_API_IP = 1,
///     MEMIF_MODE_API_PUNT_INJECT = 2,
/// } vl_api_memif_mode_t;
/// </code>
/// </remarks>
public enum MemifMode : uint
{
    /// <summary>MEMIF_MODE_API_ETHERNET</summary>
    Ethernet = 0,
    /// <summary>MEMIF_MODE_API_IP</summary>
    Ip = 1,
    /// <summary>MEMIF_MODE_API_PUNT_INJECT</summary>
    PuntInject = 2,
}
