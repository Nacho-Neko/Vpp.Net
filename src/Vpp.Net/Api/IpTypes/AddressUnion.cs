namespace Vpp.Net.Api;

/// <remarks>
/// vnet/ip/ip_types.api (VPP 26.06)
/// <code>
/// typedef union __attribute__ ((packed)) _vl_api_address_union {
///     vl_api_ip4_address_t ip4;
///     vl_api_ip6_address_t ip6;
/// } vl_api_address_union_t;
/// </code>
/// 手写:联合体.16 字节,是哪一个成员由旁边的字段(地址族,下一跳协议)说明;ip4 占前 4 字节,后面是 0.
/// </remarks>
public readonly record struct AddressUnion : IVppWire<AddressUnion>
{
    private readonly UInt128 _value;

    private AddressUnion(UInt128 value) => _value = value;

    public Ip4Address Ip4 => new((uint)(_value >> 96));

    public Ip6Address Ip6 => new(_value);

    public static implicit operator AddressUnion(Ip4Address ip4) => new((UInt128)ip4.Value << 96);

    public static implicit operator AddressUnion(Ip6Address ip6) => new(ip6.Value);

    int IVppWire.Size => 16;

    void IVppWire.Write(ref WireWriter w) => w.U128(_value);

    static AddressUnion IVppWire<AddressUnion>.Read(ref WireReader r) => new(r.U128());
}
