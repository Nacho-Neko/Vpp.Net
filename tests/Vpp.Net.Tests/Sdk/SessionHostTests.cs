using System.Net;
using System.Net.Sockets;
using Vpp.Net.Sdk.Session;

namespace Vpp.Net.Tests.Sdk;

/// <summary>进程内 mock bridge:模拟 VPP Session → .NET 的 Unix 协议.</summary>
internal sealed class SessionBridgeTestServer : IAsyncDisposable
{
    private readonly string _socketPath;
    private readonly Socket _listen;
    private readonly CancellationTokenSource _cts = new();
    private Task? _acceptTask;
    private Socket? _client;

    public SessionBridgeTestServer(string? socketPath = null)
    {
        _socketPath = socketPath ?? Path.Combine(Path.GetTempPath(), $"zsb-{Guid.NewGuid():N}.sock");
        _listen = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        _listen.Bind(new UnixDomainSocketEndPoint(_socketPath));
        _listen.Listen(1);
    }

    public string SocketPath => _socketPath;

    public void Start() => _acceptTask = Task.Run(AcceptLoopAsync);

    public async Task WaitForClientAsync(CancellationToken cancellationToken = default)
    {
        while (_client is null && !cancellationToken.IsCancellationRequested)
            await Task.Delay(10, cancellationToken).ConfigureAwait(false);
    }

    public async Task PushOpenedAsync(SessionOpenInfo info, CancellationToken cancellationToken = default)
    {
        await WaitForClientAsync(cancellationToken).ConfigureAwait(false);
        var frame = SessionBridgeWire.EncodeSessionOpened(info);
        await SendAsync(frame, cancellationToken).ConfigureAwait(false);
    }

    public async Task PushDataAsync(ulong sessionId, byte[] payload, CancellationToken cancellationToken = default)
    {
        await WaitForClientAsync(cancellationToken).ConfigureAwait(false);
        var body = new byte[8 + payload.Length];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64BigEndian(body, sessionId);
        payload.CopyTo(body.AsSpan(8));
        var frame = SessionBridgeWire.Encode(SessionBridgeMessageType.SessionData, body);
        await SendAsync(frame, cancellationToken).ConfigureAwait(false);
    }

    private async Task AcceptLoopAsync()
    {
        try
        {
            _client = await _listen.AcceptAsync(_cts.Token).ConfigureAwait(false);
            var header = new byte[SessionBridgeConstants.HeaderBytes];
            await ReadExactAsync(_client, header, _cts.Token).ConfigureAwait(false);
            if (!SessionBridgeWire.TryReadHeader(header, out var type, out var len, out _))
                return;
            if (type != SessionBridgeMessageType.BridgeHello)
                return;
            if (len > 0)
            {
                var skip = new byte[len];
                await ReadExactAsync(_client, skip, _cts.Token).ConfigureAwait(false);
            }

            var ack = SessionBridgeWire.Encode(SessionBridgeMessageType.BridgeHelloAck, [0]);
            await SendAsync(ack, _cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            /* shutdown */
        }
    }

    private async Task SendAsync(byte[] frame, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_client is null, this);
        var sent = 0;
        while (sent < frame.Length)
            sent += await _client!.SendAsync(frame.AsMemory(sent), cancellationToken).ConfigureAwait(false);
    }

    private static async Task ReadExactAsync(Socket socket, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var n = await socket.ReceiveAsync(buffer[read..], cancellationToken).ConfigureAwait(false);
            if (n == 0)
                throw new EndOfStreamException();
            read += n;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync().ConfigureAwait(false);
        if (_acceptTask is not null)
        {
            try { await _acceptTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { /* shutdown */ }
        }

        _client?.Dispose();
        _listen.Dispose();
        try { File.Delete(_socketPath); } catch { /* best effort */ }
        _cts.Dispose();
    }
}

public sealed class EchoSessionStage : ISessionStage
{
    private readonly List<(ulong Id, byte[] Payload)> _received = [];

    public IReadOnlyList<(ulong Id, byte[] Payload)> Received => _received;

    public SessionStageResult OnOpened(in SessionOpenInfo info) => SessionStageResult.Continue;

    public SessionStageResult OnData(ulong sessionId, ReadOnlySpan<byte> payload, SessionOutput output)
    {
        _received.Add((sessionId, payload.ToArray()));
        output.Write(sessionId, payload);
        return SessionStageResult.Consumed;
    }

    public void OnClosed(ulong sessionId, SessionCloseReason reason) { }
}

public sealed class SessionHostTests
{
    [Fact]
    public async Task Host_receives_opened_and_data_from_mock_bridge()
    {
        await using var server = new SessionBridgeTestServer();
        server.Start();

        await using var host = new SessionHost(new SessionHostOptions(server.SocketPath));
        var stage = new EchoSessionStage();
        host.AddStage(stage);
        await host.ConnectAsync();

        await server.WaitForClientAsync();
        var opened = new SessionOpenInfo(
            1,
            1,
            new IPEndPoint(IPAddress.Parse("10.0.0.2"), 40000),
            new IPEndPoint(IPAddress.Parse("10.0.0.254"), 10808),
            null,
            SessionOpenFlags.None);
        await server.PushOpenedAsync(opened);
        Assert.True(host.PumpOnce());

        await server.PushDataAsync(1, "ping"u8.ToArray());
        Assert.True(host.PumpOnce());
        Assert.Single(stage.Received);
        Assert.Equal("ping"u8.ToArray(), stage.Received[0].Payload);
    }
}
