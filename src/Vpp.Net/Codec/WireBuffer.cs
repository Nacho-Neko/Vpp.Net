using System.Buffers.Binary;
using System.Text;
using Vpp.Net.Api;

namespace Vpp.Net.Codec;

/// <summary>Big-endian wire buffer(移植 GoVPP codec/buffer.go).</summary>
public ref struct WireBuffer
{
    private ReadOnlySpan<byte> _read;
    private Span<byte> _write;
    private int _pos;

    public static WireBuffer Writer(Span<byte> writeBuffer) => new(writeBuffer);

    public static WireBuffer Reader(ReadOnlySpan<byte> readBuffer) => new(readBuffer);

    private WireBuffer(Span<byte> writeBuffer)
    {
        _write = writeBuffer;
        _read = ReadOnlySpan<byte>.Empty;
        _pos = 0;
    }

    private WireBuffer(ReadOnlySpan<byte> readBuffer)
    {
        _read = readBuffer;
        _write = Span<byte>.Empty;
        _pos = 0;
    }

    public int Position => _pos;

    public void EncodeBool(bool value)
    {
        _write[_pos++] = value ? (byte)1 : (byte)0;
    }

    public bool DecodeBool()
    {
        return _read[_pos++] != 0;
    }

    public void EncodeU8(byte value) => _write[_pos++] = value;

    public byte DecodeU8() => _read[_pos++];

    public void EncodeU16(ushort value)
    {
        BinaryPrimitives.WriteUInt16BigEndian(_write[_pos..], value);
        _pos += 2;
    }

    public ushort DecodeU16()
    {
        var v = BinaryPrimitives.ReadUInt16BigEndian(_read[_pos..]);
        _pos += 2;
        return v;
    }

    public void EncodeU32(uint value)
    {
        BinaryPrimitives.WriteUInt32BigEndian(_write[_pos..], value);
        _pos += 4;
    }

    public uint DecodeU32()
    {
        var v = BinaryPrimitives.ReadUInt32BigEndian(_read[_pos..]);
        _pos += 4;
        return v;
    }

    public void EncodeU64(ulong value)
    {
        BinaryPrimitives.WriteUInt64BigEndian(_write[_pos..], value);
        _pos += 8;
    }

    public ulong DecodeU64()
    {
        var v = BinaryPrimitives.ReadUInt64BigEndian(_read[_pos..]);
        _pos += 8;
        return v;
    }

    public void EncodeI32(int value) => EncodeU32((uint)value);

    public int DecodeI32() => (int)DecodeU32();

    public void EncodeI16(short value) => EncodeU16((ushort)value);

    public short DecodeI16() => (short)DecodeU16();

    public void EncodeBytes(ReadOnlySpan<byte> value, int fixedLength)
    {
        if (value.Length > fixedLength)
            throw new ArgumentOutOfRangeException(
                nameof(value), $"value length {value.Length} exceeds fixed field length {fixedLength}");
        value.CopyTo(_write[_pos..]);
        _pos += fixedLength;
    }

    public byte[] DecodeFixedBytes(int length)
    {
        var slice = _read.Slice(_pos, length).ToArray();
        _pos += length;
        return slice;
    }

    /// <summary>VPP vl_api_string: u32 length + bytes(no NUL in length for fixed fields use fixed string).</summary>
    public void EncodeString(string value, int fixedLength)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (fixedLength > 0)
        {
            if (bytes.Length > fixedLength)
                throw new ArgumentOutOfRangeException(nameof(value), $"string longer than {fixedLength}");
            bytes.CopyTo(_write[_pos..]);
            _pos += fixedLength;
            return;
        }

        EncodeU32((uint)bytes.Length);
        bytes.CopyTo(_write[_pos..]);
        _pos += bytes.Length;
    }

    public string DecodeString(int fixedLength)
    {
        if (fixedLength > 0)
        {
            var span = _read.Slice(_pos, fixedLength);
            _pos += fixedLength;
            var nul = span.IndexOf((byte)0);
            if (nul >= 0)
                span = span[..nul];
            return Encoding.UTF8.GetString(span);
        }

        var len = (int)DecodeU32();
        var s = Encoding.UTF8.GetString(_read.Slice(_pos, len));
        _pos += len;
        return s;
    }
}

/// <summary>消息帧编解码(移植 GoVPP codec/codec.go).</summary>
public static class MessageCodec
{
    public const int RequestHeaderSize = 10;
    public const int ReplyHeaderSize = 6;

    public static int GetPayloadOffset(VppMessageType type) => type switch
    {
        VppMessageType.Request => RequestHeaderSize,
        VppMessageType.Reply => ReplyHeaderSize,
        VppMessageType.Event => ReplyHeaderSize,
        _ => 2,
    };

    public static byte[] Encode(IVppCodecMessage message, ushort messageId)
    {
        var offset = GetPayloadOffset(message.MessageType);
        var buffer = new byte[offset + message.Size];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, messageId);
        message.EncodePayload(buffer.AsSpan(offset));
        return buffer;
    }

    public static void Decode(ReadOnlySpan<byte> data, IVppCodecMessage message)
    {
        var offset = GetPayloadOffset(message.MessageType);
        if (data.Length < offset)
            throw new VppApiException($"truncated message for {message.MessageName}");
        message.DecodePayload(data[offset..]);
    }

    public static uint DecodeClientIndex(ReadOnlySpan<byte> data)
        => BinaryPrimitives.ReadUInt32BigEndian(data[2..6]);

    public static uint DecodeRequestContext(ReadOnlySpan<byte> data)
        => BinaryPrimitives.ReadUInt32BigEndian(data[6..10]);

    public static uint DecodeReplyContext(ReadOnlySpan<byte> data)
        => BinaryPrimitives.ReadUInt32BigEndian(data[2..6]);

    public static ushort DecodeMessageId(ReadOnlySpan<byte> data)
        => BinaryPrimitives.ReadUInt16BigEndian(data);

    public static void SetRequestHeader(Span<byte> data, uint clientIndex, uint context)
    {
        BinaryPrimitives.WriteUInt32BigEndian(data[2..6], clientIndex);
        BinaryPrimitives.WriteUInt32BigEndian(data[6..10], context);
    }
}
