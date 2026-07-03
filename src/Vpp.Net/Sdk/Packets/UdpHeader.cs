using System.Buffers.Binary;

namespace Vpp.Net.Sdk.Packets;

/// <summary>UDP 头(8B)零拷贝视图.</summary>
public readonly ref struct UdpHeader
{
    private readonly ReadOnlySpan<byte> _frame;
    private readonly int _offset;

    public const int Size = 8;

    public UdpHeader(ReadOnlySpan<byte> frame, int offset)
    {
        _frame = frame;
        _offset = offset;
    }

    public ushort SourcePort => BinaryPrimitives.ReadUInt16BigEndian(_frame.Slice(_offset, 2));
    public ushort DestinationPort => BinaryPrimitives.ReadUInt16BigEndian(_frame.Slice(_offset + 2, 2));
    public ushort Length => BinaryPrimitives.ReadUInt16BigEndian(_frame.Slice(_offset + 4, 2));

    public static bool TryAt(ReadOnlySpan<byte> frame, int offset, out UdpHeader udp)
    {
        if (frame.Length < offset + Size)
        {
            udp = default;
            return false;
        }

        udp = new UdpHeader(frame, offset);
        return true;
    }
}
