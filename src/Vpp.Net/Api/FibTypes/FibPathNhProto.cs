namespace Vpp.Net.Api;

/// <remarks>
/// vnet/fib/fib_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     FIB_API_PATH_NH_PROTO_IP4 = 0,
///     FIB_API_PATH_NH_PROTO_IP6 = 1,
///     FIB_API_PATH_NH_PROTO_MPLS = 2,
///     FIB_API_PATH_NH_PROTO_ETHERNET = 3,
///     FIB_API_PATH_NH_PROTO_BIER = 4,
/// } vl_api_fib_path_nh_proto_t;
/// </code>
/// </remarks>
public enum FibPathNhProto : uint
{
    /// <summary>FIB_API_PATH_NH_PROTO_IP4</summary>
    Ip4 = 0,
    /// <summary>FIB_API_PATH_NH_PROTO_IP6</summary>
    Ip6 = 1,
    /// <summary>FIB_API_PATH_NH_PROTO_MPLS</summary>
    Mpls = 2,
    /// <summary>FIB_API_PATH_NH_PROTO_ETHERNET</summary>
    Ethernet = 3,
    /// <summary>FIB_API_PATH_NH_PROTO_BIER</summary>
    Bier = 4,
}
