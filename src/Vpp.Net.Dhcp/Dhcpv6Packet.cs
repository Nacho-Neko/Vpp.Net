using System.Buffers.Binary;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Dhcp;

/// <summary>DHCPv6 解析与 ADVERTISE/REPLY 构造.</summary>
public static class Dhcpv6Packet
{
    public const int MinReplyBytes = 128;

    public static bool TryParseRequest(
        ReadOnlySpan<byte> frame,
        out ReadOnlySpan<byte> clientMac,
        out Dhcpv6MessageType? messageType,
        out uint iaId,
        out ReadOnlySpan<byte> clientIdOption,
        out ReadOnlySpan<byte> transactionId)
    {
        clientMac = default;
        messageType = null;
        iaId = 1;
        clientIdOption = default;
        transactionId = default;

        if (!PacketHeaders.TryGetIpv6Udp(frame, out _, out _, out var udp, out var payload))
            return false;
        if (udp.DestinationPort != Dhcpv6Constants.ServerPort || udp.SourcePort != Dhcpv6Constants.ClientPort)
            return false;
        if (payload.Length < 4)
            return false;

        messageType = (Dhcpv6MessageType)payload[0];
        transactionId = payload.Slice(1, 3);

        if (messageType is not (Dhcpv6MessageType.Solicit or Dhcpv6MessageType.Request
            or Dhcpv6MessageType.Renew or Dhcpv6MessageType.Rebind
            or Dhcpv6MessageType.Confirm or Dhcpv6MessageType.Release
            or Dhcpv6MessageType.Decline or Dhcpv6MessageType.InformationRequest))
            return false;

        ScanOptions(payload[4..], out clientIdOption, out iaId);
        if (!TryExtractMacFromClientId(clientIdOption, out clientMac))
            return false;

        return true;
    }

    public static int WriteReply(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> requestFrame,
        Dhcpv6Lease lease,
        ReadOnlySpan<byte> serverGatewayV6,
        Dhcpv6MessageType replyType,
        ReadOnlySpan<byte> serverMac = default)
    {
        if (!PacketHeaders.TryGetIpv6Udp(requestFrame, out _, out var reqIp, out _, out var reqPayload))
            return 0;
        if (!TryParseRequest(requestFrame, out var clientMac, out var reqType, out var iaId, out var clientId, out var xid)
            || reqType is null || clientId.IsEmpty)
            return 0;

        if (replyType == Dhcpv6MessageType.Advertise && reqType is not Dhcpv6MessageType.Solicit)
            return 0;
        if (replyType == Dhcpv6MessageType.Reply && reqType is not (
            Dhcpv6MessageType.Request or Dhcpv6MessageType.Renew or Dhcpv6MessageType.Rebind))
            return 0;

        var effectiveIaId = iaId != 0 ? iaId : lease.IaId;
        var dhcpLen = BuildDhcpPayload(
            reqPayload,
            txBuffer,
            lease,
            serverGatewayV6,
            replyType,
            clientId,
            xid,
            effectiveIaId);
        if (dhcpLen <= 0)
            return 0;

        return FinishEthernetIpv6Udp(
            txBuffer,
            requestFrame,
            clientMac,
            reqIp.SourceAddress,
            serverGatewayV6,
            dhcpLen,
            serverMac);
    }

    private static int FinishEthernetIpv6Udp(
        Span<byte> txBuffer,
        ReadOnlySpan<byte> requestFrame,
        ReadOnlySpan<byte> clientMac,
        ReadOnlySpan<byte> clientIp,
        ReadOnlySpan<byte> serverIp,
        int dhcpLen,
        ReadOnlySpan<byte> serverMac)
    {
        if (clientMac.Length == 6)
            clientMac.CopyTo(txBuffer[..6]);
        else if (EthernetHeader.TryAt(requestFrame, out var eth))
            eth.SrcMac.CopyTo(txBuffer[..6]);

        WriteServerMac(txBuffer, serverMac, serverIp);

        BinaryPrimitives.WriteUInt16BigEndian(txBuffer[12..], EthernetHeader.EthertypeIpv6);

        var ipStart = EthernetHeader.Size;
        var udpStart = ipStart + Ipv6Header.Size;
        var totalFrame = EthernetHeader.Size + Ipv6Header.Size + UdpHeader.Size + dhcpLen;

        WriteIpv6Udp(txBuffer, ipStart, udpStart, dhcpLen, serverIp, clientIp);
        return totalFrame;
    }

