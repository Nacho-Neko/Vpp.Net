using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

/// <summary>VPP <c>af_packet_create</c>:把内核网卡挂成 host-interface(无需 DPDK 插件).</summary>
public sealed class AfPacketCreate : IVppCodecMessage
{
    public string MessageName => "af_packet_create";
    public string CrcString => "a190415f";
    public VppMessageType MessageType => VppMessageType.Request;

    public byte[] HwAddr { get; set; } = new byte[6];
    public bool UseRandomHwAddr { get; set; } = true;
    public string HostIfName { get; set; } = "";

    public int Size => 6 + 1 + 64;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBytes(HwAddr, 6);
        buf.EncodeBool(UseRandomHwAddr);
        buf.EncodeString(HostIfName, 64);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class AfPacketCreateReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "af_packet_create_reply";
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
