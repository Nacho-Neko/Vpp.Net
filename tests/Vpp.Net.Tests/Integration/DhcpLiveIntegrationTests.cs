using System.Buffers.Binary;
using Vpp.Net.Dhcp;
using Vpp.Net.Sdk.Memif;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Tests.Integration;

/// <summary>
/// 真实 VPP + memif 上的 DHCP 端到端:创建接口 → RegisterVm → DISCOVER → 分配 IP → OFFER 回 VPP.
/// </summary>
[Collection("VppLive")]
public sealed class DhcpLiveIntegrationTests
{
    private const string SocketPath = "/run/vpp/sockets/vpp.net-dhcp-test.sock";
    private const uint MemifId = 44;
    private static readonly byte[] ClientMac = [0x02, 0xDE, 0xAD, 0xBE, 0xEF, 0x01];

    [VppLiveFact]
    public async Task RegisterVm_dhcp_discover_allocates_ip_and_sends_offer_to_vpp()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var gateway = Ip4(172, 30, 100, 1);
        var network = Ip4(172, 30, 100, 0);
        var ipam = new InMemoryIpamLeaseSource(network, 24, gateway);
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(SocketPath))
            File.Delete(SocketPath);

        var masterOptions = new MemifMasterOptions(
            Id: MemifId,
            SocketPath: SocketPath,
            RingEntries: 512,
            BufferSize: 2048,
            SocketId: 10,
            Secret: "dhcp-live-test");

        var channel = await dhcpHost.RegisterVmAsync("vm-dhcp-live", "subnet-100", masterOptions);
        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        var discover = DhcpTestFrames.BuildDiscover(ClientMac);
        var rxBefore = ReadMemifRxPackets();

        Assert.True(channel.InjectMasterFrameForTest(discover));
        Assert.True(channel.PollOnce(), "PollOnce should consume injected DISCOVER");

        Assert.True(ipam.TryRenew(ClientMac, 0, out var lease), "IPAM should record allocated lease");
        Assert.Equal(gateway, lease.GatewayHostOrder);
        Assert.InRange(lease.AddressHostOrder, Ip4(172, 30, 100, 10), Ip4(172, 30, 100, 254));

        await Task.Delay(200);
        var rxAfter = ReadMemifRxPackets();
        Assert.True(
            rxAfter > rxBefore,
            $"VPP memif should receive DHCP OFFER from server (rx {rxBefore} -> {rxAfter})");
    }

    [VppLiveFact]
    public async Task Dhcp_discover_then_request_acks_allocated_ip()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-dora.sock";
        await using var session = await VppLiveSession.ConnectAsync();
        var gateway = Ip4(172, 30, 101, 1);
        var ipam = new InMemoryIpamLeaseSource(Ip4(172, 30, 101, 0), 24, gateway);
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-dora",
            "subnet-101",
            new MemifMasterOptions(45, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 11));

        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        // DISCOVER → OFFER
        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildDiscover(ClientMac)));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryRenew(ClientMac, 0, out var offerLease));

        // REQUEST(带 Option 50) → ACK
        var request = DhcpTestFrames.BuildRequest(ClientMac, offerLease.AddressHostOrder);
        Assert.True(channel.InjectMasterFrameForTest(request));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryRenew(ClientMac, offerLease.AddressHostOrder, out var ackLease));
        Assert.Equal(offerLease.AddressHostOrder, ackLease.AddressHostOrder);
    }

    [VppLiveFact]
    public async Task Dhcp_offer_frame_carries_correct_private_ip_and_options()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-offer.sock";
        await using var session = await VppLiveSession.ConnectAsync();
        var gateway = Ip4(10, 0, 1, 1);
        var ipam = new InMemoryIpamLeaseSource(Ip4(10, 0, 1, 0), 24, gateway);
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-offer",
            "subnet-10",
            new MemifMasterOptions(46, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 12));

        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        var discover = DhcpTestFrames.BuildDiscover(ClientMac);
        Assert.True(channel.InjectMasterFrameForTest(discover));
        Assert.True(channel.PollOnce());
        Assert.True(channel.LastReplyLength > 0, "DHCP server should transmit OFFER/ACK frame");

        Assert.True(ipam.TryRenew(ClientMac, 0, out var lease));
        var expectedIp = Ip4(10, 0, 1, 10); // network + 10, first host
        Assert.Equal(expectedIp, lease.AddressHostOrder);

        var reply = channel.LastReplyFrame;
        Assert.True(PacketHeaders.TryGetIpv4Udp(reply, out _, out var ip, out var udp, out var bootp));
        Assert.Equal(0xFFFFFFFFu, BinaryPrimitives.ReadUInt32BigEndian(ip.DestinationAddress)); // DISCOVER 广播 → OFFER 广播
        Assert.Equal(DhcpConstants.ServerPort, udp.SourcePort);
        Assert.Equal(DhcpConstants.ClientPort, udp.DestinationPort);

        Assert.Equal(DhcpConstants.BootReply, bootp[0]);
        Assert.Equal(expectedIp, BinaryPrimitives.ReadUInt32BigEndian(bootp[16..20])); // yiaddr
        Assert.Equal(gateway, BinaryPrimitives.ReadUInt32BigEndian(bootp[20..24])); // siaddr

        var options = ParseBootpOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Offer, Assert.Single(options[53]));
        Assert.Equal(gateway, BinaryPrimitives.ReadUInt32BigEndian(options[54])); // server id
        Assert.Equal(Ip4(255, 255, 255, 0), BinaryPrimitives.ReadUInt32BigEndian(options[1])); // mask
        Assert.Equal(Ip4(10, 0, 1, 1), BinaryPrimitives.ReadUInt32BigEndian(options[3])); // router
        Assert.Equal(gateway, BinaryPrimitives.ReadUInt32BigEndian(options[6])); // DNS 默认网关
        Assert.Equal(DhcpConstants.PermanentLeaseSeconds, BinaryPrimitives.ReadUInt32BigEndian(options[51]));
    }

    [VppLiveFact]
    public async Task Dhcp_request_with_wrong_ip_gets_nak()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-nak.sock";
        await using var session = await VppLiveSession.ConnectAsync();
        var ipam = new InMemoryIpamLeaseSource(Ip4(172, 30, 102, 0), 24, Ip4(172, 30, 102, 1));
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-nak",
            "subnet-102",
            new MemifMasterOptions(48, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 14));

        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildDiscover(ClientMac)));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryRenew(ClientMac, 0, out var lease));

        var badRequest = DhcpTestFrames.BuildRequest(ClientMac, Ip4(172, 30, 102, 200));
        Assert.True(channel.InjectMasterFrameForTest(badRequest));
        Assert.True(channel.PollOnce());

        Assert.True(channel.LastReplyLength > 0);
        var reply = channel.LastReplyFrame;
        Assert.True(PacketHeaders.TryGetIpv4Udp(reply, out _, out _, out _, out var bootp));
        var options = ParseBootpOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Nak, Assert.Single(options[53]));
        Assert.True(ipam.TryRenew(ClientMac, lease.AddressHostOrder, out var stillBound));
        Assert.Equal(lease.AddressHostOrder, stillBound.AddressHostOrder);
    }

    [VppLiveFact]
    public async Task Dhcp_host_run_loop_handles_injected_discover()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-run.sock";
        var clientMac = new byte[] { 0x02, 0x11, 0x22, 0x33, 0x44, 0x55 };

        await using var session = await VppLiveSession.ConnectAsync();
        var ipam = new InMemoryIpamLeaseSource(Ip4(192, 168, 50, 0), 24, Ip4(192, 168, 50, 1));
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-run",
            "subnet-50",
            new MemifMasterOptions(47, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 13));

        await session.AdminUpAsync(channel.MemifSwIfIndex);

        using var cts = new CancellationTokenSource();
        dhcpHost.Run(cts.Token);
        await Task.Delay(30);

        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildDiscover(clientMac)));

        var allocated = false;
        for (var i = 0; i < 200 && !allocated; i++)
        {
            if (ipam.TryRenew(clientMac, 0, out var lease))
            {
                allocated = true;
                Assert.Equal(Ip4(192, 168, 50, 10), lease.AddressHostOrder);
            }
            else
            {
                await Task.Delay(10);
            }
        }

        await cts.CancelAsync();
        Assert.True(allocated, "VhostDhcpServerHost.Run loop should process DISCOVER and allocate IP");
    }

    [VppLiveFact]
    public async Task Dhcp_secondary_ipv4_request_acks_bound_address()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-sec4.sock";
        await using var session = await VppLiveSession.ConnectAsync();
        var ipam = new InMemoryIpamLeaseSource(Ip4(172, 30, 103, 0), 24, Ip4(172, 30, 103, 1));
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-sec4",
            "subnet-103",
            new MemifMasterOptions(49, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 15));

        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildDiscover(ClientMac)));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryAddSecondaryIpv4(ClientMac, out var secondary));

        var secRequest = DhcpTestFrames.BuildRequest(ClientMac, secondary);
        Assert.True(channel.InjectMasterFrameForTest(secRequest));
        Assert.True(channel.PollOnce());
        Assert.True(channel.LastReplyLength > 0);

        var reply = channel.LastReplyFrame;
        Assert.True(PacketHeaders.TryGetIpv4Udp(reply, out _, out _, out _, out var bootp));
        var options = ParseBootpOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Ack, Assert.Single(options[53]));
        Assert.Equal(secondary, BinaryPrimitives.ReadUInt32BigEndian(bootp[16..20]));
    }

    [VppLiveFact]
    public async Task Dhcpv6_solicit_advertises_multiple_ipv6_addresses()
    {
        const string socketPath = "/run/vpp/sockets/vpp.net-dhcp-v6.sock";
        var v6Prefix = new byte[] { 0xFD, 0x00, 0x00, 0x20, 0, 0, 0, 0x01 };
        await using var session = await VppLiveSession.ConnectAsync();
        var ipam = new InMemoryIpamLeaseSource(
            Ip4(172, 30, 104, 0), 24, Ip4(172, 30, 104, 1), v6Prefix64: v6Prefix);
        await using var dhcpHost = new VhostDhcpServerHost(session.Connection, ipam);

        if (File.Exists(socketPath))
            File.Delete(socketPath);

        var channel = await dhcpHost.RegisterVmAsync(
            "vm-dhcp-v6",
            "subnet-104",
            new MemifMasterOptions(50, socketPath, RingEntries: 512, BufferSize: 2048, SocketId: 16));

        await session.AdminUpAsync(channel.MemifSwIfIndex);
        await WaitForMemifConnectedAsync();

        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildV6Solicit(ClientMac)));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryAddSecondaryIpv6(ClientMac, out _));

        Assert.True(channel.InjectMasterFrameForTest(DhcpTestFrames.BuildV6Solicit(ClientMac)));
        Assert.True(channel.PollOnce());
        Assert.True(ipam.TryRenewV6(ClientMac, "subnet-104", out var lease));
        Assert.Equal(2, lease.Addresses.Length);
        Assert.True(channel.LastReplyLength > 0);
    }

    private static Dictionary<byte, byte[]> ParseBootpOptions(ReadOnlySpan<byte> bootp)
    {
        var options = new Dictionary<byte, byte[]>();
        var i = DhcpConstants.MagicCookieOffset + 4;
        while (i < bootp.Length)
        {
            var code = bootp[i++];
            if (code == 255)
                break;
            if (code == 0)
                continue;
            var len = bootp[i++];
            options[code] = bootp.Slice(i, len).ToArray();
            i += len;
        }

        return options;
    }

    private static uint Ip4(byte a, byte b, byte c, byte d)
        => (uint)(a << 24 | b << 16 | c << 8 | d);

    private static async Task WaitForMemifConnectedAsync()
    {
        for (var i = 0; i < 40; i++)
        {
            var output = VppLiveSession.RunVppCtlCapture("show memif");
            if (output.Contains("connected", StringComparison.Ordinal))
                return;
            await Task.Delay(50);
        }
    }

    private static ulong ReadMemifRxPackets()
    {
        var output = VppLiveSession.RunVppCtlCapture("show interface");
        ulong total = 0;
        var inMemif = false;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.StartsWith("memif", StringComparison.Ordinal))
                inMemif = true;
            else if (line.Length > 0 && !char.IsWhiteSpace(line[0]))
                inMemif = false;

            if (!inMemif)
                continue;
            var idx = line.IndexOf("rx packets", StringComparison.Ordinal);
            if (idx < 0)
                continue;
            var tail = line[(idx + "rx packets".Length)..].Trim();
            if (ulong.TryParse(tail, out var value))
                total += value;
        }

        return total;
    }
}

