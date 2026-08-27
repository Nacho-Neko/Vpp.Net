using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

/// <summary>手写 BinApi(集成测试所需子集;完整生成待 BinApiGen 完善).</summary>
public static class VppConstants
{
    public const uint InvalidIndex = uint.MaxValue;
    public const uint IfStatusAdminUp = 1;
    public const uint L2PortTypeNormal = 0;
    public const byte ClassifyActionNone = 0;
    public const ushort VxlanDefaultPort = 4789;
    public const uint FibPathTypeNormal = 0;
    public const uint FibPathFlagNone = 0;
    public const uint FibPathNhProtoIp4 = 0;

    /// <summary>VPP <c>VNET_API_ERROR_IF_ALREADY_EXISTS</c>.</summary>
    public const int IfAlreadyExists = -79;
}

public sealed class ShowVersion : IVppCodecMessage
{
    public string MessageName => "show_version";
    public string CrcString => "51077d14";
    public VppMessageType MessageType => VppMessageType.Request;
    public int Size => 0;
    public void EncodePayload(Span<byte> payload) { }
    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class ShowVersionReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "show_version_reply";
    public string CrcString => "c919bde1";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public string Program { get; set; } = "";
    public string Version { get; set; } = "";
    public string BuildDate { get; set; } = "";
    public string BuildDirectory { get; set; } = "";
    public int Size => 4 + 32 + 32 + 32 + 256;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        Program = buf.DecodeString(32);
        Version = buf.DecodeString(32);
        BuildDate = buf.DecodeString(32);
        BuildDirectory = buf.DecodeString(256);
    }
}

public sealed class CreateLoopback : IVppCodecMessage
{
    public string MessageName => "create_loopback";
    public string CrcString => "42bb5d22";
    public VppMessageType MessageType => VppMessageType.Request;
    public byte[] MacAddress { get; set; } = new byte[6];
    public int Size => 6;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBytes(MacAddress, 6);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class CreateLoopbackReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "create_loopback_reply";
    public string CrcString => "5383d31f";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public uint SwIfIndex { get; set; }
    public int Size => 8;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        SwIfIndex = buf.DecodeU32();
    }
}