    private static void WriteServerMac(Span<byte> txBuffer, ReadOnlySpan<byte> serverMac, ReadOnlySpan<byte> serverIp)
    {
        if (serverMac.Length == 6)
        {
            serverMac.CopyTo(txBuffer[6..12]);
            return;
        }

        txBuffer[6] = 0x02;
        txBuffer[7] = 0x5B;
        if (serverIp.Length >= 16)
            serverIp.Slice(10, 4).CopyTo(txBuffer[8..12]);
    }

    private static int BuildDhcpPayload(
        ReadOnlySpan<byte> reqPayload,
        Span<byte> txBuffer,
        Dhcpv6Lease lease,
        ReadOnlySpan<byte> serverGatewayV6,
        Dhcpv6MessageType replyType,
        ReadOnlySpan<byte> clientId,
        ReadOnlySpan<byte> transactionId,
        uint iaId)
    {
        var payloadStart = EthernetHeader.Size + Ipv6Header.Size + UdpHeader.Size;
        if (txBuffer.Length < payloadStart + MinReplyBytes)
            return 0;

        var reply = txBuffer[payloadStart..];
        reply[0] = (byte)replyType;
        transactionId.CopyTo(reply[1..4]);

        var opt = 4;
        opt = WriteOption(reply, opt, Dhcpv6Constants.OptClientId, clientId);
        opt = WriteServerId(reply, opt, serverGatewayV6);
        opt = WriteIaNa(reply, opt, iaId, lease);

        if (lease.DnsServer.Length >= 16)
            opt = WriteOption(reply, opt, Dhcpv6Constants.OptDnsRecursive, lease.DnsServer.AsSpan(0, 16));

        return opt;
    }

    private static int WriteServerId(Span<byte> reply, int opt, ReadOnlySpan<byte> gatewayV6)
    {
        Span<byte> duid = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(duid, Dhcpv6Constants.DuidTypeLinkLayer);
        BinaryPrimitives.WriteUInt16BigEndian(duid[2..], Dhcpv6Constants.HardwareTypeEthernet);
        duid[4] = 0x02;
        duid[5] = 0x5B;
        if (gatewayV6.Length >= 16)
            gatewayV6.Slice(12, 4).CopyTo(duid[6..10]);
        return WriteOption(reply, opt, Dhcpv6Constants.OptServerId, duid);
    }