/// <summary>构造标准 Ethernet/IPv4/UDP/DHCP 测试帧.</summary>
internal static class DhcpTestFrames
{
    public static byte[] BuildDiscover(ReadOnlySpan<byte> clientMac)
        => Build(clientMac, DhcpMessageType.Discover);

    public static byte[] BuildRequest(ReadOnlySpan<byte> clientMac, uint requestedIp)
        => Build(clientMac, DhcpMessageType.Request, requestedIp);

    private static byte[] Build(ReadOnlySpan<byte> clientMac, DhcpMessageType messageType, uint requestedIp = 0)
    {
        var frame = new byte[400];
        var span = frame.AsSpan();
        span[..6].Fill(0xFF);
        clientMac.CopyTo(span[6..12]);
        BinaryPrimitives.WriteUInt16BigEndian(span[12..], 0x0800);

        var ipStart = 14;
        var udpStart = ipStart + 20;
        var bootpStart = udpStart + 8;
        var bootpLen = 240 + 4 + (requestedIp != 0 ? 6 : 0) + 1; // options through end
        var totalIpLen = 20 + 8 + bootpLen;

        span[ipStart] = 0x45;
        span[ipStart + 8] = 64;
        span[ipStart + 9] = 17;
        BinaryPrimitives.WriteUInt16BigEndian(span[(ipStart + 2)..], (ushort)totalIpLen);
        BinaryPrimitives.WriteUInt16BigEndian(span[(ipStart + 10)..], 0);
        BinaryPrimitives.WriteUInt32BigEndian(span[(ipStart + 12)..], 0); // src 0.0.0.0
        BinaryPrimitives.WriteUInt32BigEndian(span[(ipStart + 16)..], 0xFFFFFFFF); // dst broadcast

        var checksum = DhcpPacket.Ipv4HeaderChecksum(span.Slice(ipStart, 20));
        BinaryPrimitives.WriteUInt16BigEndian(span[(ipStart + 10)..], checksum);

        BinaryPrimitives.WriteUInt16BigEndian(span[udpStart..], DhcpConstants.ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(span[(udpStart + 2)..], DhcpConstants.ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(span[(udpStart + 4)..], (ushort)(8 + bootpLen));

        var bootp = span[bootpStart..];
        bootp[0] = DhcpConstants.BootRequest;
        bootp[1] = 1;
        bootp[2] = 6;
        BinaryPrimitives.WriteUInt32BigEndian(bootp[4..], 0xAABBCCDD);
        clientMac.CopyTo(bootp[28..34]);
        DhcpConstants.MagicCookie.CopyTo(bootp[DhcpConstants.MagicCookieOffset..]);

        var opt = DhcpConstants.MagicCookieOffset + 4;
        bootp[opt++] = 53;
        bootp[opt++] = 1;
        bootp[opt++] = (byte)messageType;
        if (requestedIp != 0)
        {
            bootp[opt++] = 50;
            bootp[opt++] = 4;
            BinaryPrimitives.WriteUInt32BigEndian(bootp[opt..], requestedIp);
            opt += 4;
        }

        bootp[opt] = 255;
        return frame[..(bootpStart + bootpLen)].ToArray();
    }

    public static byte[] BuildV6Solicit(ReadOnlySpan<byte> clientMac)
    {
        Span<byte> clientId = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(clientId, Dhcpv6Constants.DuidTypeLinkLayer);
        BinaryPrimitives.WriteUInt16BigEndian(clientId[2..], Dhcpv6Constants.HardwareTypeEthernet);
        clientMac.CopyTo(clientId[4..]);

        var clientLinkLocal = new byte[16];
        clientLinkLocal[0] = 0xFE;
        clientLinkLocal[1] = 0x80;
        clientLinkLocal[15] = 0x02;

        var dhcpLen = 4 + 4 + clientId.Length + 4 + 12;
        var udpLen = UdpHeader.Size + dhcpLen;
        var frame = new byte[EthernetHeader.Size + Ipv6Header.Size + udpLen];

        frame.AsSpan(0, 6).Fill(0x33);
        clientMac.CopyTo(frame.AsSpan(6, 6));
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(12, 2), EthernetHeader.EthertypeIpv6);

        var ipStart = EthernetHeader.Size;
        frame[ipStart] = 0x60;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(ipStart + 4, 2), (ushort)udpLen);
        frame[ipStart + 6] = Ipv6Header.NextHeaderUdp;
        clientLinkLocal.CopyTo(frame.AsSpan(ipStart + 8, 16));
        frame.AsSpan(ipStart + 24, 16).Fill(0xFF);

        var udpStart = ipStart + Ipv6Header.Size;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart, 2), Dhcpv6Constants.ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 2, 2), Dhcpv6Constants.ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 4, 2), (ushort)udpLen);

        var dhcp = frame.AsSpan(udpStart + UdpHeader.Size);
        dhcp[0] = (byte)Dhcpv6MessageType.Solicit;
        dhcp[1] = 0x01;
        dhcp[2] = 0x02;
        dhcp[3] = 0x03;
        var opt = 4;
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt, 2), Dhcpv6Constants.OptClientId);
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt + 2, 2), (ushort)clientId.Length);
        clientId.CopyTo(dhcp[(opt + 4)..]);
        opt += 4 + clientId.Length;
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt, 2), Dhcpv6Constants.OptIaNa);
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt + 2, 2), 12);
        opt += 16;

        var udpSpan = frame.AsSpan(udpStart, udpLen);
        var checksum = Dhcpv6Packet.UdpChecksumV6(
            clientLinkLocal,
            frame.AsSpan(ipStart + 24, 16),
            udpSpan);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 6, 2), checksum);

        return frame;
    }
}
