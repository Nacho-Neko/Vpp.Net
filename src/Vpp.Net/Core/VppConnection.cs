using System.Collections.Concurrent;
using Vpp.Net.Api;
using Vpp.Net.BinApi.Memclnt;
using Vpp.Net.Codec;
using Vpp.Net.Transport;

namespace Vpp.Net.Core;

/// <summary>
/// 纯 async VPP 连接(对齐 GoVPP Connection/Stream;无 native callback).
/// 后台读循环按 context 分发到 <see cref="TaskCompletionSource{T}"/>.
/// </summary>
public sealed class VppConnection : IVppConnection
{
    private readonly SocketTransport _transport;
    private readonly string _clientName;
    private readonly TimeSpan _defaultTimeout;
    private readonly ConcurrentDictionary<uint, TaskCompletionSource<byte[]>> _pending = new();
    private readonly ConcurrentDictionary<uint, ConcurrentQueue<byte[]>> _frameQueues = new();

    private CancellationTokenSource? _readerCts;
    private Task? _readerTask;
    private Exception? _readerFault;
    private uint _nextContext = 1;
    private ushort _sockDeleteMessageId;
    private Dictionary<string, ushort> _msgTable = new(StringComparer.Ordinal);

    public VppConnection(string? socketPath = null, string? clientName = null, TimeSpan? defaultTimeout = null)
    {
        _transport = new SocketTransport(socketPath);
        _clientName = string.IsNullOrWhiteSpace(clientName) ? "vpp.net" : clientName;
        _defaultTimeout = defaultTimeout ?? TimeSpan.FromSeconds(30);
    }

    public uint ClientIndex { get; private set; }

    public IReadOnlyDictionary<string, ushort> MessageTable => _msgTable;

