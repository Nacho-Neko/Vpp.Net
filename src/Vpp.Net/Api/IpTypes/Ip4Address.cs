using System.Buffers.Binary;
using System.Net;

namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef u8 vl_api_ip4_address_t[4];
/// </code>
/// 手写:别名成字节数组的类型 DTO 表达不了.
/// </remarks>
public readonly record struct Ip4Address(uint Value) : IVppWire<Ip4Address>
{
    public static implicit operator Ip4Address(IPAddress address)
    {
        Span<byte> bytes = stackalloc byte[4];
        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || !address.TryWriteBytes(bytes, out _))
            throw new ArgumentException($"not an IPv4 address: {address}", nameof(address));
        return new Ip4Address(BinaryPrimitives.ReadUInt32BigEndian(bytes));
    }

    public IPAddress ToIPAddress()
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, Value);
        return new IPAddress(bytes);
    }

    public override string ToString() => ToIPAddress().ToString();

    int IVppWire.Size => 4;

    void IVppWire.Write(ref WireWriter w) => w.U32(Value);

    static Ip4Address IVppWire<Ip4Address>.Read(ref WireReader r) => new(r.U32());
}
