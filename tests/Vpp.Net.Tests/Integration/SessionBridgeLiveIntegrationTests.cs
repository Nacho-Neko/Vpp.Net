using System.Diagnostics;
using Vpp.Net.Sdk.Session;

namespace Vpp.Net.Tests.Integration;

public sealed class SessionBridgeLiveIntegrationTests
{
    [Fact]
    public async Task Native_mock_bridge_echoes_session_write()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("VPP_INTEGRATION"), "1", StringComparison.Ordinal))
            return;

        var socketPath = Path.Combine(Path.GetTempPath(), $"zsb-live-{Guid.NewGuid():N}.sock");
        var bridgePath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "native", "vpp-session-bridge", "vpp-session-bridge-mock"));

        if (!File.Exists(bridgePath))
            throw new FileNotFoundException("Build mock bridge: make -C native/vpp-session-bridge mock", bridgePath);

        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName = bridgePath,
            ArgumentList = { "--socket", socketPath },
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("Failed to start session bridge.");

        try
        {
            await Task.Delay(200);
            await using var host = new SessionHost(new SessionHostOptions(socketPath));
            var stage = new Sdk.EchoSessionStage();
            host.AddStage(stage);
            await host.ConnectAsync();

            host.TryWrite(7, "tunnel-payload"u8);
            for (var i = 0; i < 50 && stage.Received.Count == 0; i++)
            {
                host.PumpOnce();
                await Task.Delay(20);
            }

            Assert.Single(stage.Received);
            Assert.Equal(7ul, stage.Received[0].Id);
            Assert.Equal("tunnel-payload"u8.ToArray(), stage.Received[0].Payload);
        }
        finally
        {
            proc.Kill(entireProcessTree: true);
            try { proc.WaitForExit(2000); } catch { /* best effort */ }
            try { File.Delete(socketPath); } catch { /* best effort */ }
        }
    }
}
