namespace Vpp.Net.Api;

/// <summary>接口上各协议的 MTU;后三个是 0 就跟着 <see cref="L3"/>.</summary>
/// <remarks>
/// vnet/interface.api (VPP 26.06):<c>u32 mtu[4]; /* 0 - L3, 1 - IP4, 2 - IP6, 3 - MPLS */</c>,下标见 vnet/interface_types.api
/// <code>
/// typedef enum {
///     MTU_PROTO_API_L3 = 0,
///     MTU_PROTO_API_IP4 = 1,
///     MTU_PROTO_API_IP6 = 2,
///     MTU_PROTO_API_MPLS = 3,
/// } vl_api_mtu_proto_t;
/// </code>
/// 手写:给四个下标起了名字,省掉一个数组.
/// </remarks>
[VppType]
public partial record struct Mtu
{
    public uint L3 { get; init; }

    public uint Ip4 { get; init; }

    public uint Ip6 { get; init; }

    public uint Mpls { get; init; }
}
