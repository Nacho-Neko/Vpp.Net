namespace Vpp.Net.Sdk.Packets;

/// <summary>单包零拷贝视图;bytes 指向 memif region,不拥有内存.</summary>
public readonly ref struct PacketView
{
    public ReadOnlySpan<byte> Bytes { get; }

    public PacketView(ReadOnlySpan<byte> bytes) => Bytes = bytes;

    public bool TryGetEthernet(out EthernetHeader eth) => EthernetHeader.TryAt(Bytes, out eth);

    public bool TryGetIpv4Udp(
        out EthernetHeader ethernet,
        out Ipv4Header ip,
        out UdpHeader udp,
        out ReadOnlySpan<byte> payload)
        => PacketHeaders.TryGetIpv4Udp(Bytes, out ethernet, out ip, out udp, out payload);

    public bool IsDhcpRequest() => PacketHeaders.IsDhcpClientToServer(Bytes);
}
