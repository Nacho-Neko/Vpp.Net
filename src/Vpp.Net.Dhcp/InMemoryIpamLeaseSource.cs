using System.Buffers.Binary;
using System.Collections.Concurrent;

namespace Vpp.Net.Dhcp;

/// <summary>
/// 测试/开发用 IPAM:MAC → 主 IPv4 + 辅助 IPv4 + 多个 IPv6.
/// 云主机模型:永久租约;续租仅确认绑定,不回收.
/// </summary>
public sealed class InMemoryIpamLeaseSource : IIpamLeaseSource
{
    private readonly ConcurrentDictionary<string, MacBinding> _bindings = new(StringComparer.Ordinal);
    private int _nextHost;
    private int _nextV6Host;

    public InMemoryIpamLeaseSource(
        uint networkHostOrder,
        byte prefixLen,
        uint gatewayHostOrder,
        uint dnsServerHostOrder = 0,
        ReadOnlySpan<byte> v6Prefix64 = default,
        ReadOnlySpan<byte> gatewayV6 = default,
        ReadOnlySpan<byte> dnsV6 = default)
    {
        PrefixLen = prefixLen;
        Gateway = gatewayHostOrder;
        DnsServer = dnsServerHostOrder;
        _nextHost = (int)(networkHostOrder + 10);

        if (v6Prefix64.Length >= 8)
        {
            V6Prefix64 = v6Prefix64[..8].ToArray();
            GatewayV6 = gatewayV6.Length >= 16 ? gatewayV6[..16].ToArray() : BuildGatewayV6(V6Prefix64);
            DnsV6 = dnsV6.Length >= 16 ? dnsV6[..16].ToArray() : GatewayV6;
            _nextV6Host = 10;
        }
        else
        {
            V6Prefix64 = [];
            GatewayV6 = [];
            DnsV6 = [];
        }
    }

    public byte PrefixLen { get; }
    public uint Gateway { get; }
    public uint DnsServer { get; }
    public byte[] V6Prefix64 { get; }
    public byte[] GatewayV6 { get; }
    public byte[] DnsV6 { get; }

    public uint GetGatewayHostOrder(string subnetId)
    {
        _ = subnetId;
        return Gateway;
    }

    public ReadOnlySpan<byte> GetGatewayV6(string subnetId)
    {
        _ = subnetId;
        return GatewayV6;
    }

    public bool TryAllocate(ReadOnlySpan<byte> clientMac, string subnetId, out DhcpLease lease)
    {
        _ = subnetId;
        var binding = GetOrCreateBinding(clientMac);
        binding.PrimaryV4 ??= (uint)Interlocked.Increment(ref _nextHost) - 1;
        lease = BuildV4Lease(binding.PrimaryV4.Value);
        return true;
    }

    public bool TryRenew(ReadOnlySpan<byte> clientMac, uint requestedIpHostOrder, out DhcpLease lease)
    {
        if (!_bindings.TryGetValue(MacKey(clientMac), out var binding) || binding.PrimaryV4 is null)
        {
            lease = default;
            return false;
        }

        var target = requestedIpHostOrder != 0 ? requestedIpHostOrder : binding.PrimaryV4.Value;
        if (!binding.ContainsV4(target))
        {
            lease = default;
            return false;
        }

        lease = BuildV4Lease(target);
        return true;
    }

    public bool TryAllocateV6(ReadOnlySpan<byte> clientMac, string subnetId, out Dhcpv6Lease lease)
    {
        _ = subnetId;
        if (V6Prefix64.Length < 8)
        {
            lease = null!;
            return false;
        }

        var binding = GetOrCreateBinding(clientMac);
        if (binding.V6Addresses.Count == 0)
            binding.V6Addresses.Add(AllocateV6Address());

        lease = BuildV6Lease(binding);
        return true;
    }

    public bool TryRenewV6(ReadOnlySpan<byte> clientMac, string subnetId, out Dhcpv6Lease lease)
    {
        _ = subnetId;
        if (!_bindings.TryGetValue(MacKey(clientMac), out var binding) || binding.V6Addresses.Count == 0)
        {
            lease = null!;
            return false;
        }

        lease = BuildV6Lease(binding);
        return true;
    }

