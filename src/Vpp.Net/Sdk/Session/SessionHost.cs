using System.Buffers.Binary;
using System.Net.Sockets;

namespace Vpp.Net.Sdk.Session;

public readonly record struct SessionHostOptions(
    string BridgeSocketPath = SessionBridgeConstants.DefaultBridgePath,
    string AppName = "vpp.net.session",
    int ReceiveBufferSize = 256 * 1024);

/// <summary>
/// 连接 vpp-session-bridge,将 VPP Session(TCP 已终结) 交给 <see cref="ISessionStage"/> 链.
/// </summary>
public sealed class SessionHost : IAsyncDisposable
{
    private readonly SessionHostOptions _options;
    private readonly List<ISessionStage> _stages = [];
    private SessionBridgeClient? _client;
    private CancellationTokenSource? _runCts;
    private Task? _runTask;

    public SessionHost(SessionHostOptions? options = null)
    {
        _options = options ?? new SessionHostOptions();
    }

    public void AddStage(ISessionStage stage)
    {
        ArgumentNullException.ThrowIfNull(stage);
        _stages.Add(stage);
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (_client is not null)
            throw new InvalidOperationException("SessionHost is already connected.");

        _client = new SessionBridgeClient(_options, this);
        await _client.ConnectAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Run(CancellationToken cancellationToken = default)
    {
        if (_client is null)
            throw new InvalidOperationException("SessionHost is not connected; call ConnectAsync first.");
        if (_runTask is not null)
            throw new InvalidOperationException("SessionHost is already running.");
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runTask = Task.Run(() => RunLoop(_runCts.Token));
    }

    /// <summary>pump 循环的致命异常;循环因异常退出后可在此观察原因.</summary>
    public Exception? PumpFault { get; private set; }

    /// <summary>单次 pump;测试或嵌入自定义循环时使用.</summary>
    public bool PumpOnce() => _client?.PumpOnce() ?? false;

    public bool TryWrite(ulong sessionId, ReadOnlySpan<byte> payload) =>
        _client?.TryWrite(sessionId, payload) ?? false;

    private void RunLoop(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (!PumpOnce())
                    Thread.Sleep(1);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PumpFault = ex;
        }
    }

    internal void DispatchOpened(in SessionOpenInfo info)
    {
        for (var i = 0; i < _stages.Count; i++)
        {
            if (_stages[i].OnOpened(info) != SessionStageResult.Continue)
                break;
        }
    }

    internal void DispatchData(ulong sessionId, ReadOnlySpan<byte> payload)
    {
        var output = new SessionOutput(_client!);
        for (var i = 0; i < _stages.Count; i++)
        {
            var result = _stages[i].OnData(sessionId, payload, output);
            if (result != SessionStageResult.Continue)
                break;
        }
    }

    internal void DispatchClosed(ulong sessionId, SessionCloseReason reason)
    {
        for (var i = 0; i < _stages.Count; i++)
            _stages[i].OnClosed(sessionId, reason);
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

        if (_client is not null)
            await _client.DisposeAsync().ConfigureAwait(false);
    }
}

internal sealed class SessionBridgeClient : IAsyncDisposable
{
    private readonly SessionHostOptions _options;
    private readonly SessionHost _host;
    private readonly Socket _socket;
    private readonly byte[] _headerScratch = new byte[SessionBridgeConstants.HeaderBytes];
    private readonly object _writeGate = new();
    private byte[] _payloadScratch;
    private bool _connected;

    public SessionBridgeClient(SessionHostOptions options, SessionHost host)
    {
        _options = options;
        _host = host;
        _socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        _payloadScratch = new byte[Math.Max(options.ReceiveBufferSize, 4096)];
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.BridgeSocketPath);
        var dir = Path.GetDirectoryName(_options.BridgeSocketPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        await _socket.ConnectAsync(new UnixDomainSocketEndPoint(_options.BridgeSocketPath), cancellationToken)
            .ConfigureAwait(false);
        _socket.ReceiveBufferSize = _options.ReceiveBufferSize;
        _socket.SendBufferSize = _options.ReceiveBufferSize;

        var hello = SessionBridgeWire.EncodeHello(_options.AppName);
        await _socket.SendAsync(hello, cancellationToken).ConfigureAwait(false);
        var (type, payloadLen) = await ReadFrameAsync(cancellationToken).ConfigureAwait(false);
        if (type != SessionBridgeMessageType.BridgeHelloAck)
            throw new InvalidOperationException($"Expected BridgeHelloAck, got {type}.");
        if (payloadLen > 0 && _payloadScratch[0] != 0)
            throw new InvalidOperationException("Bridge rejected hello.");

        _connected = true;
    }

