using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// 按 VPP 官方的 *.api.json 生成 DTO 骨架:一个消息/类型/枚举一个文件,按所属的 .api 模块分目录,
// 注释里带上 *.api_types.h 里的 C 定义原文.线上编码不在这里出,由 Vpp.Net.Generators 在编译时生成.
// 已经有的文件不覆盖(可能手改过),要重出就加 --force.

if (args.Length < 4)
{
    Console.Error.WriteLine(
        "usage: vpp-binapi-gen <vpp-version> <out-dir> --from <dir> [--from <dir>...] [--force] <message>...\n" +
        "  --from  装着 *.api.json 和 *.api_types.h 的目录,会往下找;装好的 VPP 上是 /usr/share/vpp/api 和 /usr/include");
    return 1;
}

var version = args[0];
var outDir = args[1];
var roots = new List<string>();
var wanted = new List<string>();
var force = false;
for (var i = 2; i < args.Length; i++)
{
    if (args[i] == "--from")
        roots.Add(args[++i]);
    else if (args[i] == "--force")
        force = true;
    else
        wanted.Add(args[i]);
}

var headers = roots
    .SelectMany(root => Directory.EnumerateFiles(root, "*.api_types.h", SearchOption.AllDirectories))
    .ToDictionary(path => Path.GetFileName(path).Replace(".api_types.h", ""), File.ReadAllText);
var modules = roots
    .SelectMany(root => Directory.EnumerateFiles(root, "*.api.json", SearchOption.AllDirectories)
        .Select(path => new Module(
            Path.GetFileName(path).Replace(".api.json", ""),
            Path.GetRelativePath(root, path).Replace('\\', '/').Replace(".json", ""),
            JsonNode.Parse(File.ReadAllText(path))!)))
    .ToDictionary(m => m.Name);

var scaffold = new Scaffold(version, outDir, force, modules, headers);
foreach (var name in wanted)
    scaffold.Message(name);
return 0;

sealed record Module(string Name, string Source, JsonNode Json)
{
    public IEnumerable<string> Imports
        => Json["imports"]!.AsArray().Select(i => Path.GetFileName(i!.GetValue<string>()).Replace(".api", ""));

    public JsonArray? Find(string kind, string name)
        => Json[kind]!.AsArray().Select(n => n!.AsArray()).FirstOrDefault(n => n[0]!.GetValue<string>() == name);
}

sealed class Scaffold(string version, string outDir, bool force, Dictionary<string, Module> modules, Dictionary<string, string> headers)
{
    /// <summary>C# 表达不了的官方类型(别名成字节数组的,联合体),在 Vpp.Net 里是手写的.</summary>
    private static readonly Dictionary<string, string> Handwritten = new()
    {
        ["mac_address"] = "MacAddress",
        ["ip4_address"] = "Ip4Address",
        ["ip6_address"] = "Ip6Address",
        ["address_union"] = "AddressUnion",
    };

    /// <summary>定长的基本类型数组,换成手写的有名字的结构.键是 "类型 字段名[长度]".</summary>
    private static readonly Dictionary<string, string> NamedArrays = new()
    {
        ["u32 mtu[4]"] = "Mtu",
    };

    private static readonly Dictionary<string, (string Cs, int Size)> Base = new()
    {
        ["u8"] = ("byte", 1), ["i8"] = ("sbyte", 1), ["u16"] = ("ushort", 2), ["i16"] = ("short", 2),
        ["u32"] = ("uint", 4), ["i32"] = ("int", 4), ["u64"] = ("ulong", 8), ["i64"] = ("long", 8),
        ["f64"] = ("double", 8), ["bool"] = ("bool", 1),
    };

    private readonly HashSet<string> _done = [];

    public void Message(string name)
    {
        var module = modules.Values.FirstOrDefault(m => m.Find("messages", name) is not null)
                     ?? throw new InvalidOperationException($"没有消息 {name}");
        var service = module.Json["services"]![name];
        var reply = service?["reply"]?.GetValue<string>();
        var stream = service?["stream"]?.GetValue<bool>() ?? false;
        // 回复里除了头只有 retval 的就是 autoreply,不用出 DTO.
        var replyHasBody = reply is not null && module.Find("messages", reply)!.Count > (stream ? 3 : 5);

        var link = !replyHasBody ? "" : $", {(stream ? "Details" : "Reply")} = typeof({Pascal(reply!)})";
        Emit(module, module, name, "messages", link);
        if (replyHasBody)
            Emit(module, module, reply!, "messages", "");
    }

