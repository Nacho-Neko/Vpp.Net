using Vpp.Net.Dhcp;

namespace Vpp.Net.Tests.Dhcp;

/// <summary>验证同一 MAC 可绑定多个 IPv4/IPv6.</summary>
public sealed class IpamMultiClientTests
{
    private static readonly byte[] MacA = [0x02, 0xAA, 0x00, 0x00, 0x00, 0x01];
    private static readonly byte[] MacB = [0x02, 0xBB, 0x00, 0x00, 0x00, 0x02];
    private static readonly byte[] MacC = [0x02, 0xCC, 0x00, 0x00, 0x00, 0x03];
    private static readonly byte[] V6Prefix = [0xFD, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x01];

    [Fact]
    public void Multiple_macs_receive_distinct_ips_from_same_subnet()
    {
        var ipam = new InMemoryIpamLeaseSource(Ip(10, 0, 2, 0), 24, Ip(10, 0, 2, 1));

        Assert.True(ipam.TryAllocate(MacA, "subnet-a", out var leaseA));
        Assert.True(ipam.TryAllocate(MacB, "subnet-a", out var leaseB));
        Assert.True(ipam.TryAllocate(MacC, "subnet-a", out var leaseC));

        Assert.Equal(Ip(10, 0, 2, 10), leaseA.AddressHostOrder);
        Assert.Equal(Ip(10, 0, 2, 11), leaseB.AddressHostOrder);
        Assert.Equal(Ip(10, 0, 2, 12), leaseC.AddressHostOrder);

        Assert.True(ipam.TryAllocate(MacA, "subnet-a", out var leaseA2));
        Assert.Equal(leaseA.AddressHostOrder, leaseA2.AddressHostOrder);
        Assert.Equal(DhcpConstants.PermanentLeaseSeconds, leaseA.LeaseSeconds);
    }

    [Fact]
    public void One_mac_binds_multiple_ipv4_and_renews_each()
    {
        var ipam = new InMemoryIpamLeaseSource(Ip(10, 0, 3, 0), 24, Ip(10, 0, 3, 1));
        Assert.True(ipam.TryAllocate(MacA, "subnet-a", out var primary));
        Assert.True(ipam.TryAddSecondaryIpv4(MacA, out var secondary));

        Assert.NotEqual(primary.AddressHostOrder, secondary);
        Assert.True(ipam.TryRenew(MacA, primary.AddressHostOrder, out var ackPrimary));
        Assert.True(ipam.TryRenew(MacA, secondary, out var ackSecondary));
        Assert.Equal(primary.AddressHostOrder, ackPrimary.AddressHostOrder);
        Assert.Equal(secondary, ackSecondary.AddressHostOrder);
        Assert.False(ipam.TryRenew(MacA, Ip(10, 0, 3, 99), out _));
    }

    [Fact]
    public void Renew_without_option50_returns_primary_ipv4()
    {
        var ipam = new InMemoryIpamLeaseSource(Ip(10, 0, 4, 0), 24, Ip(10, 0, 4, 1));
        Assert.True(ipam.TryAllocate(MacA, "s", out var primary));
        Assert.True(ipam.TryAddSecondaryIpv4(MacA, out _));
        Assert.True(ipam.TryRenew(MacA, 0, out var renewed));
        Assert.Equal(primary.AddressHostOrder, renewed.AddressHostOrder);
    }

    [Fact]
    public void One_mac_binds_multiple_ipv6_in_single_lease()
    {
        var ipam = new InMemoryIpamLeaseSource(
            Ip(10, 0, 5, 0), 24, Ip(10, 0, 5, 1), v6Prefix64: V6Prefix);

        Assert.True(ipam.TryAllocateV6(MacA, "subnet-a", out var first));
        Assert.Single(first.Addresses);
        Assert.True(ipam.TryAddSecondaryIpv6(MacA, out var secondary));

        Assert.True(ipam.TryRenewV6(MacA, "subnet-a", out var all));
        Assert.Equal(2, all.Addresses.Length);
        Assert.True(all.Addresses[0].AsSpan().SequenceEqual(first.Addresses[0]));
        Assert.True(all.Addresses[1].AsSpan().SequenceEqual(secondary));
    }

    [Fact]
    public void Same_mac_always_gets_same_ip_on_repeated_discover()
    {
        var ipam = new InMemoryIpamLeaseSource(Ip(192, 168, 1, 0), 24, Ip(192, 168, 1, 1));
        Assert.True(ipam.TryAllocate(MacA, "s1", out var first));
        Assert.True(ipam.TryAllocate(MacA, "s1", out var second));
        Assert.Equal(first.AddressHostOrder, second.AddressHostOrder);
    }

    private static uint Ip(byte a, byte b, byte c, byte d)
        => (uint)(a << 24 | b << 16 | c << 8 | d);
}
