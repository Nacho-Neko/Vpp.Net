using System.Buffers.Binary;
using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Tests.Sdk;

public sealed class PacketHeaderTests
{
    [Fact]
    public void TryGetIpv4Udp_parses_udp_ports()
    {
        Span<byte> frame = stackalloc byte[64];
        frame.Clear();
        frame[12] = 0x08;
        frame[13] = 0x00;
        frame[14] = 0x45;
        frame[23] = 17;
        BinaryPrimitives.WriteUInt16BigEndian(frame[34..36], 68);
        BinaryPrimitives.WriteUInt16BigEndian(frame[36..38], 67);

        Assert.True(PacketHeaders.TryGetIpv4Udp(frame, out _, out _, out var udp, out _));
        Assert.Equal(68, udp.SourcePort);
        Assert.Equal(67, udp.DestinationPort);
        Assert.True(PacketHeaders.IsDhcpClientToServer(frame));
    }

    [Fact]
    public void EthernetHeader_TryAt_reads_ethertype()
    {
        Span<byte> frame = stackalloc byte[14];
        frame[12] = 0x08;
        frame[13] = 0x00;
        Assert.True(EthernetHeader.TryAt(frame, out var eth));
        Assert.Equal(EthernetHeader.EthertypeIpv4, eth.EtherType);
    }
}
