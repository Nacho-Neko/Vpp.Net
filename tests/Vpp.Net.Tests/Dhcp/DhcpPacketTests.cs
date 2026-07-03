using System.Buffers.Binary;
using Vpp.Net.Dhcp;

namespace Vpp.Net.Tests.Dhcp;

public sealed class DhcpPacketTests
{
    private static readonly byte[] ClientMac = [0x02, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE];

    [Fact]
    public void Parses_discover_and_builds_broadcast_offer_with_permanent_lease()
    {
        var request = BuildRequestFrame(DhcpMessageType.Discover);

        Assert.True(DhcpPacket.TryParseRequest(request, out var mac, out var type, out _));
        Assert.Equal(DhcpMessageType.Discover, type);
        Assert.True(mac.SequenceEqual(ClientMac));

        var lease = new DhcpLease(Ip(10, 0, 0, 50), Ip(255, 255, 255, 0), Ip(10, 0, 0, 1));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteOfferReply(tx, request, lease);

        Assert.True(len >= 14 + 20 + 8 + DhcpPacket.MinBootpReplyBytes);
        Assert.All(tx[..6], b => Assert.Equal(0xFF, b));
        Assert.Equal(0xFFFFFFFFu, BinaryPrimitives.ReadUInt32BigEndian(tx.AsSpan(30)));
        Assert.Equal(Ip(10, 0, 0, 1), BinaryPrimitives.ReadUInt32BigEndian(tx.AsSpan(26)));
        Assert.Equal(0, ComputeChecksumIncludingField(tx.AsSpan(14, 20)));

        var bootp = tx.AsSpan(42, len - 42);
        Assert.Equal(DhcpConstants.BootReply, bootp[0]);
        Assert.Equal(Ip(10, 0, 0, 50), BinaryPrimitives.ReadUInt32BigEndian(bootp[16..]));

        var options = ParseOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Offer, Assert.Single(options[53]));
        Assert.Equal(Ip(10, 0, 0, 1), BinaryPrimitives.ReadUInt32BigEndian(options[54]));
        Assert.Equal(Ip(255, 255, 255, 0), BinaryPrimitives.ReadUInt32BigEndian(options[1]));
        Assert.Equal(Ip(10, 0, 0, 1), BinaryPrimitives.ReadUInt32BigEndian(options[3]));
        Assert.Equal(Ip(10, 0, 0, 1), BinaryPrimitives.ReadUInt32BigEndian(options[6])); // DNS 默认网关
        Assert.Equal(DhcpConstants.PermanentLeaseSeconds, BinaryPrimitives.ReadUInt32BigEndian(options[51]));
    }

    [Fact]
    public void Offer_respects_bootp_broadcast_flag_when_set()
    {
        var request = BuildRequestFrame(DhcpMessageType.Discover, bootpBroadcast: true);
        var lease = new DhcpLease(Ip(10, 0, 0, 50), Ip(255, 255, 255, 0), Ip(10, 0, 0, 1));
        var tx = new byte[2048];
        Assert.True(DhcpPacket.WriteOfferReply(tx, request, lease) > 0);
        Assert.All(tx[..6], b => Assert.Equal(0xFF, b));
    }

    [Fact]
    public void Request_reads_requested_ip_from_option50_and_acks_with_permanent_lease()
    {
        var requested = Ip(10, 0, 0, 77);
        var request = BuildRequestFrame(DhcpMessageType.Request, requestedIpOption: requested);

        Assert.True(DhcpPacket.TryParseRequest(request, out _, out var type, out var reqIp));
        Assert.Equal(DhcpMessageType.Request, type);
        Assert.Equal(requested, reqIp);

        var lease = new DhcpLease(requested, Ip(255, 255, 255, 0), Ip(10, 0, 0, 1));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteOfferReply(tx, request, lease);
        Assert.True(len > 0);
        var options = ParseOptions(tx.AsSpan(42, len - 42));
        Assert.Equal((byte)DhcpMessageType.Ack, Assert.Single(options[53]));
        Assert.Equal(DhcpConstants.PermanentLeaseSeconds, BinaryPrimitives.ReadUInt32BigEndian(options[51]));
    }

    [Fact]
    public void Renewing_request_with_ciaddr_gets_unicast_reply()
    {
        var clientIp = Ip(10, 0, 0, 77);
        var request = BuildRequestFrame(DhcpMessageType.Request, ciaddr: clientIp, bootpBroadcast: false);

        Assert.True(DhcpPacket.TryParseRequest(request, out _, out _, out var reqIp));
        Assert.Equal(clientIp, reqIp);

        var lease = new DhcpLease(clientIp, Ip(255, 255, 255, 0), Ip(10, 0, 0, 1));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteOfferReply(tx, request, lease);
        Assert.True(len > 0);
        Assert.True(tx.AsSpan(0, 6).SequenceEqual(ClientMac));
        Assert.Equal(clientIp, BinaryPrimitives.ReadUInt32BigEndian(tx.AsSpan(30)));
    }

    [Fact]
    public void WriteNak_for_invalid_request()
    {
        var request = BuildRequestFrame(DhcpMessageType.Request, requestedIpOption: Ip(10, 0, 0, 99));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteNak(tx, request, Ip(10, 0, 0, 1));
        Assert.True(len > 0);

        var bootp = tx.AsSpan(42, len - 42);
        var options = ParseOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Nak, Assert.Single(options[53]));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32BigEndian(bootp[16..20])); // yiaddr 空
    }

    [Fact]
    public void Custom_dns_server_in_option6()
    {
        var request = BuildRequestFrame(DhcpMessageType.Discover);
        var lease = new DhcpLease(
            Ip(10, 0, 0, 50),
            Ip(255, 255, 255, 0),
            Ip(10, 0, 0, 1),
            DnsServerHostOrder: Ip(8, 8, 8, 8));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteOfferReply(tx, request, lease);
        var options = ParseOptions(tx.AsSpan(42, len - 42));
        Assert.Equal(Ip(8, 8, 8, 8), BinaryPrimitives.ReadUInt32BigEndian(options[6]));
    }

    [Fact]
    public void Request_acks_secondary_ipv4_via_option50()
    {
        var primary = Ip(10, 0, 0, 50);
        var secondary = Ip(10, 0, 0, 51);
        var request = BuildRequestFrame(DhcpMessageType.Request, requestedIpOption: secondary);

        var lease = new DhcpLease(secondary, Ip(255, 255, 255, 0), Ip(10, 0, 0, 1));
        var tx = new byte[2048];
        var len = DhcpPacket.WriteOfferReply(tx, request, lease);
        Assert.True(len > 0);

        var bootp = tx.AsSpan(42, len - 42);
        Assert.Equal(secondary, BinaryPrimitives.ReadUInt32BigEndian(bootp[16..20]));
        var options = ParseOptions(bootp);
        Assert.Equal((byte)DhcpMessageType.Ack, Assert.Single(options[53]));
    }

    [Fact]
    public void Ignores_non_dhcp_and_reply_packets()
    {
        var request = BuildRequestFrame(DhcpMessageType.Discover);
        request[42] = DhcpConstants.BootReply;
        Assert.False(DhcpPacket.TryParseRequest(request, out _, out _, out _));
    }

    private static uint Ip(byte a, byte b, byte c, byte d)
        => (uint)(a << 24 | b << 16 | c << 8 | d);

    private static byte[] BuildRequestFrame(
        DhcpMessageType messageType,
        uint requestedIpOption = 0,
        uint ciaddr = 0,
        bool bootpBroadcast = false)
    {
        var frame = new byte[400];
        var span = frame.AsSpan();
        span[..6].Fill(0xFF);
        ClientMac.CopyTo(span[6..12]);
        BinaryPrimitives.WriteUInt16BigEndian(span[12..], 0x0800);

        span[14] = 0x45;
        span[23] = 17;
        BinaryPrimitives.WriteUInt16BigEndian(span[16..], (ushort)(400 - 14));
        BinaryPrimitives.WriteUInt16BigEndian(span[34..], DhcpConstants.ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(span[36..], DhcpConstants.ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(span[38..], (ushort)(400 - 34));

        var bootp = span[42..];
        bootp[0] = DhcpConstants.BootRequest;
        bootp[1] = 1;
        bootp[2] = 6;
        if (bootpBroadcast)
            BinaryPrimitives.WriteUInt16BigEndian(bootp[10..], DhcpConstants.BootpBroadcastFlag);
        BinaryPrimitives.WriteUInt32BigEndian(bootp[4..], 0x12345678);
        BinaryPrimitives.WriteUInt32BigEndian(bootp[12..], ciaddr);
        ClientMac.CopyTo(bootp[28..34]);
        DhcpConstants.MagicCookie.CopyTo(bootp[DhcpConstants.MagicCookieOffset..]);

        var opt = DhcpConstants.MagicCookieOffset + 4;
        bootp[opt++] = 53;
        bootp[opt++] = 1;
        bootp[opt++] = (byte)messageType;
        if (requestedIpOption != 0)
        {
            bootp[opt++] = 50;
            bootp[opt++] = 4;
            BinaryPrimitives.WriteUInt32BigEndian(bootp[opt..], requestedIpOption);
            opt += 4;
        }

        bootp[opt] = 255;
        return frame;
    }

    private static Dictionary<byte, byte[]> ParseOptions(ReadOnlySpan<byte> bootp)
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

    private static ushort ComputeChecksumIncludingField(ReadOnlySpan<byte> header)
    {
        uint sum = 0;
        for (var i = 0; i < header.Length; i += 2)
            sum += BinaryPrimitives.ReadUInt16BigEndian(header[i..]);
        while ((sum >> 16) != 0)
            sum = (sum & 0xFFFF) + (sum >> 16);
        return (ushort)~sum;
    }
}
