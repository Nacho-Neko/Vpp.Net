using Vpp.Net.BinApiGen;
using Vpp.Net.BinApiGen.VppApi;

namespace Vpp.Net.Tests;

public sealed class BinApiGenTests
{
    [Fact]
    public void Parses_vpe_api_json_and_generates_show_version()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "vpe.api.json");
        Assert.True(File.Exists(fixture), $"missing fixture: {fixture}");

        var api = VppApiJsonParser.ParseFile(fixture);
        Assert.Contains(api.Messages, m => m.Name == "show_version");
        Assert.Contains(api.Messages, m => m.Name == "show_version_reply");

        var showVersion = api.Messages.Single(m => m.Name == "show_version");
        Assert.Equal("51077d14", showVersion.Crc);
        Assert.Empty(showVersion.Fields);

        var reply = api.Messages.Single(m => m.Name == "show_version_reply");
        Assert.Equal("c919bde1", reply.Crc);
        Assert.Contains(reply.Fields, f => f.Name == "program" && f.Length == 32);

        var code = CSharpBinApiGenerator.GenerateFile(api, "vpe");
        Assert.Contains("class ShowVersion : IVppCodecMessage", code);
        Assert.Contains("class ShowVersionReply : IVppCodecMessage", code);
        Assert.Contains("public string Program { get; set; }", code);
        Assert.Contains("EncodeString(Program, fixedLength: 32)", code);
    }
}
