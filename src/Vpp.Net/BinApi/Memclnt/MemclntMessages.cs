using Vpp.Net.Api;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Memclnt;

/// <summary>memclnt bootstrap 消息(连接前 msg id 固定为 15;见 GoVPP socketclient).</summary>
public sealed class SockclntCreate : IVppCodecMessage
{
    public const ushort BootstrapMessageId = 15;

    public string MessageName => "sockclnt_create";
    public string CrcString => "455fb9c4";
    public VppMessageType MessageType => VppMessageType.Request;

    public string Name { get; set; } = "vpp.net";

    public int Size => 64;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeString(Name, fixedLength: 64);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class SockclntCreateReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "sockclnt_create_reply";
    public string CrcString => "35166268";
    public VppMessageType MessageType => VppMessageType.Reply;

    public int Response { get; set; }
    public uint Index { get; set; }
    public ushort Count { get; set; }
    public IReadOnlyList<MessageTableEntry> MessageTable { get; set; } = [];

    public int Size => 10; // base; variable part decoded separately

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        Index = buf.DecodeU32();
        Count = buf.DecodeU16();

        var entries = new List<MessageTableEntry>(Count);
        for (var i = 0; i < Count; i++)
        {
            var index = buf.DecodeU16();
            var nameBytes = buf.DecodeFixedBytes(64);
            var nul = Array.IndexOf(nameBytes, (byte)0);
            var name = System.Text.Encoding.UTF8.GetString(nul >= 0 ? nameBytes.AsSpan(0, nul) : nameBytes);
            entries.Add(new MessageTableEntry(name, index));
        }
        MessageTable = entries;
    }
}

public sealed record MessageTableEntry(string Name, ushort Index);

public sealed class SockclntDelete : IVppCodecMessage
{
    public string MessageName => "sockclnt_delete";
    public string CrcString => "8ac76db6";
    public VppMessageType MessageType => VppMessageType.Request;

    public uint Index { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(Index);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class SockclntDeleteReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "sockclnt_delete_reply";
    public string CrcString => "8f38b1ee";
    public VppMessageType MessageType => VppMessageType.Reply;

    public int Response { get; set; }
    public int Size => 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
    }
}

public sealed class ControlPing : IVppCodecMessage
{
    public string MessageName => "control_ping";
    public string CrcString => "51077d14";
    public VppMessageType MessageType => VppMessageType.Request;
    public int Size => 0;
    public void EncodePayload(Span<byte> payload) { }
    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class ControlPingReply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "control_ping_reply";
    public string CrcString => "f6b0b8ca";
    public VppMessageType MessageType => VppMessageType.Reply;
    public int Response { get; set; }
    public int Size => 4;
    public void EncodePayload(Span<byte> payload) { }
    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
    }
}