    /// <summary>为已有 MAC 绑定辅助 IPv4(须先 DISCOVER 分配主 IP).</summary>
    public bool BindSecondaryIpv4(ReadOnlySpan<byte> clientMac, uint ipHostOrder)
    {
        if (!_bindings.TryGetValue(MacKey(clientMac), out var binding) || binding.PrimaryV4 is null)
            return false;
        if (binding.ContainsV4(ipHostOrder))
            return true;
        binding.SecondaryV4.Add(ipHostOrder);
        return true;
    }

    /// <summary>自动分配并绑定下一个辅助 IPv4.</summary>
    public bool TryAddSecondaryIpv4(ReadOnlySpan<byte> clientMac, out uint ipHostOrder)
    {
        ipHostOrder = (uint)Interlocked.Increment(ref _nextHost) - 1;
        return BindSecondaryIpv4(clientMac, ipHostOrder);
    }

    /// <summary>为已有 MAC 绑定辅助 IPv6(须先 SOLICIT 分配主 IPv6).</summary>
    public bool BindSecondaryIpv6(ReadOnlySpan<byte> clientMac, ReadOnlySpan<byte> address128)
    {
        if (address128.Length < 16)
            return false;
        if (!_bindings.TryGetValue(MacKey(clientMac), out var binding) || binding.V6Addresses.Count == 0)
            return false;

        var addr = address128[..16].ToArray();
        if (binding.ContainsV6(addr))
            return true;
        binding.V6Addresses.Add(addr);
        return true;
    }

    /// <summary>自动分配并绑定下一个辅助 IPv6.</summary>
    public bool TryAddSecondaryIpv6(ReadOnlySpan<byte> clientMac, out byte[] address128)
    {
        address128 = AllocateV6Address();
        if (!BindSecondaryIpv6(clientMac, address128))
        {
            address128 = [];
            return false;
        }

        return true;
    }

    private MacBinding GetOrCreateBinding(ReadOnlySpan<byte> clientMac)
        => _bindings.GetOrAdd(MacKey(clientMac), _ => new MacBinding());

    private DhcpLease BuildV4Lease(uint ip)
        => new(ip, MaskFromPrefix(PrefixLen), Gateway, DhcpConstants.PermanentLeaseSeconds, DnsServer);

    private Dhcpv6Lease BuildV6Lease(MacBinding binding)
    {
        var addrs = new byte[binding.V6Addresses.Count][];
        for (var i = 0; i < binding.V6Addresses.Count; i++)
            addrs[i] = binding.V6Addresses[i].ToArray();
        return new Dhcpv6Lease
        {
            Addresses = addrs,
            DnsServer = DnsV6.Length >= 16 ? DnsV6.ToArray() : [],
        };
    }

    private byte[] AllocateV6Address()
    {
        var host = (ulong)Interlocked.Increment(ref _nextV6Host);
        var addr = new byte[16];
        V6Prefix64.CopyTo(addr, 0);
        BinaryPrimitives.WriteUInt64BigEndian(addr.AsSpan(8), host);
        return addr;
    }

    private static byte[] BuildGatewayV6(ReadOnlySpan<byte> prefix64)
    {
        var gw = new byte[16];
        prefix64.CopyTo(gw);
        gw[15] = 1;
        return gw;
    }

    private static string MacKey(ReadOnlySpan<byte> mac) => Convert.ToHexString(mac);

    private static uint MaskFromPrefix(byte prefixLen)
    {
        if (prefixLen == 0)
            return 0;
        if (prefixLen >= 32)
            return uint.MaxValue;
        return uint.MaxValue << (32 - prefixLen);
    }

    private sealed class MacBinding
    {
        public uint? PrimaryV4;
        public List<uint> SecondaryV4 { get; } = [];
        public List<byte[]> V6Addresses { get; } = [];

        public bool ContainsV4(uint ip)
            => PrimaryV4 == ip || SecondaryV4.Contains(ip);

        public bool ContainsV6(ReadOnlySpan<byte> addr)
        {
            foreach (var existing in V6Addresses)
            {
                if (existing.AsSpan().SequenceEqual(addr))
                    return true;
            }

            return false;
        }
    }
}