    private static int WriteIaNa(Span<byte> reply, int opt, uint iaId, Dhcpv6Lease lease)
    {
        var iaBodyLen = 12;
        foreach (var addr in lease.Addresses)
        {
            if (addr.Length >= 16)
                iaBodyLen += 4 + 24;
        }
        if (reply.Length < opt + 4 + iaBodyLen)
            return opt;

        BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt, 2), Dhcpv6Constants.OptIaNa);
        BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt + 2, 2), (ushort)iaBodyLen);
        opt += 4;

        BinaryPrimitives.WriteUInt32BigEndian(reply.Slice(opt, 4), iaId);
        BinaryPrimitives.WriteUInt32BigEndian(reply.Slice(opt + 4, 4), 0); // T1
        BinaryPrimitives.WriteUInt32BigEndian(reply.Slice(opt + 8, 4), 0); // T2
        opt += 12;

        foreach (var addr in lease.Addresses)
        {
            if (addr.Length < 16)
                continue;
            BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt, 2), Dhcpv6Constants.OptIaAddr);
            BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt + 2, 2), 24);
            opt += 4;
            addr.AsSpan(0, 16).CopyTo(reply.Slice(opt, 16));
            opt += 16;
            BinaryPrimitives.WriteUInt32BigEndian(reply.Slice(opt, 4), Dhcpv6Constants.PermanentLifetime);
            opt += 4;
            BinaryPrimitives.WriteUInt32BigEndian(reply.Slice(opt, 4), Dhcpv6Constants.PermanentLifetime);
            opt += 4;
        }

        return opt;
    }

    private static int WriteOption(Span<byte> reply, int opt, ushort code, ReadOnlySpan<byte> data)
    {
        BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt, 2), code);
        BinaryPrimitives.WriteUInt16BigEndian(reply.Slice(opt + 2, 2), (ushort)data.Length);
        data.CopyTo(reply[(opt + 4)..]);
        return opt + 4 + data.Length;
    }

    private static void ScanOptions(ReadOnlySpan<byte> options, out ReadOnlySpan<byte> clientId, out uint iaId)
    {
        clientId = default;
        iaId = 1;
        var i = 0;
        while (i + 4 <= options.Length)
        {
            var code = BinaryPrimitives.ReadUInt16BigEndian(options.Slice(i, 2));
            var len = BinaryPrimitives.ReadUInt16BigEndian(options.Slice(i + 2, 2));
            i += 4;
            if (i + len > options.Length)
                break;

            var data = options.Slice(i, len);
            if (code == Dhcpv6Constants.OptClientId)
                clientId = data;
            else if (code == Dhcpv6Constants.OptIaNa && len >= 12)
                iaId = BinaryPrimitives.ReadUInt32BigEndian(data);

            i += len;
        }
    }

    internal static bool TryExtractMacFromClientId(ReadOnlySpan<byte> clientId, out ReadOnlySpan<byte> mac)
    {
        mac = default;
        if (clientId.Length < 10)
            return false;

        var duidType = BinaryPrimitives.ReadUInt16BigEndian(clientId);
        if (duidType == Dhcpv6Constants.DuidTypeLinkLayer
            && BinaryPrimitives.ReadUInt16BigEndian(clientId.Slice(2, 2)) == Dhcpv6Constants.HardwareTypeEthernet
            && clientId.Length >= 10)
        {
            mac = clientId.Slice(4, 6);
            return true;
        }

        return false;
    }

    private static void WriteIpv6Udp(
        Span<byte> buffer,
        int ipStart,
        int udpStart,
        int payloadLen,
        ReadOnlySpan<byte> sourceIp,
        ReadOnlySpan<byte> destIp)
    {
        buffer[ipStart] = 0x60;
        buffer[ipStart + 1] = 0;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(ipStart + 4, 2), (ushort)(UdpHeader.Size + payloadLen));
        buffer[ipStart + 6] = Ipv6Header.NextHeaderUdp;
        buffer[ipStart + 7] = 64;
        sourceIp.CopyTo(buffer.Slice(ipStart + 8, 16));
        destIp.CopyTo(buffer.Slice(ipStart + 24, 16));

        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(udpStart, 2), Dhcpv6Constants.ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(udpStart + 2, 2), Dhcpv6Constants.ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(udpStart + 4, 2), (ushort)(UdpHeader.Size + payloadLen));
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(udpStart + 6, 2), 0);

        var checksum = UdpChecksumV6(
            sourceIp,
            destIp,
            buffer.Slice(udpStart, UdpHeader.Size + payloadLen));
        BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(udpStart + 6, 2), checksum);
    }

    internal static ushort UdpChecksumV6(ReadOnlySpan<byte> src, ReadOnlySpan<byte> dst, ReadOnlySpan<byte> udp)
    {
        uint sum = 0;
        sum += Sum16Be(src);
        sum += Sum16Be(dst);
        sum += 17u; // next header
        sum += (uint)udp.Length;
        sum += Sum16Be(udp);
        while (sum >> 16 != 0)
            sum = (sum & 0xFFFF) + (sum >> 16);
        var result = (ushort)~sum;
        return result == 0 ? (ushort)0xFFFF : result;
    }

    private static uint Sum16Be(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        var i = 0;
        for (; i + 1 < data.Length; i += 2)
            sum += BinaryPrimitives.ReadUInt16BigEndian(data.Slice(i, 2));
        if ((data.Length & 1) != 0)
            sum += (uint)(data[^1] << 8);
        return sum;
    }
}
