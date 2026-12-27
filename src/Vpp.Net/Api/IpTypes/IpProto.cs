namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef enum __attribute__((packed)) {
///     IP_API_PROTO_HOPOPT = 0,
///     IP_API_PROTO_ICMP = 1,
///     IP_API_PROTO_IGMP = 2,
///     IP_API_PROTO_TCP = 6,
///     IP_API_PROTO_UDP = 17,
///     IP_API_PROTO_GRE = 47,
///     IP_API_PROTO_ESP = 50,
///     IP_API_PROTO_AH = 51,
///     IP_API_PROTO_ICMP6 = 58,
///     IP_API_PROTO_EIGRP = 88,
///     IP_API_PROTO_OSPF = 89,
///     IP_API_PROTO_SCTP = 132,
///     IP_API_PROTO_RESERVED = 255,
/// } vl_api_ip_proto_t;
/// </code>
/// </remarks>
public enum IpProto : byte
{
    /// <summary>IP_API_PROTO_HOPOPT</summary>
    Hopopt = 0,
    /// <summary>IP_API_PROTO_ICMP</summary>
    Icmp = 1,
    /// <summary>IP_API_PROTO_IGMP</summary>
    Igmp = 2,
    /// <summary>IP_API_PROTO_TCP</summary>
    Tcp = 6,
    /// <summary>IP_API_PROTO_UDP</summary>
    Udp = 17,
    /// <summary>IP_API_PROTO_GRE</summary>
    Gre = 47,
    /// <summary>IP_API_PROTO_ESP</summary>
    Esp = 50,
    /// <summary>IP_API_PROTO_AH</summary>
    Ah = 51,
    /// <summary>IP_API_PROTO_ICMP6</summary>
    Icmp6 = 58,
    /// <summary>IP_API_PROTO_EIGRP</summary>
    Eigrp = 88,
    /// <summary>IP_API_PROTO_OSPF</summary>
    Ospf = 89,
    /// <summary>IP_API_PROTO_SCTP</summary>
    Sctp = 132,
    /// <summary>IP_API_PROTO_RESERVED</summary>
    Reserved = 255,
}
