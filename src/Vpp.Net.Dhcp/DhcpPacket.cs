using System.Buffers.Binary;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Dhcp;

/// <summary>BOOTP/DHCP 解析与应答构造(Span,无堆分配热路径).</summary>
public static class DhcpPacket
{
    /// <summary>BOOTP 应答最小长度(RFC 951/2131:UDP 荷载不足 300 字节部分客户端会丢弃).</summary>
    public const int MinBootpReplyBytes = 300;

    public static bool TryParseRequest(
        ReadOnlySpan<byte> frame,
        out ReadOnlySpan<byte> clientMac,
        out DhcpMessageType? messageType,
        out uint requestedIpHostOrder)
    {
        clientMac = default;
        messageType = null;
        requestedIpHostOrder = 0;

        if (!PacketHeaders.TryGetIpv4Udp(frame, out _, out _, out var udp, out var payload))
            return false;
        if (udp.DestinationPort != DhcpConstants.ServerPort || udp.SourcePort != DhcpConstants.ClientPort)
            return false;
        if (payload.Length < DhcpConstants.BootpHeaderSize + 4)
            return false;
        if (payload[0] != DhcpConstants.BootRequest)
            return false;

        clientMac = payload.Slice(28, 6);
        if (!payload.Slice(DhcpConstants.MagicCookieOffset, 4).SequenceEqual(DhcpConstants.MagicCookie))
            return false;

        messageType = ScanOptions(payload, out var requestedIpOption);
        if (messageType is null)
            return false;

        requestedIpHostOrder = requestedIpOption != 0
            ? requestedIpOption
            : BinaryPrimitives.ReadUInt32BigEndian(payload[12..16]);

        return messageType is DhcpMessageType.Discover
            or DhcpMessageType.Request
            or DhcpMessageType.Decline
            or DhcpMessageType.Release
            or DhcpMessageType.Inform;
    }

    /// <summary>构造 OFFER 或 ACK;返回帧长,失败返回 0.</summary>
    public static int WriteOfferReply(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> requestFrame,
        DhcpLease lease,
        ReadOnlySpan<byte> serverMac = default)
    {
        if (!PacketHeaders.TryGetIpv4Udp(requestFrame, out _, out _, out _, out var reqPayload))
            return 0;
        if (!TryParseRequest(requestFrame, out _, out var messageType, out _) || messageType is null)
            return 0;

        var replyType = messageType == DhcpMessageType.Request ? DhcpMessageType.Ack : DhcpMessageType.Offer;
        return WriteReply(txBuffer, reqPayload, lease, replyType, serverMac);
    }

    /// <summary>构造 NAK(RFC 2131:非法 REQUEST 时拒绝,避免客户端误用错误 IP).</summary>
    public static int WriteNak(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> requestFrame,
        uint serverIdentifierHostOrder,
        ReadOnlySpan<byte> serverMac = default)
    {
        if (!PacketHeaders.TryGetIpv4Udp(requestFrame, out _, out _, out _, out var reqPayload))
            return 0;
        if (!TryParseRequest(requestFrame, out _, out var messageType, out _) || messageType != DhcpMessageType.Request)
            return 0;

        var bootpLen = BuildBootpNak(reqPayload, txBuffer, serverIdentifierHostOrder);
        if (bootpLen <= 0)
            return 0;

        return FinishEthernetIpv4Udp(
            txBuffer,
            reqPayload,
            bootpLen,
            serverIdentifierHostOrder,
            serverMac);
    }

    private static int WriteReply(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> reqPayload,
        DhcpLease lease,
        DhcpMessageType replyType,
        ReadOnlySpan<byte> serverMac)
    {
        var bootpLen = BuildBootpReply(reqPayload, lease, txBuffer, replyType);
        if (bootpLen <= 0)
            return 0;

        return FinishEthernetIpv4Udp(
            txBuffer,
            reqPayload,
            bootpLen,
            lease.GatewayHostOrder,
            serverMac);
    }

