using System.Text.Json;

namespace Vpp.Net.BinApiGen.VppApi;

/// <summary>VPP API JSON 模型(对齐 GoVPP binapigen/vppapi).</summary>
public sealed class VppApiFile
{
    public string Version { get; set; } = "";
    public List<VppApiStruct> StructTypes { get; set; } = [];
    public List<VppApiEnum> Enums { get; set; } = [];
    public List<VppApiMessage> Messages { get; set; } = [];
    public List<string> Imports { get; set; } = [];
}

public sealed class VppApiStruct
{
    public string Name { get; set; } = "";
    public List<VppApiField> Fields { get; set; } = [];
}

public sealed class VppApiEnum
{
    public string Name { get; set; } = "";
    public string BaseType { get; set; } = "u32";
    public List<VppApiEnumEntry> Entries { get; set; } = [];
}

public sealed class VppApiEnumEntry
{
    public string Name { get; set; } = "";
    public uint Value { get; set; }
}

public sealed class VppApiMessage
{
    public string Name { get; set; } = "";
    public string Crc { get; set; } = "";
    public List<VppApiField> Fields { get; set; } = [];
}

public sealed class VppApiField
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public int Length { get; set; }
    public bool IsArray { get; set; }
    public string? SizeFrom { get; set; }
}

public static class VppApiJsonParser
{
    private static readonly HashSet<string> SkippedFields = new(StringComparer.Ordinal)
    {
        "_vl_msg_id", "client_index", "context",
    };

    public static VppApiFile ParseFile(string path)
    {
        using var stream = File.OpenRead(path);
        using var doc = JsonDocument.Parse(stream);
        return ParseRoot(doc.RootElement);
    }

    public static IReadOnlyList<VppApiFile> ParseDirectory(string directory)
        => Directory.EnumerateFiles(directory, "*.api.json", SearchOption.AllDirectories)
            .Select(ParseFile)
            .ToList();

    internal static bool ShouldSkipField(string name) => SkippedFields.Contains(name);

    private static VppApiFile ParseRoot(JsonElement root)
    {
        var file = new VppApiFile();
        if (root.TryGetProperty("vl_api_version", out var version))
            file.Version = version.GetString() ?? "";

        if (root.TryGetProperty("imports", out var imports) && imports.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in imports.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                    file.Imports.Add(item.GetString() ?? "");
            }
        }

        if (root.TryGetProperty("enums", out var enums) && enums.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in enums.EnumerateArray())
            {
                var parsed = ParseEnum(item);
                if (parsed is not null)
                    file.Enums.Add(parsed);
            }
        }

        if (root.TryGetProperty("types", out var types) && types.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in types.EnumerateArray())
            {
                var parsed = ParseStruct(item);
                if (parsed is not null)
                    file.StructTypes.Add(parsed);
            }
        }

        if (root.TryGetProperty("messages", out var messages) && messages.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in messages.EnumerateArray())
            {
                var parsed = ParseMessage(item);
                if (parsed is not null)
                    file.Messages.Add(parsed);
            }
        }

        return file;
    }

    private static VppApiEnum? ParseEnum(JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Array || node.GetArrayLength() < 2)
            return null;

        var lastIndex = node.GetArrayLength() - 1;
        var enumType = new VppApiEnum
        {
            Name = node[0].GetString() ?? "",
            BaseType = node[lastIndex].TryGetProperty("enumtype", out var et)
                ? et.GetString() ?? "u32"
                : "u32",
        };

        for (var i = 1; i < lastIndex; i++)
        {
            var entry = node[i];
            if (entry.ValueKind != JsonValueKind.Array || entry.GetArrayLength() < 2)
                continue;
            enumType.Entries.Add(new VppApiEnumEntry
            {
                Name = entry[0].GetString() ?? "",
                Value = (uint)entry[1].GetInt64(),
            });
        }

        return enumType;
    }

    private static VppApiStruct? ParseStruct(JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Array || node.GetArrayLength() < 1)
            return null;

        var typ = new VppApiStruct { Name = node[0].GetString() ?? "" };
        for (var i = 1; i < node.GetArrayLength(); i++)
        {
            var field = ParseField(node[i]);
            if (field is not null)
                typ.Fields.Add(field);
        }

        return typ;
    }

    private static VppApiMessage? ParseMessage(JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Array || node.GetArrayLength() < 2)
            return null;

        var lastIndex = node.GetArrayLength() - 1;
        var meta = node[lastIndex];
        if (meta.ValueKind != JsonValueKind.Object || !meta.TryGetProperty("crc", out var crcNode))
            return null;

        var msg = new VppApiMessage
        {
            Name = node[0].GetString() ?? "",
            Crc = NormalizeCrc(crcNode.GetString() ?? ""),
        };

        for (var i = 1; i < node.GetArrayLength() - 1; i++)
        {
            var field = ParseField(node[i]);
            if (field is not null && !ShouldSkipField(field.Name))
                msg.Fields.Add(field);
        }

        return msg;
    }

    private static VppApiField? ParseField(JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Array || node.GetArrayLength() < 2)
            return null;

        var field = new VppApiField
        {
            Type = node[0].GetString() ?? "",
            Name = node[1].GetString() ?? "",
        };

        if (node.GetArrayLength() >= 3)
        {
            var third = node[2];
            if (third.ValueKind == JsonValueKind.Number)
            {
                field.Length = third.GetInt32();
                field.IsArray = true;
            }
        }

        if (node.GetArrayLength() >= 4 && node[3].ValueKind == JsonValueKind.String)
            field.SizeFrom = node[3].GetString();

        return field;
    }

    private static string NormalizeCrc(string crc)
    {
        crc = crc.Trim();
        if (crc.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            crc = crc[2..];
        return crc.ToLowerInvariant();
    }
}
