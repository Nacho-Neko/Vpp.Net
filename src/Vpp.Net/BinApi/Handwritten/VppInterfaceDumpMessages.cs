using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

/// <summary>
/// VPP <c>sw_interface_dump</c>（interface.api 3.2.x, CRC 对齐 <c>sw_interface_set_flags</c> f5aec1b8 同代）.
/// </summary>
public sealed class SwInterfaceDump : IVppCodecMessage
{
    public string MessageName => "sw_interface_dump";
    public string CrcString => "aa610c27";
    public VppMessageType MessageType => VppMessageType.Request;

    /// <summary>~0 / 0 表示 dump 全部.</summary>
    public uint SwIfIndex { get; set; } = uint.MaxValue;

    public bool NameFilterValid { get; set; }

    /// <summary>变长 <c>string name_filter[]</c>.</summary>
    public string NameFilter { get; set; } = "";

    public int Size => 4 + 1 + 4 + NameFilter.Length;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeBool(NameFilterValid);
        buf.EncodeString(NameFilter, 0);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        SwIfIndex = buf.DecodeU32();
        NameFilterValid = buf.DecodeBool();
        NameFilter = buf.DecodeString(0);
    }
}

/// <summary>VPP <c>sw_interface_details</c>（CRC 6c221fc7）.</summary>
public sealed class SwInterfaceDetails : IVppCodecMessage
{
    public string MessageName => "sw_interface_details";
    public string CrcString => "6c221fc7";
    public VppMessageType MessageType => VppMessageType.Reply;

    public uint SwIfIndex { get; set; }
    public uint SupSwIfIndex { get; set; }
    public byte[] L2Address { get; set; } = new byte[6];
    public uint Flags { get; set; }
    public uint Type { get; set; }
    public uint LinkDuplex { get; set; }
    public uint LinkSpeed { get; set; }
    public ushort LinkMtu { get; set; }

    /// <summary>每协议 MTU：0 L3 / 1 IP4 / 2 IP6 / 3 MPLS.</summary>
    public uint[] Mtu { get; set; } = [0, 0, 0, 0];

    public uint SubId { get; set; }
    public byte SubNumberOfTags { get; set; }
    public ushort SubOuterVlanId { get; set; }
    public ushort SubInnerVlanId { get; set; }
    public uint SubIfFlags { get; set; }
    public uint VtrOp { get; set; }
    public uint VtrPushDot1q { get; set; }
    public uint VtrTag1 { get; set; }
    public uint VtrTag2 { get; set; }
    public ushort OuterTag { get; set; }
    public byte[] BDmac { get; set; } = new byte[6];
    public byte[] BSmac { get; set; } = new byte[6];
    public ushort BVlanid { get; set; }
    public uint ISid { get; set; }
    public string InterfaceName { get; set; } = "";
    public string InterfaceDevType { get; set; } = "";
    public string Tag { get; set; } = "";

    public int Size => 289;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeU32(SupSwIfIndex);
        buf.EncodeBytes(L2Address, 6);
        buf.EncodeU32(Flags);
        buf.EncodeU32(Type);
        buf.EncodeU32(LinkDuplex);
        buf.EncodeU32(LinkSpeed);
        buf.EncodeU16(LinkMtu);
        for (var i = 0; i < 4; i++)
            buf.EncodeU32(i < Mtu.Length ? Mtu[i] : 0);
        buf.EncodeU32(SubId);
        buf.EncodeU8(SubNumberOfTags);
        buf.EncodeU16(SubOuterVlanId);
        buf.EncodeU16(SubInnerVlanId);
        buf.EncodeU32(SubIfFlags);
        buf.EncodeU32(VtrOp);
        buf.EncodeU32(VtrPushDot1q);
        buf.EncodeU32(VtrTag1);
        buf.EncodeU32(VtrTag2);
        buf.EncodeU16(OuterTag);
        buf.EncodeBytes(BDmac, 6);
        buf.EncodeBytes(BSmac, 6);
        buf.EncodeU16(BVlanid);
        buf.EncodeU32(ISid);
        buf.EncodeString(InterfaceName, 64);
        buf.EncodeString(InterfaceDevType, 64);
        buf.EncodeString(Tag, 64);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        SwIfIndex = buf.DecodeU32();
        SupSwIfIndex = buf.DecodeU32();
        L2Address = buf.DecodeFixedBytes(6);
        Flags = buf.DecodeU32();
        Type = buf.DecodeU32();
        LinkDuplex = buf.DecodeU32();
        LinkSpeed = buf.DecodeU32();
        LinkMtu = buf.DecodeU16();
        Mtu =
        [
            buf.DecodeU32(),
            buf.DecodeU32(),
            buf.DecodeU32(),
            buf.DecodeU32()
        ];
        SubId = buf.DecodeU32();
        SubNumberOfTags = buf.DecodeU8();
        SubOuterVlanId = buf.DecodeU16();
        SubInnerVlanId = buf.DecodeU16();
        SubIfFlags = buf.DecodeU32();
        VtrOp = buf.DecodeU32();
        VtrPushDot1q = buf.DecodeU32();
        VtrTag1 = buf.DecodeU32();
        VtrTag2 = buf.DecodeU32();
        OuterTag = buf.DecodeU16();
        BDmac = buf.DecodeFixedBytes(6);
        BSmac = buf.DecodeFixedBytes(6);
        BVlanid = buf.DecodeU16();
        ISid = buf.DecodeU32();
        InterfaceName = buf.DecodeString(64);
        InterfaceDevType = buf.DecodeString(64);
        Tag = buf.DecodeString(64);
    }
}
