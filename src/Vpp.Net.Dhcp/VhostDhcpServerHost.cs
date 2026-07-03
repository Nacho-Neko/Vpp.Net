using System.Collections.Concurrent;
using Vpp.Net.Api;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Core;
using Vpp.Net.Sdk.Memif;

namespace Vpp.Net.Dhcp;

/// <summary>
/// 管理各 VM vhost-user 的 memif DHCP 通道。
/// 控制面创建 VPP memif master + .NET memif slave;数据面仅 Span 批处理。
/// </summary>
public sealed class VhostDhcpServerHost : IAsyncDisposable
{
    private readonly IVppConnection _conn;
    private readonly IIpamLeaseSource _ipam;
    private readonly ConcurrentDictionary<string, VhostDhcpChannel> _channels = new(StringComparer.Ordinal);
    private CancellationTokenSource? _runCts;
    private Task? _runTask;

    public VhostDhcpServerHost(IVppConnection conn, IIpamLeaseSource ipam)
    {
        _conn = conn;
        _ipam = ipam;
    }

    public async Task<VhostDhcpChannel> RegisterVmAsync(
        string vmId,
        string subnetId,
        MemifMasterOptions masterOptions,
        CancellationToken cancellationToken = default)
    {
        if (_channels.ContainsKey(vmId))
            throw new InvalidOperationException($"VM '{vmId}' already registered.");

        var (swIfIndex, socketId, socketPath) = await VppMemifHelper.CreateMasterAsync(_conn, masterOptions, cancellationToken)
            .ConfigureAwait(false);
        MemifSlaveSession memif;
        try
        {
            memif = await MemifSlaveSession.ConnectAsync(
                new MemifSlaveOptions(
                    masterOptions.SocketPath,
                    masterOptions.Id,
                    masterOptions.RingEntries,
                    masterOptions.BufferSize,
                    masterOptions.Secret),
                cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await TryDeleteMemifMasterAsync(swIfIndex).ConfigureAwait(false);
            await TryDeleteMemifSocketAsync(socketId, socketPath).ConfigureAwait(false);
            throw;
        }

        var channel = new VhostDhcpChannel(vmId, subnetId, memif, _ipam, masterOptions.BufferSize)
        {
            MemifSwIfIndex = swIfIndex,
            MemifSocketId = socketId,
            MemifSocketPath = socketPath,
        };
        if (!_channels.TryAdd(vmId, channel))
        {
            await channel.DisposeAsync().ConfigureAwait(false);
            await TryDeleteMemifMasterAsync(swIfIndex).ConfigureAwait(false);
            await TryDeleteMemifSocketAsync(socketId, socketPath).ConfigureAwait(false);
            throw new InvalidOperationException($"VM '{vmId}' already registered.");
        }

        return channel;
    }

    /// <summary>注销通道:释放 memif slave 并删除 VPP 侧 memif master.</summary>
    public async Task UnregisterVmAsync(string vmId)
    {
        if (!_channels.TryRemove(vmId, out var channel))
            return;

        await channel.DisposeAsync().ConfigureAwait(false);
        await TryDeleteMemifMasterAsync(channel.MemifSwIfIndex).ConfigureAwait(false);
        await TryDeleteMemifSocketAsync(channel.MemifSocketId, channel.MemifSocketPath).ConfigureAwait(false);
    }

    public void Run(CancellationToken cancellationToken = default)
    {
        if (_runTask is not null)
            throw new InvalidOperationException("VhostDhcpServerHost is already running.");
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runTask = Task.Run(() => RunLoopAsync(_runCts.Token));
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var any = false;
            foreach (var channel in _channels.Values)
            {
                if (channel.PollOnce())
                    any = true;
            }

            if (!any)
                await Task.Delay(1, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task TryDeleteMemifMasterAsync(uint swIfIndex)
    {
        if (swIfIndex == 0)
            return;
        try
        {
            await _conn.InvokeAsync<MemifDelete, RetvalReply>(new MemifDelete { SwIfIndex = swIfIndex })
                .ConfigureAwait(false);
        }
        catch
        {
            /* best effort */
        }
    }

    private async Task TryDeleteMemifSocketAsync(uint socketId, string socketPath)
    {
        if (socketId == 0 || string.IsNullOrWhiteSpace(socketPath))
            return;
        try
        {
            await _conn.InvokeAsync<MemifSocketFilenameAddDelV2, MemifSocketFilenameAddDelV2Reply>(
                new MemifSocketFilenameAddDelV2
                {
                    IsAdd = false,
                    SocketId = socketId,
                    SocketFilename = socketPath,
                }).ConfigureAwait(false);
        }
        catch
        {
            /* best effort */
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_runCts is not null)
        {
            await _runCts.CancelAsync().ConfigureAwait(false);
            if (_runTask is not null)
            {
                try { await _runTask.ConfigureAwait(false); }
                catch (OperationCanceledException) { /* shutdown */ }
            }
        }

        foreach (var vmId in _channels.Keys)
            await UnregisterVmAsync(vmId).ConfigureAwait(false);
    }
}
