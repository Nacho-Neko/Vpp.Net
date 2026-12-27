using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Net;
using Vpp.Net.Api;
using Vpp.Net.Stats;

namespace Vpp.Net.Tests.Integration;

internal sealed class VppLiveSession : IAsyncDisposable
{
    private readonly List<uint> _loopbacks = [];
    private readonly List<(string TapName, string HostIfName)> _taps = [];
    private readonly List<uint> _classifyAttachments = [];
    private readonly List<uint> _classifyTables = [];
    private readonly List<VxlanAddDelTunnelV3> _vxlanTunnels = [];
    private readonly List<IpRoute> _routes = [];
    private readonly List<uint> _vhostInterfaces = [];
    private uint? _bridgeDomainId;

    public VppConnection Connection { get; }

    private VppLiveSession(VppConnection connection) => Connection = connection;

    public static async Task<VppLiveSession> ConnectAsync()
    {
        var conn = await VppConnection.ConnectAsync(
            VppIntegrationEnvironment.ApiSocketPath,
            clientName: "vpp.net.tests");
        return new VppLiveSession(conn);
    }

    /// <summary>创建 tap 与 host 侧 veth，返回 VPP sw_if_index 与 ping 目标地址。</summary>
    public (uint SwIfIndex, string DestIp) CreateTapPair(int tapId, byte subnetOctet)
    {
        var tapName = $"tap{tapId}";
        var hostIfName = $"vpp-{tapName}";
        var hostIp = $"192.168.{subnetOctet}.1/24";
        var destIp = $"192.168.{subnetOctet}.2";

        RunVppCtl($"create tap id {tapId} host-if-name {hostIfName} host-ip4-addr {hostIp}");
        RunVppCtl($"set int state {tapName} up");
        RunVppCtl($"set int ip address {tapName} {destIp}/24");
        Thread.Sleep(100);

        _taps.Add((tapName, hostIfName));
        return (ParseSwIfIndex(tapName), destIp);
    }

    public static void HostPing(string destIp, int count = 5)
    {
        RunProcess("ping", $"-c {count} -W 1 {destIp}", allowFailure: true);
    }

