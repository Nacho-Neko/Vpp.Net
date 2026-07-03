namespace Vpp.Net.Dhcp;

/// <summary>IPAM 租约源;生产由 Zephyr 控制面实现(MAC → 主/辅助 IPv4 + IPv6 列表).</summary>
public interface IIpamLeaseSource
{
    /// <summary>首次 DISCOVER:返回主 IPv4 租约.</summary>
    bool TryAllocate(ReadOnlySpan<byte> clientMac, string subnetId, out DhcpLease lease);

    /// <summary>
    /// REQUEST/续租:requestedIp 为 Option50/ciaddr;0 表示主 IP.
    /// 成功时返回该 MAC 已绑定的对应 IPv4(主或任一辅助).
    /// </summary>
    bool TryRenew(ReadOnlySpan<byte> clientMac, uint requestedIpHostOrder, out DhcpLease lease);

    /// <summary>首次 SOLICIT:返回该 MAC 全部 IPv6 地址(主 + 辅助).</summary>
    bool TryAllocateV6(ReadOnlySpan<byte> clientMac, string subnetId, out Dhcpv6Lease lease);

    /// <summary>REQUEST/RENEW/REBIND:返回全部已绑定 IPv6,不回收.</summary>
    bool TryRenewV6(ReadOnlySpan<byte> clientMac, string subnetId, out Dhcpv6Lease lease);

    /// <summary>子网 IPv4 网关(server-id / router / siaddr).</summary>
    uint GetGatewayHostOrder(string subnetId);

    /// <summary>子网 IPv6 网关(16 字节);未启用 IPv6 时返回空.</summary>
    ReadOnlySpan<byte> GetGatewayV6(string subnetId);
}

/// <param name="DnsServerHostOrder">Option 6;0 表示使用 Gateway.</param>
public readonly record struct DhcpLease(
    uint AddressHostOrder,
    uint MaskHostOrder,
    uint GatewayHostOrder,
    uint LeaseSeconds = DhcpConstants.PermanentLeaseSeconds,
    uint DnsServerHostOrder = 0);

/// <summary>DHCPv6 租约:一次 REPLY/ADVERTISE 可携带多个 IA Address.</summary>
public sealed class Dhcpv6Lease
{
    public required byte[][] Addresses { get; init; }
    public uint IaId { get; init; } = 1;
    public byte[] DnsServer { get; init; } = [];
}
