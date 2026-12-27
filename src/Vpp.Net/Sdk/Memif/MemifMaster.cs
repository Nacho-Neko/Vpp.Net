using Vpp.Net.Api;

namespace Vpp.Net.Sdk.Memif;

public static class MemifMaster
{
    /// <summary>在 VPP 里登记 socket 文件并建一个 memif master 口;对端用 <see cref="MemifSlaveSession"/> 连上来.</summary>
    public static async Task<(uint SwIfIndex, uint SocketId)> CreateAsync(
        IVppConnection vpp,
        MemifMasterOptions options,
        CancellationToken cancellationToken = default)
    {
        if (Path.GetDirectoryName(options.SocketPath) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);

        var socket = await vpp.InvokeAsync(
            new MemifSocketFilenameAddDelV2 { IsAdd = true, SocketId = options.SocketId, SocketFilename = options.SocketPath },
            cancellationToken).ConfigureAwait(false);
        var created = await vpp.InvokeAsync(
            new MemifCreateV2
            {
                Role = MemifRole.Master,
                Mode = MemifMode.Ethernet,
                RxQueues = 1,
                TxQueues = 1,
                Id = options.Id,
                SocketId = socket.SocketId,
                RingSize = (uint)options.RingEntries,
                BufferSize = (ushort)options.BufferSize,
                Secret = options.Secret,
            },
            cancellationToken).ConfigureAwait(false);
        return (created.SwIfIndex, socket.SocketId);
    }
}
