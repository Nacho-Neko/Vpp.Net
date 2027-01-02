using System.Reflection;
using Vpp.Net.Api;

namespace Vpp.Net.Tests.Api;

/// <summary>每个 DTO 和 VPP 26.06 的官方定义逐条对:名字,CRC,字段的顺序,每个字段落在哪几个字节上,请求配的是哪个回复.</summary>
public sealed class ConformanceTests
{
    private static readonly OfficialApi Official = OfficialApi.Instance;

    private static IEnumerable<Type> Dtos<TAttribute>()
        where TAttribute : Attribute
        => typeof(VppConnection).Assembly.GetTypes().Where(t => t.GetCustomAttribute<TAttribute>() is not null);

    public static TheoryData<Type> Messages => [.. Dtos<VppMessageAttribute>()];

    /// <summary>Mtu 和 PipeEnds 是给定长数组的下标起的名字,官方没有这两个 typedef.</summary>
    public static TheoryData<Type> Types => [.. Dtos<VppTypeAttribute>().Where(t => t != typeof(Mtu) && t != typeof(PipeEnds))];

    [Theory]
    [MemberData(nameof(Messages))]
    public void Message_matches_the_official_definition(Type dto)
    {
        var message = dto.GetCustomAttribute<VppMessageAttribute>()!;
        Assert.Equal(Official.Crc(message.Name), $"0x{message.Crc:x8}");
        Assert.Equal(OfficialField.Pascal(message.Name), dto.Name);
        AssertLayout(dto, Official.Body(message.Name));
    }

    /// <summary>回复的 context 在哪取决于头里有没有 client_index;标错了回复就对不上请求.</summary>
    [Theory]
    [MemberData(nameof(Messages))]
    public void Reply_header_matches_the_official_definition(Type dto)
    {
        var message = dto.GetCustomAttribute<VppMessageAttribute>()!;
        var isReply = message.Name.EndsWith("_reply", StringComparison.Ordinal) || message.Name.EndsWith("_details", StringComparison.Ordinal);
        Assert.True(isReply || Official.HasClientIndex(message.Name), $"请求 {message.Name} 的头里应该有 client_index");
        Assert.Equal(isReply && Official.HasClientIndex(message.Name), message.ClientIndex);
    }

