using System.Buffers.Binary;

namespace Vpp.Net.Sdk.Packets;

/// <summary>IPv6 头(固定 40B,无扩展头)零拷贝视图.</summary>
public readonly ref struct Ipv6Header
{
    private readonly ReadOnlySpan<byte> _frame;
    private readonly int _offset;

    public const int Size = 40;
    public const byte NextHeaderUdp = 17;

    public Ipv6Header(ReadOnlySpan<byte> frame, int offset)
    {
        _frame = frame;
        _offset = offset;
    }

    public byte Version => (byte)(_frame[_offset] >> 4);
    public byte NextHeader => _frame[_offset + 6];
    public ushort PayloadLength => BinaryPrimitives.ReadUInt16BigEndian(_frame.Slice(_offset + 4, 2));
    public ReadOnlySpan<byte> SourceAddress => _frame.Slice(_offset + 8, 16);
    public ReadOnlySpan<byte> DestinationAddress => _frame.Slice(_offset + 24, 16);

    public static bool TryAt(ReadOnlySpan<byte> frame, int offset, out Ipv6Header ip)
    {
        ip = default;
        if (frame.Length < offset + Size)
            return false;

        ip = new Ipv6Header(frame, offset);
        return ip.Version == 6;
    }
}
