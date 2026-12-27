using System.Buffers.Binary;
using System.Net;

namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef u8 vl_api_ip6_address_t[16];
/// </code>
/// 手写:别名成字节数组的类型 DTO 表达不了.
/// </remarks>
public readonly record struct Ip6Address(UInt128 Value) : IVppWire<Ip6Address>
{
    public static implicit operator Ip6Address(IPAddress address)
    {
        Span<byte> bytes = stackalloc byte[16];
        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6 || !address.TryWriteBytes(bytes, out _))
            throw new ArgumentException($"not an IPv6 address: {address}", nameof(address));
        return new Ip6Address(BinaryPrimitives.ReadUInt128BigEndian(bytes));
    }

    public IPAddress ToIPAddress()
    {
        Span<byte> bytes = stackalloc byte[16];
        BinaryPrimitives.WriteUInt128BigEndian(bytes, Value);
        return new IPAddress(bytes);
    }

    public override string ToString() => ToIPAddress().ToString();

    int IVppWire.Size => 16;

    void IVppWire.Write(ref WireWriter w) => w.U128(Value);

    static Ip6Address IVppWire<Ip6Address>.Read(ref WireReader r) => new(r.U128());
}