public sealed class DeleteLoopback : IVppCodecMessage
{
    public string MessageName => "delete_loopback";
    public string CrcString => "f9e6675e";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint SwIfIndex { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload)
    {
        WireBuffer.Writer(payload).EncodeU32(SwIfIndex);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class DeleteLoopbackReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "delete_loopback_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class SwInterfaceSetFlags : IVppCodecMessage
{
    public string MessageName => "sw_interface_set_flags";
    public string CrcString => "f5aec1b8";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint SwIfIndex { get; set; }
    public uint Flags { get; set; }
    public int Size => 8;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeU32(Flags);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class SwInterfaceSetFlagsReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "sw_interface_set_flags_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class SwInterfaceAddDelAddress : IVppCodecMessage
{
    public string MessageName => "sw_interface_add_del_address";
    public string CrcString => "5463d73b";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint SwIfIndex { get; set; }
    public bool IsAdd { get; set; } = true;
    public bool DelAll { get; set; }
    public byte[] Prefix { get; set; } = new byte[18];
    public int Size => 4 + 1 + 1 + 18;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeBool(IsAdd);
        buf.EncodeBool(DelAll);
        buf.EncodeBytes(Prefix, 18);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class SwInterfaceAddDelAddressReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "sw_interface_add_del_address_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class BridgeDomainAddDel : IVppCodecMessage
{
    public string MessageName => "bridge_domain_add_del";
    public string CrcString => "600b7170";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint BdId { get; set; }
    public bool Flood { get; set; } = true;
    public bool UuFlood { get; set; } = true;
    public bool Forward { get; set; } = true;
    public bool Learn { get; set; } = true;
    public bool ArpTerm { get; set; }
    public bool ArpUfwd { get; set; }
    public byte MacAge { get; set; }
    public string BdTag { get; set; } = "";
    public bool IsAdd { get; set; } = true;
    public int Size => 4 + 6 + 1 + 64 + 1;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(BdId);
        buf.EncodeBool(Flood);
        buf.EncodeBool(UuFlood);
        buf.EncodeBool(Forward);
        buf.EncodeBool(Learn);
        buf.EncodeBool(ArpTerm);
        buf.EncodeBool(ArpUfwd);
        buf.EncodeU8(MacAge);
        buf.EncodeString(BdTag, 64);
        buf.EncodeBool(IsAdd);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class BridgeDomainAddDelReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "bridge_domain_add_del_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class SwInterfaceSetL2Bridge : IVppCodecMessage
{
    public string MessageName => "sw_interface_set_l2_bridge";
    public string CrcString => "d0678b13";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint RxSwIfIndex { get; set; }
    public uint BdId { get; set; }
    public uint PortType { get; set; }
    public byte Shg { get; set; }
    public bool Enable { get; set; } = true;
    public int Size => 4 + 4 + 4 + 1 + 1;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(RxSwIfIndex);
        buf.EncodeU32(BdId);
        buf.EncodeU32(PortType);
        buf.EncodeU8(Shg);
        buf.EncodeBool(Enable);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class SwInterfaceSetL2BridgeReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "sw_interface_set_l2_bridge_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class ClassifyAddDelTable : IVppCodecMessage
{
    public string MessageName => "classify_add_del_table";
    public string CrcString => "6849e39e";
    public VppMessageType MessageType => VppMessageType.Request;
    public bool IsAdd { get; set; } = true;
    public bool DelChain { get; set; }
    public uint TableIndex { get; set; } = VppConstants.InvalidIndex;
    public uint Nbuckets { get; set; } = 2;
    public uint MemorySize { get; set; } = 2 << 20;
    public uint SkipNVectors { get; set; } = 1;
    public uint MatchNVectors { get; set; } = 1;
    public uint NextTableIndex { get; set; } = VppConstants.InvalidIndex;
    public uint MissNextIndex { get; set; }
    public byte CurrentDataFlag { get; set; }
    public short CurrentDataOffset { get; set; }
    public byte[] Mask { get; set; } = new byte[16];

    public int Size => 2 + (4 * 7) + 1 + 2 + 4 + Mask.Length;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsAdd);
        buf.EncodeBool(DelChain);
        buf.EncodeU32(TableIndex);
        buf.EncodeU32(Nbuckets);
        buf.EncodeU32(MemorySize);
        buf.EncodeU32(SkipNVectors);
        buf.EncodeU32(MatchNVectors);
        buf.EncodeU32(NextTableIndex);
        buf.EncodeU32(MissNextIndex);
        buf.EncodeU8(CurrentDataFlag);
        buf.EncodeI16(CurrentDataOffset);
        buf.EncodeU32((uint)Mask.Length);
        buf.EncodeBytes(Mask, Mask.Length);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class ClassifyAddDelTableReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "classify_add_del_table_reply";
    public string CrcString => "05486349";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public uint NewTableIndex { get; set; }
    public uint SkipNVectors { get; set; }
    public uint MatchNVectors { get; set; }
    public int Size => 16;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        NewTableIndex = buf.DecodeU32();
        SkipNVectors = buf.DecodeU32();
        MatchNVectors = buf.DecodeU32();
    }
}

public sealed class ClassifyAddDelSession : IVppCodecMessage
{
    public string MessageName => "classify_add_del_session";
    public string CrcString => "f20879f0";
    public VppMessageType MessageType => VppMessageType.Request;
    public bool IsAdd { get; set; } = true;
    public uint TableIndex { get; set; }
    public uint HitNextIndex { get; set; } = VppConstants.InvalidIndex;
    public uint OpaqueIndex { get; set; } = VppConstants.InvalidIndex;
    public int Advance { get; set; }
    public byte Action { get; set; }
    public uint Metadata { get; set; }
    public byte[] Match { get; set; } = new byte[16];

    public int Size => 1 + 4 + 4 + 4 + 4 + 1 + 4 + 4 + Match.Length;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsAdd);
        buf.EncodeU32(TableIndex);
        buf.EncodeU32(HitNextIndex);
        buf.EncodeU32(OpaqueIndex);
        buf.EncodeI32(Advance);
        buf.EncodeU8(Action);
        buf.EncodeU32(Metadata);
        buf.EncodeU32((uint)Match.Length);
        buf.EncodeBytes(Match, Match.Length);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class ClassifyAddDelSessionReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "classify_add_del_session_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class ClassifySetInterfaceIpTable : IVppCodecMessage
{
    public string MessageName => "classify_set_interface_ip_table";
    public string CrcString => "e0b097c7";
    public VppMessageType MessageType => VppMessageType.Request;
    public bool IsIpv6 { get; set; }
    public uint SwIfIndex { get; set; }
    public uint TableIndex { get; set; }
    public int Size => 1 + 4 + 4;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsIpv6);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeU32(TableIndex);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class ClassifySetInterfaceIpTableReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "classify_set_interface_ip_table_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}

public sealed class RetvalReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "retval_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        Response = WireBuffer.Reader(payload).DecodeI32();
    }
}
