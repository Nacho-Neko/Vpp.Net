using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class IpRouteAddDel : IVppCodecMessage
{
    public string MessageName => "ip_route_add_del";
    public string CrcString => "b8ecfe0d";
    public VppMessageType MessageType => VppMessageType.Request;

    public bool IsAdd { get; set; } = true;
    public bool IsMultipath { get; set; }
    public byte[] Route { get; set; } = [];

    public int Size => 1 + 1 + Route.Length;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsAdd);
        buf.EncodeBool(IsMultipath);
        buf.EncodeBytes(Route, Route.Length);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class IpRouteAddDelReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "ip_route_add_del_reply";
    public string CrcString => "1992deab";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public uint StatsIndex { get; set; }
    public int Size => 8;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        StatsIndex = buf.DecodeU32();
    }
}