    public bool PumpOnce()
    {
        if (!_connected)
            throw new InvalidOperationException("Session bridge client is not connected.");
        if (!_socket.Poll(0, SelectMode.SelectRead))
            return false;

        ReadFrameBlocking(out var type, out var payload);
        switch (type)
        {
            case SessionBridgeMessageType.SessionOpened:
                _host.DispatchOpened(SessionBridgeWire.DecodeSessionOpened(payload));
                break;
            case SessionBridgeMessageType.SessionData:
            {
                SessionBridgeWire.DecodeSessionData(payload, out var sessionId, out var data);
                _host.DispatchData(sessionId, data);
                break;
            }
            case SessionBridgeMessageType.SessionClosed:
            {
                var (sessionId, reason) = SessionBridgeWire.DecodeSessionClosed(payload);
                _host.DispatchClosed(sessionId, reason);
                break;
            }
            case SessionBridgeMessageType.BridgeError:
                throw new InvalidOperationException($"Bridge error: {DecodeError(payload)}");
        }

        return true;
    }

    public bool TryWrite(ulong sessionId, ReadOnlySpan<byte> payload)
    {
        if (!_connected)
            return false;

        var frame = SessionBridgeWire.EncodeWrite(sessionId, payload);
        // 多线程 stage 可能并发写回;整帧加锁,避免流上帧交错
        lock (_writeGate)
        {
            var sent = 0;
            while (sent < frame.Length)
                sent += _socket.Send(frame.AsSpan(sent), SocketFlags.None);
        }

        return true;
    }

    private async Task<(SessionBridgeMessageType Type, int PayloadLength)> ReadFrameAsync(
        CancellationToken cancellationToken)
    {
        await ReadExactAsync(_headerScratch, cancellationToken).ConfigureAwait(false);
        if (!SessionBridgeWire.TryReadHeader(_headerScratch, out var type, out var payloadLength, out _))
            throw new InvalidDataException("Invalid session bridge header.");

        if (payloadLength == 0)
            return (type, 0);

        EnsurePayloadCapacity(payloadLength);
        await ReadExactAsync(_payloadScratch.AsMemory(0, payloadLength), cancellationToken).ConfigureAwait(false);
        return (type, payloadLength);
    }

    private void ReadFrameBlocking(out SessionBridgeMessageType type, out ReadOnlySpan<byte> payload)
    {
        ReadExactBlocking(_headerScratch);
        if (!SessionBridgeWire.TryReadHeader(_headerScratch, out type, out var payloadLength, out _))
            throw new InvalidDataException("Invalid session bridge header.");

        if (payloadLength == 0)
        {
            payload = ReadOnlySpan<byte>.Empty;
            return;
        }

        EnsurePayloadCapacity(payloadLength);
        ReadExactBlocking(_payloadScratch.AsSpan(0, payloadLength));
        payload = _payloadScratch.AsSpan(0, payloadLength);
    }

    private async Task ReadExactAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var n = await _socket.ReceiveAsync(buffer[read..], cancellationToken).ConfigureAwait(false);
            if (n == 0)
                throw new EndOfStreamException("Session bridge disconnected.");
            read += n;
        }
    }

    private void ReadExactBlocking(Span<byte> buffer)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var n = _socket.Receive(buffer[read..], SocketFlags.None);
            if (n == 0)
                throw new EndOfStreamException("Session bridge disconnected.");
            read += n;
        }
    }

    private void EnsurePayloadCapacity(int payloadLength)
    {
        // 头部已校验 payloadLength ≤ MaxPayloadBytes;超 scratch 时扩容而非抛错,
        // 否则 payload 残留在流内,后续按 header 解析必然错位
        if (payloadLength <= _payloadScratch.Length)
            return;
        _payloadScratch = new byte[payloadLength];
    }

    private static string DecodeError(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 4)
            return "unknown";
        var code = BinaryPrimitives.ReadUInt32BigEndian(payload);
        var message = payload.Length > 4
            ? System.Text.Encoding.UTF8.GetString(payload[4..])
            : string.Empty;
        return $"{code}: {message}";
    }

    public ValueTask DisposeAsync()
    {
        _connected = false;
        _socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
