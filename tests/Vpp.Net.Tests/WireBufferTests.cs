using Vpp.Net.Codec;

namespace Vpp.Net.Tests;

public sealed class WireBufferTests
{
    [Fact]
    public void Roundtrip_primitives_big_endian()
    {
        var buf = new byte[32];
        var enc = WireBuffer.Writer(buf);
        enc.EncodeU16(0x1234);
        enc.EncodeU32(0xAABBCCDD);
        enc.EncodeString("vpp.net", fixedLength: 8);
        Assert.Equal(14, enc.Position);

        var dec = WireBuffer.Reader(buf.AsSpan(0, enc.Position));
        Assert.Equal(0x1234, dec.DecodeU16());
        Assert.Equal(0xAABBCCDDu, dec.DecodeU32());
        Assert.Equal("vpp.net", dec.DecodeString(fixedLength: 8));
    }

    [Fact]
    public void MessageCodec_sets_request_header()
    {
        Span<byte> frame = stackalloc byte[10];
        frame[0] = 0;
        frame[1] = 15;
        MessageCodec.SetRequestHeader(frame, clientIndex: 42, context: 99);
        Assert.Equal((uint)42, MessageCodec.DecodeClientIndex(frame));
        Assert.Equal((uint)99, MessageCodec.DecodeRequestContext(frame));
    }
}
