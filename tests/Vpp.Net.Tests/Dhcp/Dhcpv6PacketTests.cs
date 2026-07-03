using System.Buffers.Binary;
using Vpp.Net.Dhcp;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Tests.Dhcp;

public sealed class Dhcpv6PacketTests
{
    private static readonly byte[] ClientMac = [0x02, 0xDD, 0xEE, 0xFF, 0x00, 0x01];
    private static readonly byte[] ClientLinkLocal =
    [
        0xFE, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x02,
    ];
    private static readonly byte[] ServerGw =
    [
        0xFD, 0, 0, 0x10, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1,
    ];
    private static readonly byte[] AddrPrimary =
    [
        0xFD, 0, 0, 0x10, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0x0A,
    ];
    private static readonly byte[] AddrSecondary =
    [
        0xFD, 0, 0, 0x10, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0x0B,
    ];

    [Fact]
    public void Parses_solicit_and_builds_advertise_with_multiple_ia_addresses()
    {
        var request = BuildSolicitFrame();
        Assert.True(Dhcpv6Packet.TryParseRequest(
            request, out var mac, out var type, out _, out var clientId, out var xid));
        Assert.Equal(Dhcpv6MessageType.Solicit, type);
        Assert.True(mac.SequenceEqual(ClientMac));
        Assert.False(clientId.IsEmpty);
        Assert.Equal(3, xid.Length);

        var lease = new Dhcpv6Lease
        {
            Addresses = [AddrPrimary.ToArray(), AddrSecondary.ToArray()],
            DnsServer = ServerGw.ToArray(),
        };
        var tx = new byte[2048];
        var len = Dhcpv6Packet.WriteReply(
            tx, request, lease, ServerGw, Dhcpv6MessageType.Advertise);
        Assert.True(len > 0);

        Assert.True(tx.AsSpan(0, 6).SequenceEqual(ClientMac));
        Assert.Equal(EthernetHeader.EthertypeIpv6, BinaryPrimitives.ReadUInt16BigEndian(tx.AsSpan(12, 2)));
        Assert.True(PacketHeaders.TryGetIpv6Udp(tx.AsSpan(0, len), out _, out _, out var udp, out var payload));
        Assert.Equal(Dhcpv6Constants.ServerPort, udp.SourcePort);
        Assert.Equal(Dhcpv6Constants.ClientPort, udp.DestinationPort);
        Assert.Equal((byte)Dhcpv6MessageType.Advertise, payload[0]);
        Assert.True(payload.Slice(1, 3).SequenceEqual(xid));

        var iaAddrs = ParseIaAddresses(payload);
        Assert.Equal(2, iaAddrs.Count);
        Assert.True(iaAddrs[0].SequenceEqual(AddrPrimary));
        Assert.True(iaAddrs[1].SequenceEqual(AddrSecondary));
    }

    [Fact]
    public void Request_gets_reply_with_permanent_lifetime()
    {
        var request = BuildRequestFrame();
        var lease = new Dhcpv6Lease { Addresses = [AddrPrimary.ToArray()] };
        var tx = new byte[2048];
        var len = Dhcpv6Packet.WriteReply(tx, request, lease, ServerGw, Dhcpv6MessageType.Reply);
        Assert.True(len > 0);
        Assert.True(PacketHeaders.TryGetIpv6Udp(tx.AsSpan(0, len), out _, out _, out _, out var payload));
        Assert.Equal((byte)Dhcpv6MessageType.Reply, payload[0]);
        var lifetimes = ParseIaAddressLifetimes(payload);
        Assert.All(lifetimes, t => Assert.Equal(Dhcpv6Constants.PermanentLifetime, t));
    }

    [Fact]
    public void Extracts_mac_from_duid_ll_client_id()
    {
        Span<byte> duid = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(duid, Dhcpv6Constants.DuidTypeLinkLayer);
        BinaryPrimitives.WriteUInt16BigEndian(duid[2..], Dhcpv6Constants.HardwareTypeEthernet);
        ClientMac.CopyTo(duid[4..]);
        Assert.True(Dhcpv6Packet.TryExtractMacFromClientId(duid, out var mac));
        Assert.True(mac.SequenceEqual(ClientMac));
    }

    private static byte[] BuildSolicitFrame() => BuildFrame(Dhcpv6MessageType.Solicit);

    private static byte[] BuildRequestFrame() => BuildFrame(Dhcpv6MessageType.Request);

