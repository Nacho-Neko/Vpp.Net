using System.Text.Json.Nodes;

namespace Vpp.Net.Tests.Api;

/// <summary>Fixtures/vpp-26.06 里的官方 *.api.json(vppapigen 从 stable/2606 的 .api 生成).每个模块的 JSON 都带着它 import 的类型,合在一起查.</summary>
internal sealed class OfficialApi
{
    public static OfficialApi Instance { get; } = new();

    private readonly Dictionary<string, JsonArray> _messages = [];
    private readonly Dictionary<string, JsonArray> _types = [];
    private readonly Dictionary<string, JsonArray> _unions = [];
    private readonly Dictionary<string, string> _enums = [];
    private readonly Dictionary<string, JsonNode> _aliases = [];
    private readonly Dictionary<string, JsonNode> _services = [];

    private static readonly Dictionary<string, int> Base = new()
    {
        ["u8"] = 1, ["i8"] = 1, ["bool"] = 1, ["u16"] = 2, ["i16"] = 2, ["u32"] = 4, ["i32"] = 4, ["u64"] = 8, ["i64"] = 8, ["f64"] = 8,
    };

    private OfficialApi()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "vpp-26.06");
        foreach (var file in Directory.EnumerateFiles(root, "*.api.json", SearchOption.AllDirectories))
        {
            var json = JsonNode.Parse(File.ReadAllText(file))!;
            foreach (var (kind, target) in new[] { ("messages", _messages), ("types", _types), ("unions", _unions) })
            {
                foreach (var node in json[kind]!.AsArray())
                    target[node![0]!.GetValue<string>()] = node.AsArray();
            }

            foreach (var kind in new[] { "enums", "enumflags" })
            {
                foreach (var node in json[kind]!.AsArray())
                    _enums[node![0]!.GetValue<string>()] = node.AsArray()[^1]!["enumtype"]!.GetValue<string>();
            }

            foreach (var (name, alias) in json["aliases"]!.AsObject())
                _aliases[name] = alias!;
            foreach (var (name, service) in json["services"]!.AsObject())
                _services[name] = service!;
        }
    }

    public IEnumerable<string> TypeNames => _types.Keys;

    public string Crc(string message) => _messages[message][^1]!["crc"]!.GetValue<string>();

    public (string Reply, bool Stream) Service(string request)
        => (_services[request]["reply"]!.GetValue<string>(), _services[request]["stream"]?.GetValue<bool>() ?? false);

    public List<OfficialField> Type(string name) => Fields(_types[name]);

    /// <summary>头里有没有 client_index.请求都有;回复一般没有,有的那几条 context 的位置不一样.</summary>
    public bool HasClientIndex(string message)
        => Fields(_messages[message]).TakeWhile(f => f.Name is "_vl_msg_id" or "client_index" or "context").Any(f => f.Name == "client_index");

    /// <summary>
    /// 头之后的字段,和 DTO 的约定一样:回复的 retval 紧跟在 context 后面时不算在内,
    /// 排在别的字段后面时留在原位.
    /// </summary>
    public List<OfficialField> Body(string message)
    {
        var fields = Fields(_messages[message]);
        fields.RemoveRange(0, fields.TakeWhile(f => f.Name is "_vl_msg_id" or "client_index" or "context").Count());
        if (message.EndsWith("_reply", StringComparison.Ordinal))
        {
            Assert.Contains(fields, f => (f.Type, f.Name) == ("i32", "retval"));
            if (fields[0].Name == "retval")
                fields.RemoveAt(0);
        }

        return fields;
    }

    /// <summary>占多少字节;变长数组算 0,变长字符串只算它的 u32 长度.</summary>
    public int SizeOf(OfficialField field) => field switch
    {
        { Type: "string", Length: > 0 } => field.Length.Value,
        { Type: "string" } => 4,
        { Length: null } => SizeOf(field.Type),
        _ => field.Length.Value * SizeOf(field.Type),
    };

    private int SizeOf(string type)
    {
        if (Base.TryGetValue(type, out var size))
            return size;

        var name = type["vl_api_".Length..^"_t".Length];
        if (_enums.TryGetValue(name, out var underlying))
            return Base[underlying];
        if (_aliases.TryGetValue(name, out var alias))
            return SizeOf(alias["type"]!.GetValue<string>()) * (alias["length"]?.GetValue<int>() ?? 1);
        if (_unions.TryGetValue(name, out var union))
            return Fields(union).Max(SizeOf);
        return Type(name).Sum(SizeOf);
    }

    private static List<OfficialField> Fields(JsonArray definition)
        => definition.Skip(1).OfType<JsonArray>().Select(f => new OfficialField(
            f[0]!.GetValue<string>(),
            f[1]!.GetValue<string>(),
            f.Skip(2).OfType<JsonValue>().Where(v => v.TryGetValue<int>(out _)).Select(v => (int?)v.GetValue<int>()).FirstOrDefault(),
            f.Skip(2).OfType<JsonValue>().Where(v => v.TryGetValue<string>(out _)).Select(v => v.GetValue<string>()).FirstOrDefault())).ToList();
}

/// <param name="Length">数组长度;0 是变长.</param>
/// <param name="CountedBy">变长数组的元素个数在哪个字段里.</param>
internal sealed record OfficialField(string Type, string Name, int? Length, string? CountedBy)
{
    public bool IsVariable => Length == 0;

    public string Property => Pascal(Name);

    public static string Pascal(string name)
        => string.Concat(name.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(p => char.ToUpperInvariant(p[0]) + p[1..].ToLowerInvariant()));
}
