using System.Buffers.Binary;

namespace Vpp.Net.Sdk.Packets;

/// <summary>Ethernet II 头(14B)零拷贝视图.</summary>
public readonly ref struct EthernetHeader
{
    private readonly ReadOnlySpan<byte> _frame;

    public const int Size = 14;
    public const ushort EthertypeIpv4 = 0x0800;
    public const ushort EthertypeIpv6 = 0x86DD;

    public EthernetHeader(ReadOnlySpan<byte> frame) => _frame = frame;

    public ReadOnlySpan<byte> DestMac => _frame[..6];
    public ReadOnlySpan<byte> SrcMac => _frame.Slice(6, 6);
    public ushort EtherType => BinaryPrimitives.ReadUInt16BigEndian(_frame.Slice(12, 2));

    public static bool TryAt(ReadOnlySpan<byte> frame, out EthernetHeader eth)
    {
        if (frame.Length < Size)
        {
            eth = default;
            return false;
        }

        eth = new EthernetHeader(frame);
        return true;
    }
}