    [Theory]
    [MemberData(nameof(Messages))]
    public void Request_is_paired_with_the_official_reply(Type dto)
    {
        var message = dto.GetCustomAttribute<VppMessageAttribute>()!;
        if (message.Name.EndsWith("_reply", StringComparison.Ordinal) || message.Name.EndsWith("_details", StringComparison.Ordinal) || dto == typeof(SockclntDelete))
            return;

        var (reply, stream) = Official.Service(message.Name);
        var replyHasBody = stream || Official.Body(reply).Count > 0;
        Assert.Equal(replyHasBody && !stream ? reply : null, message.Reply?.GetCustomAttribute<VppMessageAttribute>()!.Name);
        Assert.Equal(stream ? reply : null, message.Details?.GetCustomAttribute<VppMessageAttribute>()!.Name);
        if (!replyHasBody)
            Assert.Equal("0xe8d4e804", Official.Crc(reply));
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void Type_matches_the_official_definition(Type dto)
        => AssertLayout(dto, Official.Type(Official.TypeNames.Single(n => OfficialField.Pascal(n) == dto.Name)));

    [Fact]
    public void Handwritten_types_have_the_official_layout()
    {
        Assert.Equal([1, 2, 3, 4, 5, 6], Wire.Encode(MacAddress.Parse("01:02:03:04:05:06")));
        Assert.Equal([10, 1, 2, 3], Wire.Encode((Ip4Address)System.Net.IPAddress.Parse("10.1.2.3")));
        Assert.Equal([0x20, 0x01, 0x0d, 0xb8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1], Wire.Encode((Ip6Address)System.Net.IPAddress.Parse("2001:db8::1")));
        // vl_api_address_t:一字节地址族,然后是联合体;ip4 占联合体的前 4 字节.
        Assert.Equal([0, 10, 1, 2, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], Wire.Encode(Address.Parse("10.1.2.3")));
        Assert.Equal([1, 0x20, 0x01, 0x0d, 0xb8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1], Wire.Encode(Address.Parse("2001:db8::1")));
        Assert.Equal([0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0, 3, 0, 0, 0, 4], Wire.Encode(new Mtu { L3 = 1, Ip4 = 2, Ip6 = 3, Mpls = 4 }));

        Assert.Equal("01:02:03:04:05:06", Wire.Decode<MacAddress>([1, 2, 3, 4, 5, 6]).ToString());
        Assert.Equal("10.1.2.3/24", Wire.Decode<Prefix>([0, 10, 1, 2, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 24]).ToString());
        Assert.Equal("2001:db8::1", Wire.Decode<Address>(Wire.Encode(Address.Parse("2001:db8::1"))).ToString());
    }

    private static void AssertLayout(Type dto, List<OfficialField> fields)
    {
        // 变长数组的元素个数字段在 DTO 里不单列.
        var counters = fields.Where(f => f.CountedBy is not null).Select(f => f.CountedBy!).ToHashSet();
        var properties = dto.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(p => p.SetMethod is not null).OrderBy(p => p.MetadataToken).ToList();
        Assert.Equal(fields.Where(f => !counters.Contains(f.Name)).Select(f => f.Property), properties.Select(p => p.Name));

        var blank = Activator.CreateInstance(dto)!;
        var baseline = Wire.Encode((IVppWire)blank);
        Assert.Equal(fields.Sum(Official.SizeOf), baseline.Length);

        var probed = Activator.CreateInstance(dto)!;
        var offset = 0;
        foreach (var field in fields.TakeWhile(f => !f.IsVariable))
        {
            var size = Official.SizeOf(field);
            var property = properties.FirstOrDefault(p => p.Name == field.Property);
            if (property is not null && Probe(property.PropertyType, property.GetValue(blank)) is { } probe)
            {
                var changed = Activator.CreateInstance(dto)!;
                property.SetValue(changed, probe);
                property.SetValue(probed, probe);
                var differing = Wire.Encode((IVppWire)changed).Select((b, i) => (b, i)).Where(x => x.b != baseline[x.i]).Select(x => x.i).ToList();
                Assert.True(
                    differing.Count > 0 && differing[0] >= offset && differing[^1] < offset + size,
                    $"{dto.Name}.{property.Name} 应该落在 [{offset}, {offset + size}),实际改动的字节: {string.Join(',', differing)}");
            }

            offset += size;
        }

        var bytes = Wire.Encode((IVppWire)probed);
        Assert.Equal(bytes, Wire.Encode(Wire.Decode(dto, bytes)));
    }

    /// <summary>一个和原值不一样的值;不知道怎么造的类型返回 null,那个字段只靠顺序和总长度把关.</summary>
    private static object? Probe(Type type, object? current) => current switch
    {
        bool value => !value,
        string => "x",
        Enum => Enum.ToObject(type, Convert.ToInt64(current) == 1 ? 2 : 1),
        byte or sbyte or ushort or short or uint or int or ulong or long => Convert.ChangeType(Convert.ToInt64(current) == 1 ? 2 : 1, type),
        MacAddress => MacAddress.Parse("02:00:00:00:00:01"),
        Ip4Address => new Ip4Address(1),
        Ip6Address => new Ip6Address(1),
        Address => Address.Parse("10.0.0.1"),
        Prefix => Prefix.Parse("10.0.0.1/24"),
        Mtu => new Mtu { L3 = 1, Ip4 = 2, Ip6 = 3, Mpls = 4 },
        PipeEnds => new PipeEnds { End0 = 1, End1 = 2 },
        _ => null,
    };
}
