using System.Buffers.Binary;
using System.Net.Sockets;
using Vpp.Net.Api;

namespace Vpp.Net.Transport;

/// <summary>
/// VPP Binary API Unix socket 传输(移植 FDio/govpp adapter/socketclient 帧格式).
/// 16-byte header + payload;无 callback,读写在 <see cref="VppConnection"/> 层 async 调度.
/// </summary>
public sealed class SocketTransport : IDisposable
{
    public const string DefaultSocketPath = "/run/vpp/api.sock";
    private const int FrameHeaderSize = 16;
    /// <summary>单帧 payload 上限;超过视为流错位/对端异常,防止畸形头触发超大分配.</summary>
    private const int MaxPayloadBytes = 64 * 1024 * 1024;

    private readonly string _socketPath;
    private Socket? _socket;
    private NetworkStream? _stream;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public SocketTransport(string? socketPath = null)
    {
        _socketPath = string.IsNullOrWhiteSpace(socketPath) ? DefaultSocketPath : socketPath;
    }

    public bool IsConnected => _stream is not null;

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (_stream is not null)
            return;

        if (!File.Exists(_socketPath))
            throw new VppTransportException($"VPP API socket not found: {_socketPath}");

        // VPP binary API socket 恒为 SOCK_STREAM(对齐 govpp socketclient);不做类型回退
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(_socketPath), cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException ex)
        {
            socket.Dispose();
            throw new VppTransportException($"connect to VPP API socket failed: {_socketPath}", ex);
        }

        _socket = socket;
        _stream = new NetworkStream(socket, ownsSocket: true);
    }

    public async Task<byte[]> ReadMessageAsync(CancellationToken cancellationToken = default)
    {
        var stream = _stream ?? throw new VppTransportException("transport not connected");
        var header = await ReadExactAsync(stream, FrameHeaderSize, cancellationToken).ConfigureAwait(false);
        var payloadLength = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8, 4));
        if (payloadLength == 0 || payloadLength > MaxPayloadBytes)
            throw new VppTransportException($"invalid VPP frame payload length {payloadLength}");
        return await ReadExactAsync(stream, (int)payloadLength, cancellationToken).ConfigureAwait(false);
    }

    public async Task<byte[]> ReadMessageAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout);
        try
        {
            return await ReadMessageAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new VppTimeoutException($"read timed out after {timeout}");
        }
    }

    public async Task WriteMessageAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        var stream = _stream ?? throw new VppTransportException("transport not connected");
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // header+payload 合并为单次写,避免半帧交错与多余 syscall
            var frame = new byte[FrameHeaderSize + payload.Length];
            BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(8, 4), (uint)payload.Length);
            payload.Span.CopyTo(frame.AsSpan(FrameHeaderSize));
            await stream.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _socket?.Dispose();
        _writeLock.Dispose();
    }

    private static async Task<byte[]> ReadExactAsync(Stream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken).ConfigureAwait(false);
            if (read == 0)
                throw new VppTransportException("VPP socket closed while reading");
            offset += read;
        }
        return buffer;
    }
}
