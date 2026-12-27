using Vpp.Net.Api;
using Vpp.Net.Tests.Api;

namespace Vpp.Net.Tests;

public sealed class WireTests
{
    [Fact]
    public void Values_are_big_endian_and_packed()
    {
        var bytes = new byte[1 + 2 + 4 + 8];
        var writer = new WireWriter(bytes);
        writer.Bool(true);
        writer.U16(0x1234);
        writer.I32(-2);
        writer.U64(0x0102030405060708);
        Assert.Equal([1, 0x12, 0x34, 0xff, 0xff, 0xff, 0xfe, 1, 2, 3, 4, 5, 6, 7, 8], bytes);

        var reader = new WireReader(bytes);
        Assert.Equal((true, (ushort)0x1234, -2, 0x0102030405060708ul), (reader.Bool(), reader.U16(), reader.I32(), reader.U64()));
    }

    [Fact]
    public void Fixed_string_is_padded_with_zeros_even_in_a_dirty_buffer()
    {
        var bytes = Enumerable.Repeat((byte)0xee, 8).ToArray();
        new WireWriter(bytes).String("vpp", 8);
        Assert.Equal("vpp\0\0\0\0\0"u8.ToArray(), bytes);
        Assert.Equal("vpp", new WireReader(bytes).String(8));
        Assert.Throws<ArgumentException>(() => new WireWriter(new byte[8]).String("too long for it", 8));
    }

    [Fact]
    public void Variable_string_carries_its_length()
    {
        var dump = new SwInterfaceDump { NameFilterValid = true, NameFilter = "tap" };
        Assert.Equal([0xff, 0xff, 0xff, 0xff, 1, 0, 0, 0, 3, (byte)'t', (byte)'a', (byte)'p'], Wire.Encode(dump));
    }

    [Fact]
    public void Vector_is_preceded_by_its_count()
    {
        var route = new IpRoute { Prefix = Prefix.Parse("10.0.0.0/8"), Paths = [new FibPath { Weight = 1 }, new FibPath { Weight = 2 }] };
        var bytes = Wire.Encode(route);
        // table_id 4 + stats_index 4 + prefix 18,然后是 u8 n_paths;一条 vl_api_fib_path_t 是 167 字节.
        Assert.Equal(2, bytes[26]);
        Assert.Equal(27 + 2 * 167, bytes.Length);
        Assert.Equal([1, 2], Wire.Decode<IpRoute>(bytes).Paths.Select(p => p.Weight));
    }

    [Fact]
    public void Message_shorter_than_its_definition_is_rejected()
        => Assert.Throws<VppApiException>(() => Wire.Decode<CreateLoopbackReply>([0, 0]));
}
