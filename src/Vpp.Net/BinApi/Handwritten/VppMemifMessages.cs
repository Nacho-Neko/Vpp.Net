using Vpp.Net.Api;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

public sealed class MemifSocketFilenameAddDelV2 : IVppCodecMessage
{
    public string MessageName => "memif_socket_filename_add_del_v2";
    public string CrcString => "34223bdf";
    public VppMessageType MessageType => VppMessageType.Request;

    public bool IsAdd { get; set; } = true;
    public uint SocketId { get; set; } = VppConstants.InvalidIndex;
    public string SocketFilename { get; set; } = "";

    public int Size => 1 + 4 + 4 + System.Text.Encoding.UTF8.GetByteCount(SocketFilename);

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeBool(IsAdd);
        buf.EncodeU32(SocketId);
        buf.EncodeString(SocketFilename, 0);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class MemifSocketFilenameAddDelV2Reply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "memif_socket_filename_add_del_v2_reply";
    public string CrcString => "9f29bdb9";
    public VppMessageType MessageType => VppMessageType.Reply;

    public int Response { get; set; }
    public uint SocketId { get; set; }

    public int Size => 4 + 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        SocketId = buf.DecodeU32();
    }
}

public sealed class MemifCreateV2 : IVppCodecMessage
{
    public string MessageName => "memif_create_v2";
    public string CrcString => "8c7de5f7";
    public VppMessageType MessageType => VppMessageType.Request;

    public uint Role { get; set; }
    public uint Mode { get; set; }
    public byte RxQueues { get; set; } = 1;
    public byte TxQueues { get; set; } = 1;
    public uint Id { get; set; }
    public uint SocketId { get; set; }
    public uint RingSize { get; set; } = 512;
    public ushort BufferSize { get; set; } = 2048;
    public bool NoZeroCopy { get; set; }
    public bool UseDma { get; set; }
    public byte[] MacAddress { get; set; } = new byte[6];
    public string Secret { get; set; } = "";

    public int Size => 4 + 4 + 1 + 1 + 4 + 4 + 4 + 2 + 1 + 1 + 6 + 24;

    public void EncodePayload(Span<byte> payload)
    {
        var buf = WireBuffer.Writer(payload);
        buf.EncodeU32(Role);
        buf.EncodeU32(Mode);
        buf.EncodeU8(RxQueues);
        buf.EncodeU8(TxQueues);
        buf.EncodeU32(Id);
        buf.EncodeU32(SocketId);
        buf.EncodeU32(RingSize);
        buf.EncodeU16(BufferSize);
        buf.EncodeBool(NoZeroCopy);
        buf.EncodeBool(UseDma);
        buf.EncodeBytes(MacAddress, 6);
        buf.EncodeString(Secret, 24);
    }

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public sealed class MemifCreateV2Reply : IVppCodecMessage, IHasRetval
{
    public string MessageName => "memif_create_v2_reply";
    public string CrcString => "5383d31f";
    public VppMessageType MessageType => VppMessageType.Reply;

    public int Response { get; set; }
    public uint SwIfIndex { get; set; }

    public int Size => 4 + 4;

    public void EncodePayload(Span<byte> payload) { }

    public void DecodePayload(ReadOnlySpan<byte> payload)
    {
        var buf = WireBuffer.Reader(payload);
        Response = buf.DecodeI32();
        SwIfIndex = buf.DecodeU32();
    }
}

public sealed class MemifDelete : IVppCodecMessage
{
    public string MessageName => "memif_delete";
    public string CrcString => "f9e6675e";
    public VppMessageType MessageType => VppMessageType.Request;

    public uint SwIfIndex { get; set; }

    public int Size => 4;

    public void EncodePayload(Span<byte> payload)
        => WireBuffer.Writer(payload).EncodeU32(SwIfIndex);

    public void DecodePayload(ReadOnlySpan<byte> payload) { }
}

public static class VppMemifRoles
{
    public const uint Master = 0;
    public const uint Slave = 1;
}

public static class VppMemifModes
{
    public const uint Ethernet = 0;
    public const uint Ip = 1;
    public const uint PuntInject = 2;
}
