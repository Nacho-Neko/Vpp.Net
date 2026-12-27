namespace Vpp.Net.Api;

/// <remarks>
/// vnet/interface_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     LINK_DUPLEX_API_UNKNOWN = 0,
///     LINK_DUPLEX_API_HALF = 1,
///     LINK_DUPLEX_API_FULL = 2,
/// } vl_api_link_duplex_t;
/// </code>
/// </remarks>
public enum LinkDuplex : uint
{
    /// <summary>LINK_DUPLEX_API_UNKNOWN</summary>
    Unknown = 0,
    /// <summary>LINK_DUPLEX_API_HALF</summary>
    Half = 1,
    /// <summary>LINK_DUPLEX_API_FULL</summary>
    Full = 2,
}
