using System.Buffers.Binary;

namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ethernet/ethernet_types.api (VPP 26.06)
/// <code>
/// typedef u8 vl_api_mac_address_t[6];
/// </code>
/// 手写:别名成字节数组的类型 DTO 表达不了.六个字节放在一个 ulong 的低 48 位里.
/// </remarks>
public readonly record struct MacAddress : IVppWire<MacAddress>
{
    private readonly ulong _value;

    public MacAddress(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != 6)
            throw new ArgumentException($"MAC address must be 6 bytes, got {bytes.Length}", nameof(bytes));
        _value = (ulong)BinaryPrimitives.ReadUInt16BigEndian(bytes) << 32 | BinaryPrimitives.ReadUInt32BigEndian(bytes[2..]);
    }

    /// <summary><c>52:54:00:12:34:56</c>;分隔符用 <c>-</c> 或不写也行,大小写都行.</summary>
    public static MacAddress Parse(string text) => new(Convert.FromHexString(text.Replace(":", "").Replace("-", "")));

    public void CopyTo(Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt16BigEndian(destination, (ushort)(_value >> 32));
        BinaryPrimitives.WriteUInt32BigEndian(destination[2..], (uint)_value);
    }

    public override string ToString()
        => $"{(byte)(_value >> 40):x2}:{(byte)(_value >> 32):x2}:{(byte)(_value >> 24):x2}:{(byte)(_value >> 16):x2}:{(byte)(_value >> 8):x2}:{(byte)_value:x2}";

    int IVppWire.Size => 6;

    void IVppWire.Write(ref WireWriter w)
    {
        w.U16((ushort)(_value >> 32));
        w.U32((uint)_value);
    }

    static MacAddress IVppWire<MacAddress>.Read(ref WireReader r)
    {
        Span<byte> bytes = stackalloc byte[6];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, r.U16());
        BinaryPrimitives.WriteUInt32BigEndian(bytes[2..], r.U32());
        return new MacAddress(bytes);
    }
}
