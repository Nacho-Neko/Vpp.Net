using System.Diagnostics;
using System.Text.RegularExpressions;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Core;
using Vpp.Net.Stats;

namespace Vpp.Net.Tests.Integration;

internal sealed class VppLiveSession : IAsyncDisposable
{
    private readonly List<uint> _loopbacks = [];
    private readonly List<(string TapName, string HostIfName)> _taps = [];
    private readonly List<(uint SwIfIndex, uint TableIndex)> _classifyAttachments = [];
    private readonly List<uint> _classifyTableIndices = [];
    private readonly List<VxlanAddDelTunnelV3> _vxlanTunnels = [];
    private readonly List<byte[]> _routes = [];
    private readonly List<uint> _vhostInterfaces = [];
    private uint? _overlayTableIndex;
    private (uint SwIfIndex, uint TableIndex)? _overlayUnderlayAttach;
    private uint? _bridgeDomainId;
    private uint? _classifyTableIndex;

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
        var reply = await Connection.InvokeAsync<CreateLoopback, CreateLoopbackReply>(
            new CreateLoopback());
        Assert.Equal(0, reply.Response);
        _loopbacks.Add(reply.SwIfIndex);
        return reply.SwIfIndex;
    }

    public async Task AdminUpAsync(uint swIfIndex)
    {
        var reply = await Connection.InvokeAsync<SwInterfaceSetFlags, SwInterfaceSetFlagsReply>(
            new SwInterfaceSetFlags
            {
                SwIfIndex = swIfIndex,
                Flags = VppConstants.IfStatusAdminUp,
            });
        Assert.Equal(0, reply.Response);
    }

    public async Task AddIp4Async(uint swIfIndex, byte a, byte b, byte c, byte d, byte prefixLen = 32)
    {
        var reply = await Connection.InvokeAsync<SwInterfaceAddDelAddress, SwInterfaceAddDelAddressReply>(
            new SwInterfaceAddDelAddress
            {
                SwIfIndex = swIfIndex,
                Prefix = VppApiHelper.BuildIp4Prefix(a, b, c, d, prefixLen),
            });
        Assert.Equal(0, reply.Response);
    }

    public async Task CreateBridgeDomainAsync(uint bdId)
    {
        var reply = await Connection.InvokeAsync<BridgeDomainAddDel, BridgeDomainAddDelReply>(
            new BridgeDomainAddDel { BdId = bdId, IsAdd = true });
        Assert.Equal(0, reply.Response);
        _bridgeDomainId = bdId;
    }

    public async Task AttachToBridgeAsync(uint swIfIndex, uint bdId)
    {
        var reply = await Connection.InvokeAsync<SwInterfaceSetL2Bridge, SwInterfaceSetL2BridgeReply>(
            new SwInterfaceSetL2Bridge
            {
                RxSwIfIndex = swIfIndex,
                BdId = bdId,
                PortType = VppConstants.L2PortTypeNormal,
                Enable = true,
            });
        Assert.Equal(0, reply.Response);
    }

    public async Task<uint> CreateClassifyTableAsync(byte[] mask)
    {
        var reply = await Connection.InvokeAsync<ClassifyAddDelTable, ClassifyAddDelTableReply>(
            new ClassifyAddDelTable
            {
                IsAdd = true,
                SkipNVectors = 1,
                MatchNVectors = 1,
                MissNextIndex = 0,
                Mask = mask,
            });
        Assert.Equal(0, reply.Response);
        _classifyTableIndices.Add(reply.NewTableIndex);
        _classifyTableIndex = reply.NewTableIndex;
        return reply.NewTableIndex;
    }

    public async Task AddClassifySessionAsync(uint tableIndex, byte[] matchVector, uint skipNVectors = 1)
    {
        var reply = await Connection.InvokeAsync<ClassifyAddDelSession, ClassifyAddDelSessionReply>(
            new ClassifyAddDelSession
            {
                IsAdd = true,
                TableIndex = tableIndex,
                HitNextIndex = VppConstants.InvalidIndex,
                Match = VppApiHelper.BuildClassifySessionMatch(matchVector, skipNVectors),
            });
        Assert.Equal(0, reply.Response);
    }

    public async Task AttachClassifyIp4TableAsync(uint swIfIndex, uint tableIndex)
    {
        var reply = await Connection.InvokeAsync<ClassifySetInterfaceIpTable, ClassifySetInterfaceIpTableReply>(
            new ClassifySetInterfaceIpTable
            {
                IsIpv6 = false,
                SwIfIndex = swIfIndex,
                TableIndex = tableIndex,
            });
        Assert.Equal(0, reply.Response);
        _classifyAttachments.Add((swIfIndex, tableIndex));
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
        var request = new VxlanAddDelTunnelV3
        {
            IsAdd = true,
            SrcAddress = VppWireTypes.EncodeIp4Address(localA, localB, localC, localD),
            DstAddress = VppWireTypes.EncodeIp4Address(remoteA, remoteB, remoteC, remoteD),
            Vni = vni,
            IsL3 = isL3,
        };
        var reply = await Connection.InvokeAsync<VxlanAddDelTunnelV3, VxlanAddDelTunnelV3Reply>(request);
        Assert.Equal(0, reply.Response);
        _vxlanTunnels.Add(new VxlanAddDelTunnelV3
        {
            IsAdd = false,
            SrcAddress = request.SrcAddress,
            DstAddress = request.DstAddress,
            Vni = vni,
            IsL3 = isL3,
        });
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
        var nh = new byte[] { nhA, nhB, nhC, nhD };
        var route = VppWireTypes.EncodeIpRoute(
            dstA, dstB, dstC, dstD, prefixLen,
            VppWireTypes.EncodeFibPathViaInterface(viaSwIfIndex, nh));
        var reply = await Connection.InvokeAsync<IpRouteAddDel, IpRouteAddDelReply>(
            new IpRouteAddDel { IsAdd = true, Route = route });
        Assert.Equal(0, reply.Response);
        _routes.Add(route);
    }

    public async Task<uint> CreateVhostUserIfAsync(string name)
    {
        Directory.CreateDirectory("/run/vpp/sockets");
        var sockPath = $"/run/vpp/sockets/{name}.sock";
        if (File.Exists(sockPath))
            File.Delete(sockPath);

        var reply = await Connection.InvokeAsync<CreateVhostUserIf, CreateVhostUserIfReply>(
            new CreateVhostUserIf
            {
                IsServer = true,
                SockFilename = sockPath,
                Tag = name,
            });
        Assert.Equal(0, reply.Response);
        _vhostInterfaces.Add(reply.SwIfIndex);
        return reply.SwIfIndex;
    }

    public async Task<uint> CreateOverlayIngressTableAsync()
    {
        var reply = await Connection.InvokeAsync<ClassifyAddDelTable, ClassifyAddDelTableReply>(
            new ClassifyAddDelTable
            {
                IsAdd = true,
                SkipNVectors = VppOverlayIngress.SkipNVectors,
                MatchNVectors = VppOverlayIngress.MatchNVectors,
                Mask = VppOverlayIngress.VniMatchMask,
            });
        Assert.Equal(0, reply.Response);
        _overlayTableIndex = reply.NewTableIndex;
        _classifyTableIndices.Add(reply.NewTableIndex);
        return reply.NewTableIndex;
    }

    public async Task AddOverlayIngressVniRuleAsync(uint tableIndex, uint vni)
    {
        var match = VppOverlayIngress.BuildVniMatchVector(vni);
        await AddClassifySessionAsync(tableIndex, match, VppOverlayIngress.SkipNVectors);
    }

    public async Task AttachOverlayIngressToUnderlayAsync(uint underlaySwIfIndex, uint tableIndex)
    {
        var reply = await Connection.InvokeAsync<InputAclSetInterface, InputAclSetInterfaceReply>(
            new InputAclSetInterface
            {
                SwIfIndex = underlaySwIfIndex,
                L2TableIndex = tableIndex,
                IsAdd = true,
            });
        Assert.Equal(0, reply.Response);
        _overlayUnderlayAttach = (underlaySwIfIndex, tableIndex);
    }

    public async Task<IReadOnlyList<IpRouteEntry>> DumpIp4RoutesAsync(uint tableId = 0)
        => await VppApiHelper.DumpIp4RoutesAsync(Connection, tableId);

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
        return StatSegmentReaders.ReadCombinedCounterSum(seg, dir, item.Index, swIfIndex);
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

        var before = StatSegmentReaders.ReadCombinedCounterSum(seg, dir, item.Index, swIfIndex);
        traffic();
        Thread.Sleep(settleMs);
        var after = StatSegmentReaders.ReadCombinedCounterSum(seg, dir, item.Index, swIfIndex);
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

    private async Task DetachClassifyIp4TableAsync(uint swIfIndex)
    {
        await Connection.InvokeAsync<ClassifySetInterfaceIpTable, ClassifySetInterfaceIpTableReply>(
            new ClassifySetInterfaceIpTable
            {
                IsIpv6 = false,
                SwIfIndex = swIfIndex,
                TableIndex = VppConstants.InvalidIndex,
            });
    }

    public async ValueTask DisposeAsync()
    {
        if (_overlayUnderlayAttach is (uint underlaySwIf, uint overlayTable))
        {
            try
            {
                await Connection.InvokeAsync<InputAclSetInterface, InputAclSetInterfaceReply>(
                    new InputAclSetInterface
                    {
                        SwIfIndex = underlaySwIf,
                        L2TableIndex = overlayTable,
                        IsAdd = false,
                    });
            }
            catch { /* best effort */ }
        }

        foreach (var (swIfIndex, _) in _classifyAttachments.ToArray())
        {
            try { await DetachClassifyIp4TableAsync(swIfIndex); }
            catch { /* best effort */ }
        }

        foreach (var tableIndex in _classifyTableIndices.ToArray())
        {
            try
            {
                await Connection.InvokeAsync<ClassifyAddDelTable, ClassifyAddDelTableReply>(
                    new ClassifyAddDelTable
                    {
                        IsAdd = false,
                        TableIndex = tableIndex,
                        DelChain = true,
                        Mask = new byte[16],
                    });
            }
            catch { /* best effort */ }
        }

        if (_classifyTableIndex is uint legacyTableIndex
            && !_classifyTableIndices.Contains(legacyTableIndex))
        {
            try
            {
                await Connection.InvokeAsync<ClassifyAddDelTable, ClassifyAddDelTableReply>(
                    new ClassifyAddDelTable
                    {
                        IsAdd = false,
                        TableIndex = legacyTableIndex,
                        DelChain = true,
                        Mask = new byte[16],
                    });
            }
            catch { /* best effort */ }
        }

        foreach (var tunnel in _vxlanTunnels.ToArray())
        {
            try
            {
                await Connection.InvokeAsync<VxlanAddDelTunnelV3, VxlanAddDelTunnelV3Reply>(tunnel);
            }
            catch { /* ignore */ }
        }

        foreach (var route in _routes.ToArray())
        {
            try
            {
                await Connection.InvokeAsync<IpRouteAddDel, IpRouteAddDelReply>(
                    new IpRouteAddDel { IsAdd = false, Route = route });
            }
            catch { /* ignore */ }
        }

        if (_bridgeDomainId is uint bdId)
        {
            foreach (var swIfIndex in _loopbacks.ToArray())
            {
                try
                {
                    await Connection.InvokeAsync<SwInterfaceSetL2Bridge, SwInterfaceSetL2BridgeReply>(
                        new SwInterfaceSetL2Bridge
                        {
                            RxSwIfIndex = swIfIndex,
                            BdId = bdId,
                            Enable = false,
                        });
                }
                catch { /* ignore */ }
            }

            try
            {
                await Connection.InvokeAsync<BridgeDomainAddDel, BridgeDomainAddDelReply>(
                    new BridgeDomainAddDel { BdId = bdId, IsAdd = false });
            }
            catch { /* ignore */ }
        }

        foreach (var swIfIndex in _loopbacks.ToArray())
        {
            try
            {
                await Connection.InvokeAsync<DeleteLoopback, DeleteLoopbackReply>(
                    new DeleteLoopback { SwIfIndex = swIfIndex });
            }
            catch { /* ignore */ }
        }

        foreach (var vhostSwIf in _vhostInterfaces.ToArray())
        {
            try
            {
                await Connection.InvokeAsync<DeleteVhostUserIf, DeleteVhostUserIfReply>(
                    new DeleteVhostUserIf { SwIfIndex = vhostSwIf });
            }
            catch { /* ignore */ }
        }

        foreach (var (tapName, hostIfName) in _taps.ToArray())
        {
            try { RunVppCtl($"delete tap {tapName}"); }
            catch { /* best effort */ }
            DeleteHostTapIfPresent(hostIfName);
        }

        if (_overlayTableIndex is uint overlayTableIndex
            && !_classifyTableIndices.Contains(overlayTableIndex))
        {
            try
            {
                await Connection.InvokeAsync<ClassifyAddDelTable, ClassifyAddDelTableReply>(
                    new ClassifyAddDelTable
                    {
                        IsAdd = false,
                        TableIndex = overlayTableIndex,
                        DelChain = true,
                        Mask = new byte[16],
                    });
            }
            catch { /* ignore */ }
        }

        await Connection.DisposeAsync();
    }
}
