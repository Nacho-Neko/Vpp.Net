namespace Vpp.Net.Api;

/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     FIB_API_PATH_TYPE_NORMAL = 0,
///     FIB_API_PATH_TYPE_LOCAL = 1,
///     FIB_API_PATH_TYPE_DROP = 2,
///     FIB_API_PATH_TYPE_UDP_ENCAP = 3,
///     FIB_API_PATH_TYPE_BIER_IMP = 4,
///     FIB_API_PATH_TYPE_ICMP_UNREACH = 5,
///     FIB_API_PATH_TYPE_ICMP_PROHIBIT = 6,
///     FIB_API_PATH_TYPE_SOURCE_LOOKUP = 7,
///     FIB_API_PATH_TYPE_DVR = 8,
///     FIB_API_PATH_TYPE_INTERFACE_RX = 9,
///     FIB_API_PATH_TYPE_CLASSIFY = 10,
/// } vl_api_fib_path_type_t;
/// </code>
/// </remarks>
public enum FibPathType : uint
{
    /// <summary>FIB_API_PATH_TYPE_NORMAL</summary>
    Normal = 0,
    /// <summary>FIB_API_PATH_TYPE_LOCAL</summary>
    Local = 1,
    /// <summary>FIB_API_PATH_TYPE_DROP</summary>
    Drop = 2,
    /// <summary>FIB_API_PATH_TYPE_UDP_ENCAP</summary>
    UdpEncap = 3,
    /// <summary>FIB_API_PATH_TYPE_BIER_IMP</summary>
    BierImp = 4,
    /// <summary>FIB_API_PATH_TYPE_ICMP_UNREACH</summary>
    IcmpUnreach = 5,
    /// <summary>FIB_API_PATH_TYPE_ICMP_PROHIBIT</summary>
    IcmpProhibit = 6,
    /// <summary>FIB_API_PATH_TYPE_SOURCE_LOOKUP</summary>
    SourceLookup = 7,
    /// <summary>FIB_API_PATH_TYPE_DVR</summary>
    Dvr = 8,
    /// <summary>FIB_API_PATH_TYPE_INTERFACE_RX</summary>
    InterfaceRx = 9,
    /// <summary>FIB_API_PATH_TYPE_CLASSIFY</summary>
    Classify = 10,
}