    private static byte[] BuildFrame(Dhcpv6MessageType messageType)
    {
        Span<byte> clientId = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(clientId, Dhcpv6Constants.DuidTypeLinkLayer);
        BinaryPrimitives.WriteUInt16BigEndian(clientId[2..], Dhcpv6Constants.HardwareTypeEthernet);
        ClientMac.CopyTo(clientId[4..]);

        var dhcpLen = 4 + 4 + clientId.Length + 4 + 12;
        var udpLen = UdpHeader.Size + dhcpLen;
        var ipLen = Ipv6Header.Size + udpLen;
        var frameLen = EthernetHeader.Size + ipLen;
        var frame = new byte[frameLen];

        frame.AsSpan(0, 6).Fill(0x33);
        ClientMac.CopyTo(frame.AsSpan(6, 6));
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(12, 2), EthernetHeader.EthertypeIpv6);

        var ipStart = EthernetHeader.Size;
        frame[ipStart] = 0x60;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(ipStart + 4, 2), (ushort)udpLen);
        frame[ipStart + 6] = Ipv6Header.NextHeaderUdp;
        ClientLinkLocal.CopyTo(frame.AsSpan(ipStart + 8, 16));
        frame.AsSpan(ipStart + 24, 16).Fill(0xFF); // all-nodes mcast dest in request

        var udpStart = ipStart + Ipv6Header.Size;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart, 2), Dhcpv6Constants.ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 2, 2), Dhcpv6Constants.ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 4, 2), (ushort)udpLen);

        var dhcp = frame.AsSpan(udpStart + UdpHeader.Size);
        dhcp[0] = (byte)messageType;
        dhcp[1] = 0xAA;
        dhcp[2] = 0xBB;
        dhcp[3] = 0xCC;

        var opt = 4;
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt, 2), Dhcpv6Constants.OptClientId);
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt + 2, 2), (ushort)clientId.Length);
        clientId.CopyTo(dhcp[(opt + 4)..]);
        opt += 4 + clientId.Length;

        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt, 2), Dhcpv6Constants.OptIaNa);
        BinaryPrimitives.WriteUInt16BigEndian(dhcp.Slice(opt + 2, 2), 12);
        opt += 4;
        BinaryPrimitives.WriteUInt32BigEndian(dhcp.Slice(opt, 4), 1);
        opt += 12;

        var udpSpan = frame.AsSpan(udpStart, udpLen);
        var checksum = Dhcpv6Packet.UdpChecksumV6(
            ClientLinkLocal,
            frame.AsSpan(ipStart + 24, 16),
            udpSpan);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(udpStart + 6, 2), checksum);

        return frame;
    }

    private static List<byte[]> ParseIaAddresses(ReadOnlySpan<byte> payload)
    {
        var result = new List<byte[]>();
        var i = 4;
        while (i + 4 <= payload.Length)
        {
            var code = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(i, 2));
            var len = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(i + 2, 2));
            i += 4;
            if (i + len > payload.Length)
                break;
            var data = payload.Slice(i, len);
            if (code == Dhcpv6Constants.OptIaNa)
                result.AddRange(ParseNestedIaAddrToList(data));
            i += len;
        }

        return result;
    }

    private static List<byte[]> ParseNestedIaAddrToList(ReadOnlySpan<byte> iaNaBody)
    {
        var list = new List<byte[]>();
        var i = 12;
        while (i + 4 <= iaNaBody.Length)
        {
            var code = BinaryPrimitives.ReadUInt16BigEndian(iaNaBody.Slice(i, 2));
            var len = BinaryPrimitives.ReadUInt16BigEndian(iaNaBody.Slice(i + 2, 2));
            i += 4;
            if (i + len > iaNaBody.Length)
                break;
            if (code == Dhcpv6Constants.OptIaAddr && len >= 16)
                list.Add(iaNaBody.Slice(i, 16).ToArray());
            i += len;
        }

        return list;
    }

    private static List<uint> ParseIaAddressLifetimes(ReadOnlySpan<byte> payload)
    {
        var lifetimes = new List<uint>();
        var addrs = ParseIaAddresses(payload);
        _ = addrs;
        var i = 4;
        while (i + 4 <= payload.Length)
        {
            var code = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(i, 2));
            var len = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(i + 2, 2));
            i += 4;
            if (i + len > payload.Length)
                break;
            if (code == Dhcpv6Constants.OptIaNa)
            {
                var body = payload.Slice(i, len);
                var j = 12;
                while (j + 4 <= body.Length)
                {
                    var sub = BinaryPrimitives.ReadUInt16BigEndian(body.Slice(j, 2));
                    var subLen = BinaryPrimitives.ReadUInt16BigEndian(body.Slice(j + 2, 2));
                    j += 4;
                    if (j + subLen > body.Length)
                        break;
                    if (sub == Dhcpv6Constants.OptIaAddr && subLen >= 24)
                    {
                        lifetimes.Add(BinaryPrimitives.ReadUInt32BigEndian(body.Slice(j + 16, 4)));
                        lifetimes.Add(BinaryPrimitives.ReadUInt32BigEndian(body.Slice(j + 20, 4)));
                    }

                    j += subLen;
                }
            }

            i += len;
        }

        return lifetimes;
    }
}