    public static void RunProcess(string fileName, string arguments, bool allowFailure = false)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        _ = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(10_000);
        if (proc.ExitCode != 0 && !allowFailure)
            throw new InvalidOperationException($"`{fileName} {arguments}` failed: {stderr}");
    }

    public static uint ParseSwIfIndex(string ifName)
    {
        var psi = new ProcessStartInfo("vppctl", $"show int {ifName}")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        var match = Regex.Match(output, @"^\s*\S+\s+(\d+)\s+", RegexOptions.Multiline);
        Assert.True(match.Success, $"could not parse sw_if_index for {ifName}: {output}");
        return uint.Parse(match.Groups[1].Value);
    }

    public async Task<uint> CreateLoopbackAsync()
    {
        var reply = await Connection.InvokeAsync(new CreateLoopback());
        _loopbacks.Add(reply.SwIfIndex);
        return reply.SwIfIndex;
    }

    public Task AdminUpAsync(uint swIfIndex)
        => Connection.InvokeAsync(new SwInterfaceSetFlags { SwIfIndex = swIfIndex, Flags = IfStatusFlags.AdminUp });

    public Task AddIp4Async(uint swIfIndex, byte a, byte b, byte c, byte d, byte prefixLen = 32)
        => Connection.InvokeAsync(new SwInterfaceAddDelAddress
        {
            SwIfIndex = swIfIndex,
            IsAdd = true,
            Prefix = Prefix.Parse($"{a}.{b}.{c}.{d}/{prefixLen}"),
        });

    public async Task CreateBridgeDomainAsync(uint bdId)
    {
        await Connection.InvokeAsync(new BridgeDomainAddDelV2 { BdId = bdId, Flood = true, UuFlood = true, Forward = true, Learn = true });
        _bridgeDomainId = bdId;
    }

    public Task AttachToBridgeAsync(uint swIfIndex, uint bdId)
        => Connection.InvokeAsync(new SwInterfaceSetL2Bridge { RxSwIfIndex = swIfIndex, BdId = bdId, PortType = L2PortType.Normal });

    public async Task<uint> CreateClassifyTableAsync(byte[] mask)
    {
        // miss_next_index 0 = 没匹配上的丢掉.
        var reply = await Connection.InvokeAsync(
            new ClassifyAddDelTable { IsAdd = true, SkipNVectors = 1, MatchNVectors = 1, MissNextIndex = 0, Mask = mask });
        _classifyTables.Add(reply.NewTableIndex);
        return reply.NewTableIndex;
    }

    /// <summary>match 要把表跳过的向量也占上位,每个 16 字节.</summary>
    public Task AddClassifySessionAsync(uint tableIndex, byte[] matchVector, uint skipNVectors = 1)
        => Connection.InvokeAsync(
            new ClassifyAddDelSession { IsAdd = true, TableIndex = tableIndex, Match = [.. new byte[skipNVectors * 16], .. matchVector] });

    /// <summary>跳过第一个向量后,IPv4 源地址在下一个向量的第 10-13 字节.</summary>
    public static byte[] Ip4SourceMatch(byte a, byte b, byte c, byte d) => [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, a, b, c, d, 0, 0];

    public async Task AttachClassifyIp4TableAsync(uint swIfIndex, uint tableIndex)
    {
        await Connection.InvokeAsync(new ClassifySetInterfaceIpTable { SwIfIndex = swIfIndex, TableIndex = tableIndex });
        _classifyAttachments.Add(swIfIndex);
    }

    public async Task<uint> CreateVxlanTunnelAsync(
        byte localA,
        byte localB,
        byte localC,
        byte localD,
        byte remoteA,
        byte remoteB,
        byte remoteC,
        byte remoteD,
        uint vni,
        bool isL3 = false)
    {
        var tunnel = new VxlanAddDelTunnelV3
        {
            SrcAddress = Address.Parse($"{localA}.{localB}.{localC}.{localD}"),
            DstAddress = Address.Parse($"{remoteA}.{remoteB}.{remoteC}.{remoteD}"),
            DstPort = 4789,
            McastSwIfIndex = uint.MaxValue,
            DecapNextIndex = uint.MaxValue,
            Vni = vni,
            IsL3 = isL3,
        };
        var reply = await Connection.InvokeAsync(tunnel);
        _vxlanTunnels.Add(tunnel);
        return reply.SwIfIndex;
    }

    public async Task AddIp4RouteAsync(
        byte dstA,
        byte dstB,
        byte dstC,
        byte dstD,
        byte prefixLen,
        uint viaSwIfIndex,
        byte nhA,
        byte nhB,
        byte nhC,
        byte nhD)
    {
        var route = new IpRoute
        {
            StatsIndex = uint.MaxValue,
            Prefix = Prefix.Parse($"{dstA}.{dstB}.{dstC}.{dstD}/{prefixLen}"),
            Paths =
            [
                new FibPath
                {
                    SwIfIndex = viaSwIfIndex,
                    Weight = 1,
                    Type = FibPathType.Normal,
                    Proto = FibPathNhProto.Ip4,
                    Nh = new FibPathNh
                    {
                        Address = (Ip4Address)IPAddress.Parse($"{nhA}.{nhB}.{nhC}.{nhD}"),
                        ClassifyTableIndex = uint.MaxValue,
                    },
                },
            ],
        };
        await Connection.InvokeAsync(new IpRouteAddDel { Route = route });
        _routes.Add(route);
    }

    public async Task<uint> CreateVhostUserIfAsync(string name)
    {
        Directory.CreateDirectory("/run/vpp/sockets");
        var sockPath = $"/run/vpp/sockets/{name}.sock";
        if (File.Exists(sockPath))
            File.Delete(sockPath);

        var reply = await Connection.InvokeAsync(
            new CreateVhostUserIfV2 { IsServer = true, SockFilename = sockPath, DisableMrgRxbuf = true, Tag = name });
        _vhostInterfaces.Add(reply.SwIfIndex);
        return reply.SwIfIndex;
    }

    public async Task<List<IpRoute>> DumpIp4RoutesAsync(uint tableId = 0)
        => await Connection.DumpAsync(new IpRouteDump { Table = new IpTable { TableId = tableId } }).Select(d => d.Route).ToListAsync();

    public static string ReadInAclViaCli()
    {
        var psi = new ProcessStartInfo("vppctl", "show inacl type l2")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        return output;
    }

    public static string ReadClassifyTablesViaCli()
    {
        var psi = new ProcessStartInfo("vppctl", "show classify tables verbose")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        return output;
    }

    public static string ReadVxlanTunnelViaCli()
    {
        var psi = new ProcessStartInfo("vppctl", "show vxlan tunnel")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        return output;
    }

    public static string ReadIpFibViaCli(string prefix)
    {
        var psi = new ProcessStartInfo("vppctl", $"show ip fib {prefix}")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        return output;
    }

    public static (ulong Packets, ulong Bytes) ReadCombinedForSwIfIndex(uint swIfIndex, string counterPath)
    {
        using var seg = VppStatSegment.Attach(VppIntegrationEnvironment.StatsSocketPath);
        var dir = StatSegmentDirectory.BuildIndex(seg);
        if (!dir.TryGetValue(counterPath, out var item))
            return (0, 0);
        return StatSegmentReaders.ReadCombinedCounterSum(seg, item.Index, swIfIndex);
    }

    public static (ulong Before, ulong After) ObserveCombinedCounterDelta(
        uint swIfIndex,
        string counterPath,
        Action traffic,
        int settleMs = 300)
    {
        using var seg = VppStatSegment.Attach(VppIntegrationEnvironment.StatsSocketPath);
        var dir = StatSegmentDirectory.BuildIndex(seg);
        if (!dir.TryGetValue(counterPath, out var item))
            return (0, 0);

        var before = StatSegmentReaders.ReadCombinedCounterSum(seg, item.Index, swIfIndex);
        traffic();
        Thread.Sleep(settleMs);
        var after = StatSegmentReaders.ReadCombinedCounterSum(seg, item.Index, swIfIndex);
        return (before.Packets, after.Packets);
    }

    public static IReadOnlyList<string> ListClassifyStatNames()
    {
        using var seg = VppStatSegment.Attach(VppIntegrationEnvironment.StatsSocketPath);
        var dir = StatSegmentDirectory.BuildIndex(seg);
        return dir.Keys
            .Where(k => k.Contains("classify", StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();
    }

    public static string ReadClassifyTableVerboseViaCli(uint tableIndex)
    {
        var psi = new ProcessStartInfo("vppctl", $"show classify tables index {tableIndex} verbose")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        return output;
    }

    public static int ReadClassifyHitsViaCli(uint tableIndex)
    {
        var psi = new ProcessStartInfo("vppctl", $"show classify tables index {tableIndex} verbose")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit(5000);
        foreach (var line in output.Split('\n'))
        {
            if (!line.Contains("hits", StringComparison.Ordinal))
                continue;
            var idx = line.IndexOf("hits", StringComparison.Ordinal);
            var part = line[(idx + 5)..].Split(',', ' ')[0];
            if (int.TryParse(part, out var hits))
                return hits;
        }
        return 0;
    }

    public static void RunVppCtl(string args)
    {
        var (stdout, stderr) = RunVppCtlCaptureBoth(args);
        if (!string.IsNullOrWhiteSpace(stderr))
            throw new InvalidOperationException($"vppctl {args} failed: {stderr}");
        if (stdout.Contains("unknown input", StringComparison.OrdinalIgnoreCase)
            || stdout.Contains("error", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"vppctl {args} failed: {stdout.Trim()}");
    }

    public static string RunVppCtlCapture(string args) => RunVppCtlCaptureBoth(args).Stdout;

    private static (string Stdout, string Stderr) RunVppCtlCaptureBoth(string args)
    {
        var psi = new ProcessStartInfo("vppctl", args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using var proc = Process.Start(psi)!;
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(10_000);
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"vppctl {args} failed: {stderr}");
        return (stdout, stderr);
    }

    private static void DeleteHostTapIfPresent(string hostIfName)
    {
        try
        {
            RunProcess("ip", $"link delete {hostIfName}", allowFailure: true);
        }
        catch
        {
            /* best effort */
        }
    }

    /// <summary>尽力把建过的东西都拆掉,拆不掉的不管:一个没拆掉不该挡住后面的.</summary>
    private async Task UndoAsync(Func<Task> undo)
    {
        try { await undo(); }
        catch { /* best effort */ }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var swIfIndex in _classifyAttachments)
            await UndoAsync(() => Connection.InvokeAsync(new ClassifySetInterfaceIpTable { SwIfIndex = swIfIndex, TableIndex = uint.MaxValue }));
        foreach (var tableIndex in _classifyTables)
            await UndoAsync(() => Connection.InvokeAsync(new ClassifyAddDelTable { IsAdd = false, DelChain = true, TableIndex = tableIndex }));
        foreach (var tunnel in _vxlanTunnels)
            await UndoAsync(() => Connection.InvokeAsync(tunnel with { IsAdd = false }));
        foreach (var route in _routes)
            await UndoAsync(() => Connection.InvokeAsync(new IpRouteAddDel { IsAdd = false, Route = route }));

        if (_bridgeDomainId is { } bdId)
        {
            foreach (var swIfIndex in _loopbacks)
                await UndoAsync(() => Connection.InvokeAsync(new SwInterfaceSetL2Bridge { RxSwIfIndex = swIfIndex, BdId = bdId, Enable = false }));
            await UndoAsync(() => Connection.InvokeAsync(new BridgeDomainAddDelV2 { BdId = bdId, IsAdd = false }));
        }

        foreach (var swIfIndex in _loopbacks)
            await UndoAsync(() => Connection.InvokeAsync(new DeleteLoopback { SwIfIndex = swIfIndex }));
        foreach (var swIfIndex in _vhostInterfaces)
            await UndoAsync(() => Connection.InvokeAsync(new DeleteVhostUserIf { SwIfIndex = swIfIndex }));

        foreach (var (tapName, hostIfName) in _taps)
        {
            try { RunVppCtl($"delete tap {tapName}"); }
            catch { /* best effort */ }
            DeleteHostTapIfPresent(hostIfName);
        }

        await Connection.DisposeAsync();
    }
}
