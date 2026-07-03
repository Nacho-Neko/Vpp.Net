using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class InputAclSetInterface : IVppCodecMessage
{
    public string MessageName => "input_acl_set_interface";
    public string CrcString => "de7ad708";
    public VppMessageType MessageType => VppMessageType.Request;

    public uint SwIfIndex { get; set; }
    public uint Ip4TableIndex { get; set; } = VppConstants.InvalidIndex;
    public uint Ip6TableIndex { get; set; } = VppConstants.InvalidIndex;
    public uint L2TableIndex { get; set; } = VppConstants.InvalidIndex;
    public bool IsAdd { get; set; } = true;

    public int Size => 4 + 4 + 4 + 4 + 1;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(SwIfIndex);
        buf.EncodeU32(Ip4TableIndex);
        buf.EncodeU32(Ip6TableIndex);
        buf.EncodeU32(L2TableIndex);
        buf.EncodeBool(IsAdd);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class InputAclSetInterfaceReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "input_acl_set_interface_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
        => Response = WireBuffer.Reader(payload).DecodeI32();
}