    private void Emit(Module module, Module owner, string name, string kind, string link)
    {
        if (!_done.Add(name))
            return;

        var node = module.Find(kind, name)!;
        var meta = node[^1] as JsonObject;
        var isMessage = kind == "messages";
        var needsConstructor = false;
        var docs = Params(meta?["comment"]?.GetValue<string>(), out var summary);
        var fields = new List<(string Type, string Name, string Text)>();

        var raw = node.Skip(1).Where(n => n is JsonArray).Select(n => n!.AsArray()).ToList();
        if (isMessage)
        {
            // 头:_vl_msg_id,请求还有 client_index,然后 context;回复再跳过 retval.
            var header = raw.TakeWhile(f => f[1]!.GetValue<string>() is "_vl_msg_id" or "client_index" or "context").Count();
            // 个别回复的头里也有 client_index,context 的位置就不一样,连接要知道.
            if ((name.EndsWith("_reply") || name.EndsWith("_details")) && raw.Take(header).Any(f => f[1]!.GetValue<string>() == "client_index"))
                link += ", ClientIndex = true";
            raw = raw.Skip(header).ToList();
            // retval 一般紧跟在 context 后面,由连接读走,DTO 里不列;不在最前面的(如 acl_add_replace_reply)留在原位.
            if (name.EndsWith("_reply"))
            {
                if (raw.Count > 0 && raw[0][1]!.GetValue<string>() == "retval")
                    raw.RemoveAt(0);
                else if (raw.All(f => f[1]!.GetValue<string>() != "retval"))
                    throw new InvalidOperationException($"{name} 里没有 retval");
            }
        }

        foreach (var field in raw)
        {
            var type = field[0]!.GetValue<string>();
            var fieldName = field[1]!.GetValue<string>();
            var length = field.Skip(2).Where(n => n is JsonValue v && v.TryGetValue<int>(out _)).Select(n => (int?)n!.GetValue<int>()).FirstOrDefault();
            var countedBy = field.Skip(2).Where(n => n is JsonValue v && v.TryGetValue<string>(out _)).Select(n => n!.GetValue<string>()).FirstOrDefault();
            var fieldDefault = (field[^1] as JsonObject)?["default"];

            string cs;
            string? attribute = null;
            string? initializer = null;
            if (type == "string")
            {
                cs = "string";
                attribute = length > 0 ? $"[VppFixed({length})]" : null;
                initializer = "\"\"";
            }
            else if (length is null)
            {
                cs = Map(module, type);
                initializer = Default(type, cs, fieldDefault);
            }
            else if (NamedArrays.TryGetValue($"{type} {fieldName}[{length}]", out var named))
            {
                cs = named;
            }
            else if (length > 0)
            {
                cs = $"{Map(module, type)}[]";
                attribute = $"[VppFixed({length})]";
                initializer = "[]";
            }
            else
            {
                // T x[count]:个数字段在 DTO 里不单列;它不紧挨在数组前面时,记下它排在谁的前面.
                var at = fields.FindIndex(f => f.Name == countedBy);
                if (at < 0)
                    throw new InvalidOperationException($"{name}.{fieldName}: 找不到个数字段 {countedBy}");
                var counter = fields[at];
                var before = at == fields.Count - 1 ? "" : $", Before = nameof({Pascal(fields[at + 1].Name)})";
                fields.RemoveAt(at);
                cs = $"{Map(module, type)}[]";
                attribute = $"[VppVector(sizeof({counter.Type}){before})]";
                initializer = "[]";
            }

            needsConstructor |= initializer is not null;
            var property = Pascal(fieldName) == Pascal(name) ? Pascal(fieldName) + "Value" : Pascal(fieldName);
            var text = new StringBuilder();
            if (docs.TryGetValue(fieldName, out var doc))
                text.Append($"    /// <summary>{doc}</summary>\n");
            if (attribute is not null)
                text.Append($"    {attribute}\n");
            text.Append($"    public {cs} {property} {{ get; init; }}{(initializer is null ? "" : $" = {initializer};")}\n");
            fields.Add((cs, fieldName, text.ToString()));
        }

        var body = string.Join("\n", fields.Select(f => f.Text));

        var crc = isMessage ? meta!["crc"]!.GetValue<string>() : null;
        var file = new StringBuilder("namespace Vpp.Net.Api;\n\n");
        if (summary is not null)
            file.Append($"/// <summary>{summary}</summary>\n");
        file.Append(Remarks(owner, name, crc));
        file.Append(isMessage ? $"[VppMessage(\"{name}\", {crc}{link})]\n" : "[VppType]\n");
        file.Append($"public partial record struct {Pascal(name)}{(needsConstructor ? "()" : "")}{(body.Length == 0 ? ";" : "")}\n");
        if (body.Length > 0)
            file.Append("{\n").Append(body).Append("}\n");
        Save(owner, name, file.ToString());
    }

