using System.Buffers.Binary;

namespace Vpp.Net.Sdk.Packets;

/// <summary>IPv4 头(最小 20B)零拷贝视图.</summary>
public readonly ref struct Ipv4Header
{
    private readonly ReadOnlySpan<byte> _frame;
    private readonly int _offset;

    public Ipv4Header(ReadOnlySpan<byte> frame, int offset)
    {
        _frame = frame;
        _offset = offset;
    }

    public byte VersionAndIhl => _frame[_offset];
    public int Version => VersionAndIhl >> 4;
    public int IhlBytes => (VersionAndIhl & 0xF) * 4;
    public byte Protocol => _frame[_offset + 9];
    public ReadOnlySpan<byte> SourceAddress => _frame.Slice(_offset + 12, 4);
    public ReadOnlySpan<byte> DestinationAddress => _frame.Slice(_offset + 16, 4);

    public const byte ProtocolUdp = 17;

    public static bool TryAt(ReadOnlySpan<byte> frame, int offset, out Ipv4Header ip, out int headerBytes)
    {
        ip = default;
        headerBytes = 0;
        if (frame.Length < offset + 20)
            return false;

        ip = new Ipv4Header(frame, offset);
        if (ip.Version != 4)
            return false;

        headerBytes = ip.IhlBytes;
        if (headerBytes < 20 || frame.Length < offset + headerBytes)
            return false;

        return true;
    }
}