    private static int FinishEthernetIpv4Udp(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> reqPayload,
        int bootpLen,
        uint serverIp,
        ReadOnlySpan<byte> serverMac)
    {
        var ipStart = EthernetHeader.Size;
        var udpStart = ipStart + 20;

        // RFC 2131 §4.1 + BOOTP flags:ciaddr!=0 单播(chaddr);否则看 broadcast 位或默认广播
        var clientIp = BinaryPrimitives.ReadUInt32BigEndian(reqPayload[12..16]);
        var bootpFlags = BinaryPrimitives.ReadUInt16BigEndian(reqPayload[10..12]);
        var useBroadcast = clientIp == 0
            && ((bootpFlags & DhcpConstants.BootpBroadcastFlag) != 0 || bootpFlags == 0);

        if (useBroadcast)
            txBuffer[..6].Fill(0xFF);
        else
            reqPayload.Slice(28, 6).CopyTo(txBuffer[..6]); // chaddr

        WriteServerMac(txBuffer, serverMac, serverIp);

        BinaryPrimitives.WriteUInt16BigEndian(txBuffer[12..], EthernetHeader.EthertypeIpv4);

        WriteIpv4Udp(
            txBuffer,
            ipStart,
            udpStart,
            bootpLen,
            sourceIp: serverIp,
            destIp: useBroadcast ? 0xFFFFFFFFu : clientIp,
            sourcePort: DhcpConstants.ServerPort,
            destPort: DhcpConstants.ClientPort);

        return EthernetHeader.Size + 20 + UdpHeader.Size + bootpLen;
    }

    private static void WriteServerMac(Span<byte> txBuffer, ReadOnlySpan<byte> serverMac, uint serverIp)
    {
        if (serverMac.Length == 6)
        {
            serverMac.CopyTo(txBuffer[6..12]);
            return;
        }

        txBuffer[6] = 0x02;
        txBuffer[7] = 0x5A;
        BinaryPrimitives.WriteUInt32BigEndian(txBuffer[8..12], serverIp);
    }

    private static DhcpMessageType? ScanOptions(ReadOnlySpan<byte> bootp, out uint requestedIp)
    {
        requestedIp = 0;
        DhcpMessageType? messageType = null;
        var i = DhcpConstants.MagicCookieOffset + 4;
        while (i < bootp.Length)
        {
            var code = bootp[i++];
            if (code == 255)
                break;
            if (code == 0)
                continue;
            if (i >= bootp.Length)
                break;
            var len = bootp[i++];
            if (i + len > bootp.Length)
                break;
            if (code == 53 && len >= 1)
                messageType = (DhcpMessageType)bootp[i];
            else if (code == 50 && len >= 4)
                requestedIp = BinaryPrimitives.ReadUInt32BigEndian(bootp.Slice(i, 4));
            i += len;
        }

        return messageType;
    }

