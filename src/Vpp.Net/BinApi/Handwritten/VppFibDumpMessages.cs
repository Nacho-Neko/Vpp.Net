using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class IpRouteDump : IVppCodecMessage
{
    public string MessageName => "ip_route_dump";
    public string CrcString => "b9d2e09e";
    public VppMessageType MessageType => VppMessageType.Request;

    public uint TableId { get; set; }
    public bool IsIp6 { get; set; }
    public string Name { get; set; } = "";

    public int Size => 4 + 1 + 64;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(TableId);
        buf.EncodeBool(IsIp6);
        buf.EncodeString(Name, 64);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class IpRouteDetails : IVppCodecMessage
{
    public string MessageName => "ip_route_details";
    public string CrcString => "bda8f315";
    public VppMessageType MessageType => VppMessageType.Reply;

    public IpRouteEntry Route { get; private set; } = IpRouteEntry.Empty;

    public int Size => 0;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
        => Route = VppWireTypes.DecodeIpRoute(payload);
}

public readonly record struct IpRouteEntry(
    uint TableId,
    uint StatsIndex,
    byte PrefixA,
    byte PrefixB,
    byte PrefixC,
    byte PrefixD,
    byte PrefixLen,
    byte PathCount)
{
    public static IpRouteEntry Empty => new(0, 0, 0, 0, 0, 0, 0, 0);

    public string PrefixText
        => PrefixLen == 0 ? "0.0.0.0/0" : $"{PrefixA}.{PrefixB}.{PrefixC}.{PrefixD}/{PrefixLen}";
}
