using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class CreateVhostUserIf : IVppCodecMessage
{
    public string MessageName => "create_vhost_user_if";
    public string CrcString => "c785c6fc";
    public VppMessageType MessageType => VppMessageType.Request;

    public bool IsServer { get; set; } = true;
    public string SockFilename { get; set; } = "";
    public bool Renumber { get; set; }
    public bool DisableMrgRxbuf { get; set; } = true;
    public bool DisableIndirectDesc { get; set; }
    public bool EnableGso { get; set; }
    public bool EnablePacked { get; set; }
    public uint CustomDevInstance { get; set; } = VppConstants.InvalidIndex;
    public bool UseCustomMac { get; set; }
    public byte[] MacAddress { get; set; } = new byte[6];
    public string Tag { get; set; } = "";

    public int Size => 1 + 256 + 1 + 1 + 1 + 1 + 1 + 4 + 1 + 6 + 64;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsServer);
        buf.EncodeString(SockFilename, 256);
        buf.EncodeBool(Renumber);
        buf.EncodeBool(DisableMrgRxbuf);
        buf.EncodeBool(DisableIndirectDesc);
        buf.EncodeBool(EnableGso);
        buf.EncodeBool(EnablePacked);
        buf.EncodeU32(CustomDevInstance);
        buf.EncodeBool(UseCustomMac);
        buf.EncodeBytes(MacAddress, 6);
        buf.EncodeString(Tag, 64);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class CreateVhostUserIfReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "create_vhost_user_if_reply";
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

public sealed class DeleteVhostUserIf : IVppCodecMessage
{
    public string MessageName => "delete_vhost_user_if";
    public string CrcString => "f9e6675e";
    public VppMessageType MessageType => VppMessageType.Request;
    public uint SwIfIndex { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload)
        => WireBuffer.Writer(payload).EncodeU32(SwIfIndex);

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class DeleteVhostUserIfReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "delete_vhost_user_if_reply";
    public string CrcString => "e8d4e804";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
        => Response = WireBuffer.Reader(payload).DecodeI32();
}