    public static async Task<bool> PingAsync(
        string? socketPath = null,
        TimeSpan? connectTimeout = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var _ = await ConnectAsync(
                socketPath,
                connectTimeout: connectTimeout ?? TimeSpan.FromSeconds(2),
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<VppConnection> ConnectAsync(
        string? socketPath = null,
        string? clientName = null,
        TimeSpan? connectTimeout = null,
        CancellationToken cancellationToken = default)
    {
        var conn = new VppConnection(socketPath, clientName);
        await conn.OpenAsync(connectTimeout ?? TimeSpan.FromSeconds(3), cancellationToken).ConfigureAwait(false);
        return conn;
    }

    public ushort GetMessageId(IVppMessage message)
    {
        var key = $"{message.MessageName}_{message.CrcString}";
        if (_msgTable.TryGetValue(key, out var id))
            return id;
        throw new UnknownVppMessageException(message.MessageName, message.CrcString);
    }

    public async Task<TReply> InvokeAsync<TRequest, TReply>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IVppCodecMessage
        where TReply : IVppCodecMessage, new()
    {
        await using var stream = (VppStream)OpenStream(cancellationToken);
        await stream.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return await stream.ReceiveAsync<TReply>(cancellationToken).ConfigureAwait(false);
    }

    public async IAsyncEnumerable<TDetail> DumpAsync<TDump, TDetail>(
        TDump dump,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        where TDump : IVppCodecMessage
        where TDetail : IVppCodecMessage, new()
    {
        await using var stream = (VppStream)OpenStream(cancellationToken);
        var dumpContext = await stream.SendAsyncReturnContextAsync(dump, cancellationToken).ConfigureAwait(false);
        await stream.SendWithContextAsync(new ControlPing(), dumpContext, cancellationToken).ConfigureAwait(false);

        var detailId = GetMessageId(new TDetail());
        var pingReplyId = GetMessageId(new ControlPingReply());

        while (true)
        {
            var frame = await stream.ReceiveFrameForContextAsync(dumpContext, cancellationToken).ConfigureAwait(false);
            var msgId = MessageCodec.DecodeMessageId(frame);
            if (msgId == detailId)
            {
                var detail = new TDetail();
                MessageCodec.Decode(frame, detail);
                yield return detail;
                ArmReceive(dumpContext);
                continue;
            }

            if (msgId == pingReplyId)
                yield break;

            throw new VppApiException($"unexpected dump reply msg id {msgId}");
        }
    }

    public IVppStream OpenStream(CancellationToken cancellationToken = default)
        => new VppStream(this, cancellationToken);

    internal async Task SendFrameAsync(byte[] frame, uint context, CancellationToken cancellationToken)
    {
        MessageCodec.SetRequestHeader(frame, ClientIndex, context);
        await _transport.WriteMessageAsync(frame, cancellationToken).ConfigureAwait(false);
    }

    internal void ArmReceive(uint context)
    {
        if (_readerFault is { } fault)
            throw new VppTransportException("VPP connection reader faulted", fault);

        var tcs = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_pending.TryAdd(context, tcs))
            throw new InvalidOperationException($"duplicate context {context}");
        _frameQueues.TryAdd(context, new ConcurrentQueue<byte[]>());
    }

    /// <summary>回收 context 的 pending 与缓冲队列(stream 结束/放弃 dump 时调用,防泄漏).</summary>
    internal void ReleaseContext(uint context)
    {
        _pending.TryRemove(context, out _);
        _frameQueues.TryRemove(context, out _);
    }

    internal async Task SendFrameArmedAsync(byte[] frame, uint context, CancellationToken cancellationToken)
    {
        try
        {
            await SendFrameAsync(frame, context, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            ReleaseContext(context);
            throw;
        }
    }

    internal async Task<byte[]> ReceiveFrameAsync(uint context, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (_frameQueues.TryGetValue(context, out var queue) && queue.TryDequeue(out var buffered))
        {
            _pending.TryRemove(context, out _);
            return buffered;
        }

        if (!_pending.TryGetValue(context, out var tcs))
            throw new InvalidOperationException($"no pending receive armed for context {context}");

        using var reg = cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
        using var timeoutCts = new CancellationTokenSource(timeout);
        using var timeoutReg = timeoutCts.Token.Register(() =>
            tcs.TrySetException(new VppTimeoutException($"VPP reply timeout for context {context}")));

        try
        {
            return await tcs.Task.ConfigureAwait(false);
        }
        finally
        {
            _pending.TryRemove(context, out _);
        }
    }

    internal uint AllocateContext() => Interlocked.Increment(ref _nextContext);

    private async Task OpenAsync(TimeSpan connectTimeout, CancellationToken cancellationToken)
    {
        await _transport.ConnectAsync(cancellationToken).ConfigureAwait(false);

        var create = new SockclntCreate { Name = _clientName };
        var frame = MessageCodec.Encode(create, SockclntCreate.BootstrapMessageId);
        frame[5] = 123; // create context marker (GoVPP socketclient)
        await _transport.WriteMessageAsync(frame, cancellationToken).ConfigureAwait(false);
        var replyFrame = await _transport.ReadMessageAsync(connectTimeout, cancellationToken).ConfigureAwait(false);

        var reply = new SockclntCreateReply();
        // bootstrap reply 仍带 client_index+context(10 字节),普通 reply 仅 msg_id+context(6 字节)
        const int bootstrapReplyPayloadOffset = 10;
        if (replyFrame.Length < bootstrapReplyPayloadOffset)
            throw new VppApiException("truncated sockclnt_create_reply");
        reply.DecodePayload(replyFrame.AsSpan(bootstrapReplyPayloadOffset));
        if (reply.Response != 0)
            throw new VppApiException($"sockclnt_create failed with retval {reply.Response}");

        ClientIndex = reply.Index;
        _msgTable = BuildMessageTable(reply.MessageTable, out _sockDeleteMessageId);

        _readerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _readerTask = Task.Run(() => ReaderLoopAsync(_readerCts.Token), CancellationToken.None);
    }

    private static Dictionary<string, ushort> BuildMessageTable(
        IReadOnlyList<MessageTableEntry> table,
        out ushort sockDeleteMessageId)
    {
        sockDeleteMessageId = 0;
        var dict = new Dictionary<string, ushort>(table.Count, StringComparer.Ordinal);
        foreach (var entry in table)
        {
            var name = entry.Name.TrimEnd('\u0013');
            dict[name] = entry.Index;
            if (name.StartsWith("sockclnt_delete_", StringComparison.Ordinal))
                sockDeleteMessageId = entry.Index;
        }
        return dict;
    }

    private async Task ReaderLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var frame = await _transport.ReadMessageAsync(cancellationToken).ConfigureAwait(false);
                if (frame.Length < MessageCodec.ReplyHeaderSize)
                    continue;

                var context = MessageCodec.DecodeReplyContext(frame);
                if (_pending.TryGetValue(context, out var tcs) && tcs.TrySetResult(frame))
                    continue;

                // 仅缓冲已注册 context 的帧;未知 context(事件/过期回复)直接丢弃,避免无界堆积
                if (_frameQueues.TryGetValue(context, out var queue))
                    queue.Enqueue(frame);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // shutdown
        }
        catch (Exception ex)
        {
            _readerFault = ex;
            foreach (var kv in _pending)
            {
                if (_pending.TryRemove(kv.Key, out var tcs))
                    tcs.TrySetException(ex);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_readerCts is not null)
        {
            await _readerCts.CancelAsync().ConfigureAwait(false);
            if (_readerTask is not null)
            {
                try { await _readerTask.ConfigureAwait(false); }
                catch { /* ignore */ }
            }
        }

        if (_sockDeleteMessageId != 0 && ClientIndex != 0)
        {
            try
            {
                var delete = new SockclntDelete { Index = ClientIndex };
                var frame = MessageCodec.Encode(delete, _sockDeleteMessageId);
                MessageCodec.SetRequestHeader(frame, ClientIndex, 124);
                await _transport.WriteMessageAsync(frame).ConfigureAwait(false);
            }
            catch
            {
                /* best effort */
            }
        }

        _transport.Dispose();
        foreach (var kv in _pending)
        {
            if (_pending.TryRemove(kv.Key, out var tcs))
                tcs.TrySetCanceled();
        }
        _frameQueues.Clear();
    }

    private sealed class VppStream : IVppStream
    {
        private readonly VppConnection _connection;
        private readonly CancellationToken _cancellationToken;
        private readonly List<uint> _contexts = [];
        private uint _lastContext;
        private bool _closed;

        public VppStream(VppConnection connection, CancellationToken cancellationToken)
        {
            _connection = connection;
            _cancellationToken = cancellationToken;
        }

        public async Task SendAsync(IVppCodecMessage message, CancellationToken cancellationToken = default)
        {
            _lastContext = await SendAsyncReturnContextAsync(message, cancellationToken).ConfigureAwait(false);
        }

        internal async Task<uint> SendAsyncReturnContextAsync(
            IVppCodecMessage message,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            var msgId = _connection.GetMessageId(message);
            var context = _connection.AllocateContext();
            var frame = MessageCodec.Encode(message, msgId);
            _connection.ArmReceive(context);
            _contexts.Add(context);
            _lastContext = context;
            await _connection.SendFrameArmedAsync(frame, context, cancellationToken).ConfigureAwait(false);
            return context;
        }

        internal async Task SendWithContextAsync(
            IVppCodecMessage message,
            uint context,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            var msgId = _connection.GetMessageId(message);
            var frame = MessageCodec.Encode(message, msgId);
            await _connection.SendFrameAsync(frame, context, cancellationToken).ConfigureAwait(false);
        }

        internal void ArmReceive(uint context) => _connection.ArmReceive(context);

        public async Task<TReply> ReceiveAsync<TReply>(CancellationToken cancellationToken = default)
            where TReply : IVppCodecMessage, new()
        {
            var frame = await ReceiveFrameForContextAsync(_lastContext, cancellationToken).ConfigureAwait(false);
            var reply = new TReply();
            MessageCodec.Decode(frame, reply);
            return reply;
        }

        internal async Task<byte[]> ReceiveFrameForContextAsync(
            uint context,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken, cancellationToken);
            return await _connection.ReceiveFrameAsync(context, _connection._defaultTimeout, linked.Token)
                .ConfigureAwait(false);
        }

        public ValueTask DisposeAsync()
        {
            _closed = true;
            foreach (var context in _contexts)
                _connection.ReleaseContext(context);
            _contexts.Clear();
            return ValueTask.CompletedTask;
        }
    }
}
