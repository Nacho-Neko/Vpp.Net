using Vpp.Net.BinApiGen;
using Vpp.Net.BinApiGen.VppApi;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: vpp-binapi-gen <input-dir|file.api.json> <output-dir>");
    return 1;
}

var input = args[0];
var outputDir = args[1];
Directory.CreateDirectory(outputDir);

var files = File.Exists(input)
    ? [input]
    : Directory.EnumerateFiles(input, "*.api.json", SearchOption.AllDirectories).ToArray();

foreach (var file in files)
{
    var api = VppApiJsonParser.ParseFile(file);
    var package = Path.GetFileName(file).Replace(".api.json", "", StringComparison.Ordinal);
    var code = CSharpBinApiGenerator.GenerateFile(api, package);
    var outPath = Path.Combine(outputDir, package, $"{ToPascalCase(package)}Messages.g.cs");
    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    await File.WriteAllTextAsync(outPath, code);
    Console.WriteLine($"generated {outPath} ({api.Messages.Count} messages)");
}

return 0;

static string ToPascalCase(string name)
{
    var parts = name.Split('_', StringSplitOptions.RemoveEmptyEntries);
    return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
}
