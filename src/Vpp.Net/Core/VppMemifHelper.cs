using Vpp.Net.Api;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Sdk.Memif;

namespace Vpp.Net.Core;

public static class VppMemifHelper
{
    public static async Task<(uint SwIfIndex, uint SocketId, string SocketPath)> CreateMasterAsync(
        IVppConnection conn,
        MemifMasterOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.SocketPath);
        var dir = Path.GetDirectoryName(options.SocketPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var socketReply = await conn.InvokeAsync<MemifSocketFilenameAddDelV2, MemifSocketFilenameAddDelV2Reply>(
            new MemifSocketFilenameAddDelV2
            {
                IsAdd = true,
                SocketId = options.SocketId,
                SocketFilename = options.SocketPath,
            },
            cancellationToken).ConfigureAwait(false);
        if (socketReply.Response != 0)
            throw new VppApiException($"memif_socket_filename_add_del_v2 failed with retval {socketReply.Response}");

        var createReply = await conn.InvokeAsync<MemifCreateV2, MemifCreateV2Reply>(
            new MemifCreateV2
            {
                Role = VppMemifRoles.Master,
                Mode = VppMemifModes.Ethernet,
                Id = options.Id,
                SocketId = socketReply.SocketId,
                RingSize = (uint)options.RingEntries,
                BufferSize = (ushort)options.BufferSize,
                Secret = options.Secret,
            },
            cancellationToken).ConfigureAwait(false);
        if (createReply.Response != 0)
            throw new VppApiException($"memif_create_v2 failed with retval {createReply.Response}");

        return (createReply.SwIfIndex, socketReply.SocketId, options.SocketPath);
    }
}