    private void EmitEnum(Module module, Module owner, string name, bool flags)
    {
        if (!_done.Add(name))
            return;

        var node = module.Find(flags ? "enumflags" : "enums", name)!;
        var members = node.Skip(1).Where(n => n is JsonArray).Select(n => (Name: n![0]!.GetValue<string>(), Value: n[1]!.GetValue<long>())).ToList();
        // 成员名去掉大家都有的前缀:IF_STATUS_API_FLAG_ADMIN_UP → AdminUp.
        var tokens = members.Select(m => m.Name.Split('_')).ToList();
        var common = 0;
        while (tokens.Count > 1 && tokens.All(t => common < t.Length - 1 && t[common] == tokens[0][common]))
            common++;

        var text = new StringBuilder("namespace Vpp.Net.Api;\n\n");
        text.Append(Remarks(owner, name, null));
        if (flags)
            text.Append("[Flags]\n");
        text.Append($"public enum {Pascal(name)} : {Base[node[^1]!["enumtype"]!.GetValue<string>()].Cs}\n{{\n");
        foreach (var (member, value) in members)
        {
            var short_ = Pascal(string.Join('_', member.Split('_').Skip(common)));
            text.Append($"    /// <summary>{member}</summary>\n    {(char.IsDigit(short_[0]) ? "_" : "")}{short_} = {value},\n");
        }

        text.Append("}\n");
        Save(owner, name, text.ToString());
    }

    /// <summary>官方类型名 → C# 类型名;用到的类型顺带出文件.</summary>
    private string Map(Module module, string type)
    {
        if (Base.TryGetValue(type, out var known))
            return known.Cs;

        var name = type["vl_api_".Length..^"_t".Length];
        if (Handwritten.TryGetValue(name, out var handwritten))
            return handwritten;

        if (module.Json["aliases"]![name] is { } alias)
        {
            return alias["length"] is null
                ? Map(module, alias["type"]!.GetValue<string>())
                : throw new InvalidOperationException($"别名 {name} 是数组,要先在 Vpp.Net 里手写一个类型再登记到 Handwritten");
        }

        var owner = Owner(module, name);
        if (module.Find("enums", name) is not null)
            EmitEnum(module, owner, name, flags: false);
        else if (module.Find("enumflags", name) is not null)
            EmitEnum(module, owner, name, flags: true);
        else if (module.Find("types", name) is not null)
            Emit(module, owner, name, "types", "");
        else
            throw new InvalidOperationException($"不认识的类型 {type}");
        return Pascal(name);
    }

    /// <summary>每个模块的 JSON 里都带着它 import 进来的类型;往 import 里找,找到最底下定义它的那个.</summary>
    private Module Owner(Module module, string name)
    {
        foreach (var import in module.Imports.Where(modules.ContainsKey).Select(i => modules[i]))
        {
            if (new[] { "types", "enums", "enumflags", "unions" }.Any(kind => import.Find(kind, name) is not null))
                return Owner(import, name);
        }

        return module;
    }

    private static string? Default(string type, string cs, JsonNode? value)
    {
        var text = value?.ToString().ToLowerInvariant();
        return text switch
        {
            null or "0" or "false" => null,
            "true" => "true",
            "4294967295" when cs == "uint" => "uint.MaxValue",
            _ => Base.ContainsKey(type) ? text : $"({cs}){text}",
        };
    }

    private string Remarks(Module owner, string name, string? crc)
    {
        var text = new StringBuilder("/// <remarks>\n");
        text.Append($"/// {owner.Source} (VPP {version}){(crc is null ? "" : $", CRC {crc}")}\n");
        if (headers.TryGetValue(owner.Name, out var header)
            && Regex.Match(header, $@"^typedef (?:(?!^typedef)[\s\S])*?\}} vl_api_{name}_t;", RegexOptions.Multiline) is { Success: true } definition)
        {
            text.Append("/// <code>\n");
            foreach (var line in definition.Value.Split('\n'))
                text.Append($"/// {Escape(line.TrimEnd())}\n");
            text.Append("/// </code>\n");
        }

        return text.Append("/// </remarks>\n").ToString();
    }

    /// <summary>官方注释里的 \brief 和 @param.</summary>
    private static Dictionary<string, string> Params(string? comment, out string? summary)
    {
        var docs = new Dictionary<string, string>();
        summary = null;
        if (comment is null)
            return docs;

        var parts = Regex.Replace(comment.Replace("/**", "").Replace("/*", "").Replace("*/", ""), @"\s+", " ").Split("@param");
        summary = parts[0].Replace("\\brief", "").Trim() is { Length: > 0 } brief ? Escape(brief) : null;
        foreach (var part in parts.Skip(1))
        {
            if (Regex.Match(part.Trim(), @"^(\w+)[\s-]+(\S.*)$") is { Success: true } match && match.Groups[2].Value != "-")
                docs[match.Groups[1].Value] = Escape(match.Groups[2].Value.Trim());
        }

        return docs;
    }

    private void Save(Module owner, string name, string text)
    {
        var path = Path.Combine(outDir, Pascal(owner.Name), $"{Pascal(name)}.cs");
        if (File.Exists(path) && !force)
        {
            Console.WriteLine($"已有,不动  {path}");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        Console.WriteLine($"生成        {path}");
    }

    private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string Pascal(string name)
        => string.Concat(name.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(p => char.ToUpperInvariant(p[0]) + p[1..].ToLowerInvariant()));
}
