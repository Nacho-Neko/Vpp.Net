namespace Vpp.Net.Api;

/// <remarks>
/// plugins/memif/memif.api (VPP 26.06)
/// <code>
/// typedef enum {
///     MEMIF_ROLE_API_MASTER = 0,
///     MEMIF_ROLE_API_SLAVE = 1,
/// } vl_api_memif_role_t;
/// </code>
/// </remarks>
public enum MemifRole : uint
{
    /// <summary>MEMIF_ROLE_API_MASTER</summary>
    Master = 0,
    /// <summary>MEMIF_ROLE_API_SLAVE</summary>
    Slave = 1,
}
