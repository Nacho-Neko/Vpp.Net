using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class VxlanAddDelTunnelV3 : IVppCodecMessage
{
    public string MessageName => "vxlan_add_del_tunnel_v3";
    public string CrcString => "0072b037";
    public VppMessageType MessageType => VppMessageType.Request;

    public bool IsAdd { get; set; } = true;
    public uint Instance { get; set; } = VppConstants.InvalidIndex;
    public byte[] SrcAddress { get; set; } = new byte[VppWireTypes.AddressSize];
    public byte[] DstAddress { get; set; } = new byte[VppWireTypes.AddressSize];
    public ushort SrcPort { get; set; }
    public ushort DstPort { get; set; } = VppConstants.VxlanDefaultPort;
    public uint McastSwIfIndex { get; set; } = VppConstants.InvalidIndex;
    public uint EncapVrfId { get; set; }
    public uint DecapNextIndex { get; set; } = VppConstants.InvalidIndex;
    public uint Vni { get; set; }
    public bool IsL3 { get; set; }

    public int Size =>
        1 + 4 + VppWireTypes.AddressSize + VppWireTypes.AddressSize + 2 + 2 + 4 + 4 + 4 + 4 + 1;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsAdd);
        buf.EncodeU32(Instance);
        buf.EncodeBytes(SrcAddress, VppWireTypes.AddressSize);
        buf.EncodeBytes(DstAddress, VppWireTypes.AddressSize);
        buf.EncodeU16(SrcPort);
        buf.EncodeU16(DstPort);
        buf.EncodeU32(McastSwIfIndex);
        buf.EncodeU32(EncapVrfId);
        buf.EncodeU32(DecapNextIndex);
        buf.EncodeU32(Vni);
        buf.EncodeBool(IsL3);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class VxlanAddDelTunnelV3Reply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "vxlan_add_del_tunnel_v3_reply";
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
