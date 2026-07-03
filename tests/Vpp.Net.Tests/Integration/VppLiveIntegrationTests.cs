using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Core;
using Vpp.Net.Stats;

namespace Vpp.Net.Tests.Integration;

[Collection("VppLive")]
public sealed class VppLiveIntegrationTests
{
    private static readonly byte[] Ip4SrcClassifyMask =
        VppApiHelper.ParseHexMask("00000000000000000000ffffffff0000");

    [VppLiveFact]
    public async Task Connect_show_version_succeeds()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var reply = await session.Connection.InvokeAsync<ShowVersion, ShowVersionReply>(new ShowVersion());
        Assert.Equal(0, reply.Response);
        Assert.Contains("vpe", reply.Program, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(reply.Version));
    }

    [VppLiveFact]
    public async Task Create_loopback_and_admin_up()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var swIfIndex = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(swIfIndex);
        Assert.True(swIfIndex > 0);
    }

    [VppLiveFact]
    public async Task Create_bridge_domain_and_attach_interface()
    {
        const uint bdId = 9901;
        await using var session = await VppLiveSession.ConnectAsync();
        var swIfIndex = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(swIfIndex);
        await session.CreateBridgeDomainAsync(bdId);
        await session.AttachToBridgeAsync(swIfIndex, bdId);
    }

    [VppLiveFact]
    public async Task Create_classify_table_session_and_attach()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var swIfIndex = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(swIfIndex);
        await session.AddIp4Async(swIfIndex, 1, 2, 3, 4);

        var tableIndex = await session.CreateClassifyTableAsync(Ip4SrcClassifyMask);
        var match = VppApiHelper.BuildIp4SrcClassifyMatchVector(1, 2, 3, 4);
        await session.AddClassifySessionAsync(tableIndex, match);
        await session.AttachClassifyIp4TableAsync(swIfIndex, tableIndex);
    }

    [VppLiveFact]
    public async Task Read_if_rx_tx_counters_by_sw_if_index()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var (swIfIndex, destIp) = session.CreateTapPair(tapId: 10, subnetOctet: 88);

        var (rxBefore, rxAfter) = VppLiveSession.ObserveCombinedCounterDelta(
            swIfIndex,
            StatSegmentNaming.IfRxPath,
            () => VppLiveSession.HostPing(destIp, count: 5));

        Assert.True(
            rxAfter > rxBefore,
            $"expected rx counters to increase ({rxBefore}->{rxAfter})");
    }

    [VppLiveFact]
    public async Task Classify_session_accumulates_hits_after_traffic()
    {
        const byte subnetOctet = 89;
        await using var session = await VppLiveSession.ConnectAsync();
        var (swIfIndex, destIp) = session.CreateTapPair(tapId: 11, subnetOctet);

        var tableIndex = await session.CreateClassifyTableAsync(Ip4SrcClassifyMask);
        var match = VppApiHelper.BuildIp4SrcClassifyMatchVector(192, 168, subnetOctet, 1);
        await session.AddClassifySessionAsync(tableIndex, match);
        await session.AttachClassifyIp4TableAsync(swIfIndex, tableIndex);

        var hitsBefore = VppLiveSession.ReadClassifyHitsViaCli(tableIndex);
        VppLiveSession.HostPing(destIp, count: 10);
        await Task.Delay(300);
        var hitsAfter = VppLiveSession.ReadClassifyHitsViaCli(tableIndex);

        Assert.True(
            hitsAfter > hitsBefore,
            $"expected classify hits to increase ({hitsBefore} -> {hitsAfter})");

        var classifyStats = VppLiveSession.ListClassifyStatNames();
        Assert.NotEmpty(classifyStats);
    }

    [VppLiveFact]
    public async Task End_to_end_interface_bridge_acl_and_stats()
    {
        const uint bdId = 9902;
        const byte subnetOctet = 90;
        await using var session = await VppLiveSession.ConnectAsync();

        var iface = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(iface);
        await session.AddIp4Async(iface, 10, 0, 0, 1);
        await session.CreateBridgeDomainAsync(bdId);
        await session.AttachToBridgeAsync(iface, bdId);

        var (tapSwIfIndex, destIp) = session.CreateTapPair(tapId: 12, subnetOctet);
        var tableIndex = await session.CreateClassifyTableAsync(Ip4SrcClassifyMask);
        var match = VppApiHelper.BuildIp4SrcClassifyMatchVector(192, 168, subnetOctet, 1);
        await session.AddClassifySessionAsync(tableIndex, match);
        await session.AttachClassifyIp4TableAsync(tapSwIfIndex, tableIndex);

        VppLiveSession.HostPing(destIp, count: 5);
        await Task.Delay(300);

        var (rxPkts, _) = VppLiveSession.ReadCombinedForSwIfIndex(tapSwIfIndex, StatSegmentNaming.IfRxPath);
        var (txPkts, _) = VppLiveSession.ReadCombinedForSwIfIndex(tapSwIfIndex, StatSegmentNaming.IfTxPath);
        Assert.True(rxPkts > 0 || txPkts > 0, "expected non-zero interface counters on tap");

        var hits = VppLiveSession.ReadClassifyHitsViaCli(tableIndex);
        Assert.True(hits > 0, "expected classify ACL hits after host ping");
    }

    [VppLiveFact]
    public async Task Create_vxlan_tunnel_with_local_and_remote_vtep()
    {
        const uint vni = 10001;
        await using var session = await VppLiveSession.ConnectAsync();
        var localLoop = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(localLoop);
        await session.AddIp4Async(localLoop, 192, 168, 100, 1);

        var swIfIndex = await session.CreateVxlanTunnelAsync(
            192, 168, 100, 1,
            192, 168, 100, 2,
            vni);
        await session.AdminUpAsync(swIfIndex);

        var output = VppLiveSession.ReadVxlanTunnelViaCli();
        Assert.Contains("192.168.100.1", output, StringComparison.Ordinal);
        Assert.Contains("192.168.100.2", output, StringComparison.Ordinal);
        Assert.Contains(vni.ToString(), output, StringComparison.Ordinal);
        Assert.DoesNotContain("No vxlan tunnels configured", output, StringComparison.Ordinal);
    }

    [VppLiveFact]
    public async Task Add_ip4_route_and_verify_in_fib()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var loop = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(loop);
        await session.AddIp4Async(loop, 10, 50, 1, 1);

        await session.AddIp4RouteAsync(
            172, 16, 55, 0,
            prefixLen: 24,
            viaSwIfIndex: loop,
            nhA: 10, nhB: 50, nhC: 1, nhD: 1);

        var fib = VppLiveSession.ReadIpFibViaCli("172.16.55.0/24");
        Assert.Contains("172.16.55.0/24", fib, StringComparison.Ordinal);
        Assert.Contains("10.50.1.1", fib, StringComparison.Ordinal);
    }

    [VppLiveFact]
    public async Task Overlay_vxlan_route_and_vtep_end_to_end()
    {
        const uint vni = 10002;
        await using var session = await VppLiveSession.ConnectAsync();

        var underlay = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(underlay);
        await session.AddIp4Async(underlay, 10, 0, 0, 1);

        var vxlanSwIf = await session.CreateVxlanTunnelAsync(
            10, 0, 0, 1,
            10, 0, 0, 2,
            vni);
        await session.AdminUpAsync(vxlanSwIf);

        await session.AddIp4RouteAsync(
            10, 10, 0, 0,
            prefixLen: 24,
            viaSwIfIndex: vxlanSwIf,
            nhA: 10, nhB: 10, nhC: 0, nhD: 1);

        var vxlanOut = VppLiveSession.ReadVxlanTunnelViaCli();
        Assert.Contains(vni.ToString(), vxlanOut, StringComparison.Ordinal);
        Assert.Contains("10.0.0.1", vxlanOut, StringComparison.Ordinal);
        Assert.Contains("10.0.0.2", vxlanOut, StringComparison.Ordinal);

        var fib = VppLiveSession.ReadIpFibViaCli("10.10.0.0/24");
        Assert.Contains("10.10.0.0/24", fib, StringComparison.Ordinal);
    }

    [VppLiveFact]
    public async Task Create_vhost_user_interface()
    {
        const string name = "vhost-user-test";
        await using var session = await VppLiveSession.ConnectAsync();
        var swIfIndex = await session.CreateVhostUserIfAsync(name);
        await session.AdminUpAsync(swIfIndex);

        Assert.True(swIfIndex > 0);
        var output = VppLiveSession.RunVppCtlCapture($"show int {name}");
        Assert.Contains(name, output, StringComparison.OrdinalIgnoreCase);
    }

    [VppLiveFact]
    public async Task Dump_ip_fib_includes_added_route()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var loop = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(loop);
        await session.AddIp4Async(loop, 10, 60, 1, 1);

        await session.AddIp4RouteAsync(
            172, 16, 66, 0,
            prefixLen: 24,
            viaSwIfIndex: loop,
            nhA: 10, nhB: 60, nhC: 1, nhD: 1);

        var routes = await session.DumpIp4RoutesAsync();
        Assert.Contains(
            routes,
            r => r.PrefixA == 172 && r.PrefixB == 16 && r.PrefixC == 66 && r.PrefixLen == 24);
    }

    [VppLiveFact]
    public async Task Overlay_ingress_table5_vni_classify_on_underlay()
    {
        const uint vni = 10001;
        await using var session = await VppLiveSession.ConnectAsync();

        var (underlaySwIf, _) = session.CreateTapPair(tapId: 20, subnetOctet: 120);
        var localLoop = await session.CreateLoopbackAsync();
        await session.AdminUpAsync(localLoop);
        await session.AddIp4Async(localLoop, 10, 255, 0, 10);

        var vpcSwIf = await session.CreateVxlanTunnelAsync(
            10, 255, 0, 10,
            10, 255, 0, 20,
            vni);
        await session.AdminUpAsync(vpcSwIf);

        var tableIndex = await session.CreateOverlayIngressTableAsync();
        await session.AddOverlayIngressVniRuleAsync(tableIndex, vni);
        await session.AttachOverlayIngressToUnderlayAsync(underlaySwIf, tableIndex);

        Assert.Equal(VppOverlayIngress.LogicalTableId, 5u);

        var classifyOut = VppLiveSession.ReadClassifyTableVerboseViaCli(tableIndex);
        Assert.Contains("skip 2", classifyOut, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("match 1", classifyOut, StringComparison.OrdinalIgnoreCase);

        var inAclOut = VppLiveSession.ReadInAclViaCli();
        Assert.Contains(underlaySwIf.ToString(), inAclOut, StringComparison.Ordinal);
        Assert.Contains(tableIndex.ToString(), inAclOut, StringComparison.Ordinal);

        var vxlanOut = VppLiveSession.ReadVxlanTunnelViaCli();
        Assert.Contains(vni.ToString(), vxlanOut, StringComparison.Ordinal);
        Assert.Contains("10.255.0.10", vxlanOut, StringComparison.Ordinal);
    }
}
