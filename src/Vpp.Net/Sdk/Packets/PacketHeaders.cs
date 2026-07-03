namespace Vpp.Net.Sdk.Packets;

/// <summary>常用 L2/L3/L4 头解析组合.</summary>
public static class PacketHeaders
{
    public const ushort DhcpClientPort = 68;
    public const ushort DhcpServerPort = 67;

    public static bool TryGetIpv4Udp(
        ReadOnlySpan<byte> frame,
        out EthernetHeader ethernet,
        out Ipv4Header ip,
        out UdpHeader udp,
        out ReadOnlySpan<byte> payload)
    {
        ethernet = default;
        ip = default;
        udp = default;
        payload = default;

        if (!EthernetHeader.TryAt(frame, out ethernet) || ethernet.EtherType != EthernetHeader.EthertypeIpv4)
            return false;

        if (!Ipv4Header.TryAt(frame, EthernetHeader.Size, out ip, out var ipBytes))
            return false;

        if (ip.Protocol != Ipv4Header.ProtocolUdp)
            return false;

        var udpOffset = EthernetHeader.Size + ipBytes;
        if (!UdpHeader.TryAt(frame, udpOffset, out udp))
            return false;

        var payloadOffset = udpOffset + UdpHeader.Size;
        if (frame.Length <= payloadOffset)
        {
            payload = ReadOnlySpan<byte>.Empty;
            return true;
        }

        payload = frame[payloadOffset..];
        return true;
    }

    public const ushort Dhcpv6ClientPort = 546;
    public const ushort Dhcpv6ServerPort = 547;

    public static bool TryGetIpv6Udp(
        ReadOnlySpan<byte> frame,
        out EthernetHeader ethernet,
        out Ipv6Header ip,
        out UdpHeader udp,
        out ReadOnlySpan<byte> payload)
    {
        ethernet = default;
        ip = default;
        udp = default;
        payload = default;

        if (!EthernetHeader.TryAt(frame, out ethernet) || ethernet.EtherType != EthernetHeader.EthertypeIpv6)
            return false;

        if (!Ipv6Header.TryAt(frame, EthernetHeader.Size, out ip))
            return false;

        if (ip.NextHeader != Ipv6Header.NextHeaderUdp)
            return false;

        var udpOffset = EthernetHeader.Size + Ipv6Header.Size;
        if (!UdpHeader.TryAt(frame, udpOffset, out udp))
            return false;

        var payloadOffset = udpOffset + UdpHeader.Size;
        if (frame.Length <= payloadOffset)
        {
            payload = ReadOnlySpan<byte>.Empty;
            return true;
        }

        payload = frame[payloadOffset..];
        return true;
    }

    public static bool IsDhcpClientToServer(ReadOnlySpan<byte> frame)
    {
        if (!TryGetIpv4Udp(frame, out _, out _, out var udp, out _))
            return false;
        return udp.SourcePort == DhcpClientPort && udp.DestinationPort == DhcpServerPort;
    }

    public static bool IsDhcpv6ClientToServer(ReadOnlySpan<byte> frame)
    {
        if (!TryGetIpv6Udp(frame, out _, out _, out var udp, out _))
            return false;
        return udp.SourcePort == Dhcpv6ClientPort && udp.DestinationPort == Dhcpv6ServerPort;
    }
}