    private static int BuildBootpReply(
        ReadOnlySpan<byte> request,
        DhcpLease lease,
        Span<byte> txBuffer,
        DhcpMessageType replyType)
    {
        var payloadStart = EthernetHeader.Size + 20 + UdpHeader.Size;
        if (txBuffer.Length < payloadStart + MinBootpReplyBytes)
            return 0;

        var reply = txBuffer[payloadStart..];
        request[..DhcpConstants.BootpHeaderSize].CopyTo(reply);
        reply[0] = DhcpConstants.BootReply;
        BinaryPrimitives.WriteUInt32BigEndian(reply[16..20], lease.AddressHostOrder); // yiaddr
        BinaryPrimitives.WriteUInt32BigEndian(reply[20..24], lease.GatewayHostOrder); // siaddr
        DhcpConstants.MagicCookie.CopyTo(reply[DhcpConstants.MagicCookieOffset..]);

        var opt = DhcpConstants.BootpHeaderSize + 4;
        reply[opt++] = 53;
        reply[opt++] = 1;
        reply[opt++] = (byte)replyType;

        reply[opt++] = 54;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], lease.GatewayHostOrder);
        opt += 4;

        reply[opt++] = 1;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], lease.MaskHostOrder);
        opt += 4;

        reply[opt++] = 3;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], lease.GatewayHostOrder);
        opt += 4;

        var dns = lease.DnsServerHostOrder != 0 ? lease.DnsServerHostOrder : lease.GatewayHostOrder;
        reply[opt++] = 6;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], dns);
        opt += 4;

        reply[opt++] = 51;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], lease.LeaseSeconds);
        opt += 4;

        reply[opt++] = 255;

        if (opt < MinBootpReplyBytes)
        {
            reply[opt..MinBootpReplyBytes].Clear();
            opt = MinBootpReplyBytes;
        }

        return opt;
    }

    private static int BuildBootpNak(ReadOnlySpan<byte> request, Span<byte> txBuffer, uint serverIdentifier)
    {
        var payloadStart = EthernetHeader.Size + 20 + UdpHeader.Size;
        if (txBuffer.Length < payloadStart + MinBootpReplyBytes)
            return 0;

        var reply = txBuffer[payloadStart..];
        request[..DhcpConstants.BootpHeaderSize].CopyTo(reply);
        reply[0] = DhcpConstants.BootReply;
        reply[16..24].Clear(); // yiaddr/siaddr 清零
        DhcpConstants.MagicCookie.CopyTo(reply[DhcpConstants.MagicCookieOffset..]);

        var opt = DhcpConstants.BootpHeaderSize + 4;
        reply[opt++] = 53;
        reply[opt++] = 1;
        reply[opt++] = (byte)DhcpMessageType.Nak;

        reply[opt++] = 54;
        reply[opt++] = 4;
        BinaryPrimitives.WriteUInt32BigEndian(reply[opt..], serverIdentifier);
        opt += 4;

        reply[opt++] = 255;

        if (opt < MinBootpReplyBytes)
        {
            reply[opt..MinBootpReplyBytes].Clear();
            opt = MinBootpReplyBytes;
        }

        return opt;
    }

    private static void WriteIpv4Udp(
        Span<byte> buffer,
        int ipStart,
        int udpStart,
        int payloadLen,
        uint sourceIp,
        uint destIp,
        ushort sourcePort,
        ushort destPort)
    {
        var totalLen = (ushort)(20 + UdpHeader.Size + payloadLen);
        buffer[ipStart] = 0x45;
        buffer[ipStart + 1] = 0;
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(ipStart + 2)..], totalLen);
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(ipStart + 4)..], 0);
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(ipStart + 6)..], 0);
        buffer[ipStart + 8] = 64;
        buffer[ipStart + 9] = 17;
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(ipStart + 10)..], 0);
        BinaryPrimitives.WriteUInt32BigEndian(buffer[(ipStart + 12)..], sourceIp);
        BinaryPrimitives.WriteUInt32BigEndian(buffer[(ipStart + 16)..], destIp);

        var checksum = Ipv4HeaderChecksum(buffer.Slice(ipStart, 20));
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(ipStart + 10)..], checksum);

        BinaryPrimitives.WriteUInt16BigEndian(buffer[udpStart..], sourcePort);
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(udpStart + 2)..], destPort);
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(udpStart + 4)..], (ushort)(UdpHeader.Size + payloadLen));
        BinaryPrimitives.WriteUInt16BigEndian(buffer[(udpStart + 6)..], 0);
    }

    /// <summary>标准 IPv4 头校验和(16-bit 反码和).</summary>
    internal static ushort Ipv4HeaderChecksum(ReadOnlySpan<byte> header)
    {
        uint sum = 0;
        for (var i = 0; i < header.Length - 1; i += 2)
            sum += BinaryPrimitives.ReadUInt16BigEndian(header[i..]);
        if ((header.Length & 1) != 0)
            sum += (uint)(header[^1] << 8);
        while ((sum >> 16) != 0)
            sum = (sum & 0xFFFF) + (sum >> 16);
        return (ushort)~sum;
    }
}
