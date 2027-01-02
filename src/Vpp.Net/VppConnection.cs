using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading.Channels;
using Vpp.Net.Api;

namespace Vpp.Net;

/// <summary>
/// VPP Binary API 的 unix socket 连接.可以并发用:每个请求一个 context,
/// 后台读循环按 context 把回复交给等它的人,同一个请求的多条回复按到达顺序排队.
/// </summary>
public sealed class VppConnection : IVppConnection
{
    public const string DefaultSocketPath = "/run/vpp/api.sock";

    /// <summary>每条消息前面的 msgbuf_t(vlibapi/api_common.h):q 8 字节,data_len 4,gc_mark_timestamp 4.</summary>
    private const int TransportHeaderSize = 16;
    private const int DataLengthOffset = 8;

    /// <summary>回复和 details 的头:u16 _vl_msg_id,u32 context.</summary>
    private const int ReplyHeaderSize = 6;

    /// <summary>少数回复的头:u16 _vl_msg_id,u32 client_index,u32 context.</summary>
    private const int ClientIndexReplyHeaderSize = 10;

    /// <summary>长度字段比这还大就是流错位了.</summary>
    private const uint MaxMessageBytes = 64 << 20;

    /// <summary>消息表要连上之后才拿得到,这一条的编号是固定的:memclnt.api 里的第 15 条.</summary>
    private const ushort SockclntCreateMessageId = 15;

    private readonly NetworkStream _stream;
    private readonly TimeSpan _replyTimeout;
    private readonly SemaphoreSlim _writing = new(1, 1);
    private readonly ConcurrentDictionary<uint, Channel<Received>> _waiting = new();

    /// <summary>头里带 client_index 的回复的编号.读循环要先知道是哪几条才找得到 context,所以发请求之前登记.</summary>
    private readonly ConcurrentDictionary<ushort, bool> _clientIndexed = new();
    private readonly byte[] _header = new byte[TransportHeaderSize];
    private readonly CancellationTokenSource _closing = new();
    private FrozenDictionary<string, ushort> _messageIds = FrozenDictionary<string, ushort>.Empty;
    private Task _reading = Task.CompletedTask;
    private volatile Exception? _fault;
    private uint _clientIndex;
    private uint _lastContext;
    private int _disposed;

    private VppConnection(Socket socket, TimeSpan replyTimeout)
    {
        _stream = new NetworkStream(socket, ownsSocket: true);
        _replyTimeout = replyTimeout;
    }

    /// <param name="connectTimeout">连上并拿到消息表的时限,默认 3 秒.</param>
    /// <param name="replyTimeout">每条回复的时限,默认 30 秒.</param>
    public static async Task<VppConnection> ConnectAsync(
        string socketPath = DefaultSocketPath,
        string clientName = "vpp.net",
        TimeSpan? connectTimeout = null,
        TimeSpan? replyTimeout = null,
        CancellationToken cancellationToken = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(connectTimeout ?? TimeSpan.FromSeconds(3));

        var socket = new Socket(System.Net.Sockets.AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), limit.Token).ConfigureAwait(false);
            var connection = new VppConnection(socket, replyTimeout ?? TimeSpan.FromSeconds(30));
            await connection.HandshakeAsync(clientName, limit.Token).ConfigureAwait(false);
            return connection;
        }
        catch (Exception e)
        {
            socket.Dispose();
            if (e is OperationCanceledException && !cancellationToken.IsCancellationRequested)
                throw new VppTimeoutException($"timed out connecting to VPP API socket {socketPath}");
            if (e is SocketException or IOException)
                throw new VppTransportException($"cannot connect to VPP API socket {socketPath}", e);
            throw;
        }
    }

    public async Task InvokeAsync(IVppRequest request, CancellationToken cancellationToken = default)
    {
        // autoreply:回复叫 <名字>_reply,只有 retval,所以 CRC 都一样.
        using var reply = await ExchangeAsync(request, $"{request.Id[..^9]}_reply_e8d4e804", cancellationToken).ConfigureAwait(false);
        if (BinaryPrimitives.ReadInt32BigEndian(reply.Body) is var retval and not 0)
            throw new VppApiException($"{request.Id} failed: retval {retval}", retval);
    }

    public async Task<TReply> InvokeAsync<TReply>(IVppRequest<TReply> request, CancellationToken cancellationToken = default)
        where TReply : IVppReply<TReply>
    {
        Expect<TReply>();
        using var message = await ExchangeAsync(request, TReply.Id, cancellationToken).ConfigureAwait(false);
        return Parse(message, request);

        static TReply Parse(Received message, IVppMessage request)
        {
            var reader = new WireReader(message.Body);
            var reply = TReply.ReadReply(ref reader, out var retval);
            return retval == 0 ? reply : throw new VppApiException($"{request.Id} failed: retval {retval}", retval);
        }
    }

    public async IAsyncEnumerable<TDetails> DumpAsync<TDetails>(
        IVppDump<TDetails> request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
        where TDetails : IVppReply<TDetails>
    {
        var details = MessageId(TDetails.Id);
        var end = MessageId(IdOf<ControlPingReply>());
        Expect<TDetails>();
        var context = Interlocked.Increment(ref _lastContext);
        var replies = Listen(context);
        try
        {
            // VPP 不说 dump 到哪结束:后面跟一条同 context 的 control_ping,它的回复排在最后一条 details 之后.
            await SendAsync(request, context, cancellationToken).ConfigureAwait(false);
            await SendAsync(new ControlPing(), context, cancellationToken).ConfigureAwait(false);
            while (true)
            {
                using var message = await ReceiveAsync(replies, cancellationToken).ConfigureAwait(false);
                if (message.Id == end)
                    yield break;
                if (message.Id != details)
                    throw new VppApiException($"{request.Id}: expected {TDetails.Id}, got message {message.Id}");
                yield return Parse(message);
            }
        }
        finally
        {
            _waiting.TryRemove(context, out _);
        }

        static TDetails Parse(Received message)
        {
            var reader = new WireReader(message.Body);
            return TDetails.ReadReply(ref reader, out _);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _fault ??= new ObjectDisposedException(nameof(VppConnection));
        await _closing.CancelAsync().ConfigureAwait(false);
        await _reading.ConfigureAwait(false);

        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await SendAsync(new SockclntDelete { Index = _clientIndex }, context: 0, limit.Token).ConfigureAwait(false);
        }
        catch
        {
            // VPP 已经不在了,或者它的版本里这条消息对不上;断开连接它一样会清理.
        }

        await _stream.DisposeAsync().ConfigureAwait(false);
        foreach (var replies in _waiting.Values)
            replies.Writer.TryComplete(_fault);
    }

    private async Task HandshakeAsync(string clientName, CancellationToken cancellationToken)
    {
        await WriteAsync(
            TransportHeaderSize + 6 + 64,
            // sockclnt_create { u16 _vl_msg_id; u32 context; string name[64]; }:唯一一条没有 client_index 的请求.
            (ref WireWriter w) =>
            {
                w.U16(SockclntCreateMessageId);
                w.U32(0);
                w.String(clientName, 64);
            },
            cancellationToken).ConfigureAwait(false);

        using var reply = await ReadAsync(cancellationToken).ConfigureAwait(false);
        (_clientIndex, _messageIds) = ReadMessageTable(reply.Whole);
        _reading = Task.Run(ReadLoopAsync, CancellationToken.None);
    }

    /// <summary>
    /// sockclnt_create_reply { u16 _vl_msg_id; u32 client_index; u32 context; i32 response; u32 index; u16 count;
    /// message_table_entry { u16 index; string name[64]; } message_table[count]; }
    /// </summary>
    private static (uint ClientIndex, FrozenDictionary<string, ushort> MessageIds) ReadMessageTable(ReadOnlySpan<byte> message)
    {
        var reader = new WireReader(message);
        reader.U16();
        reader.U32();
        reader.U32();
        if (reader.I32() is var response and not 0)
            throw new VppApiException($"sockclnt_create failed: response {response}", response);

        var clientIndex = reader.U32();
        var ids = new Dictionary<string, ushort>(StringComparer.Ordinal);
        for (var left = reader.U16(); left > 0; left--)
        {
            var id = reader.U16();
            ids[reader.String(64)] = id;
        }

        return (clientIndex, ids.ToFrozenDictionary(StringComparer.Ordinal));
    }

    private static string IdOf<TReply>()
        where TReply : IVppReply<TReply>
        => TReply.Id;

    private ushort MessageId(string id)
        => _messageIds.TryGetValue(id, out var number) ? number : throw new UnknownVppMessageException(id);

    /// <summary>要等这种回复了.VPP 不认识它时不管,发请求的地方会报.</summary>
    private void Expect<TReply>()
        where TReply : IVppReply<TReply>
    {
        if (TReply.HasClientIndex && _messageIds.TryGetValue(TReply.Id, out var number))
            _clientIndexed.TryAdd(number, true);
    }

    /// <summary>请求的头:u16 _vl_msg_id,u32 client_index,u32 context.</summary>
    private Task SendAsync(IVppMessage message, uint context, CancellationToken cancellationToken)
    {
        var id = MessageId(message.Id);
        return WriteAsync(
            TransportHeaderSize + 10 + message.Size,
            (ref WireWriter w) =>
            {
                w.U16(id);
                w.U32(_clientIndex);
                w.U32(context);
                message.Write(ref w);
            },
            cancellationToken);
    }

    private delegate void Encode(ref WireWriter writer);

    /// <summary>传输头和消息拼在一块借来的内存里,一次写出去.</summary>
    private async Task WriteAsync(int size, Encode encode, CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            buffer.AsSpan(0, TransportHeaderSize).Clear();
            BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(DataLengthOffset), (uint)(size - TransportHeaderSize));
            var writer = new WireWriter(buffer.AsSpan(TransportHeaderSize, size - TransportHeaderSize));
            encode(ref writer);

            await _writing.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await _stream.WriteAsync(buffer.AsMemory(0, size), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _writing.Release();
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task<Received> ReadAsync(CancellationToken cancellationToken)
    {
        await _stream.ReadExactlyAsync(_header, cancellationToken).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadUInt32BigEndian(_header.AsSpan(DataLengthOffset));
        if (length is < ReplyHeaderSize or > MaxMessageBytes)
            throw new VppTransportException($"invalid VPP message length {length}");

        var message = new Received(ArrayPool<byte>.Shared.Rent((int)length), (int)length);
        try
        {
            await _stream.ReadExactlyAsync(message.Buffer.AsMemory(0, message.Length), cancellationToken).ConfigureAwait(false);
            return message;
        }
        catch
        {
            message.Dispose();
            throw;
        }
    }

    private async Task ReadLoopAsync()
    {
        try
        {
            while (true)
            {
                var message = await ReadAsync(_closing.Token).ConfigureAwait(false);
                if (_clientIndexed.ContainsKey(message.Id))
                {
                    if (message.Length < ClientIndexReplyHeaderSize)
                    {
                        var length = message.Length;
                        message.Dispose();
                        throw new VppTransportException($"invalid VPP message length {length}");
                    }

                    message = message with { HeaderSize = ClientIndexReplyHeaderSize };
                }

                // 没人等的 context(放弃了的 dump 剩下的回复,事件)直接丢掉.
                if (!_waiting.TryGetValue(message.Context, out var replies) || !replies.Writer.TryWrite(message))
                    message.Dispose();
            }
        }
        catch (Exception e)
        {
            // 先记下再通知:Listen 是先登记再看 _fault,两边总有一边看得到.
            _fault ??= e as VppTransportException ?? new VppTransportException("VPP API socket closed", e);
            foreach (var replies in _waiting.Values)
                replies.Writer.TryComplete(_fault);
        }
    }

    /// <summary>要在发送之前登记:回复可能马上就到.</summary>
    private Channel<Received> Listen(uint context)
    {
        var replies = Channel.CreateUnbounded<Received>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        _waiting[context] = replies;
        if (_fault is { } fault)
        {
            _waiting.TryRemove(context, out _);
            throw new VppTransportException("VPP connection is closed", fault);
        }

        return replies;
    }

    private async Task<Received> ExchangeAsync(IVppMessage request, string replyId, CancellationToken cancellationToken)
    {
        // 先看请求:版本对不上时两个都不认识,报请求的名字才看得懂.
        MessageId(request.Id);
        var expected = MessageId(replyId);
        var context = Interlocked.Increment(ref _lastContext);
        var replies = Listen(context);
        try
        {
            await SendAsync(request, context, cancellationToken).ConfigureAwait(false);
            var reply = await ReceiveAsync(replies, cancellationToken).ConfigureAwait(false);
            if (reply.Id == expected)
                return reply;

            reply.Dispose();
            throw new VppApiException($"{request.Id}: expected {replyId}, got message {reply.Id}");
        }
        finally
        {
            _waiting.TryRemove(context, out _);
        }
    }

    private async Task<Received> ReceiveAsync(Channel<Received> replies, CancellationToken cancellationToken)
    {
        if (replies.Reader.TryRead(out var ready))
            return ready;

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_replyTimeout);
        try
        {
            return await replies.Reader.ReadAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new VppTimeoutException($"VPP did not reply within {_replyTimeout}");
        }
        catch (ChannelClosedException closed) when (closed.InnerException is { } fault)
        {
            ExceptionDispatchInfo.Throw(fault);
            throw;
        }
    }

    /// <summary>收到的一条消息,内存是借的:解析完就还,解析出来的值不指向它.</summary>
    /// <param name="HeaderSize">头有多长;context 是头的最后 4 个字节.</param>
    private readonly record struct Received(byte[] Buffer, int Length, int HeaderSize = ReplyHeaderSize) : IDisposable
    {
        public ReadOnlySpan<byte> Whole => Buffer.AsSpan(0, Length);

        public ushort Id => BinaryPrimitives.ReadUInt16BigEndian(Buffer);

        public uint Context => BinaryPrimitives.ReadUInt32BigEndian(Buffer.AsSpan(HeaderSize - 4));

        /// <summary>头之后的部分.</summary>
        public ReadOnlySpan<byte> Body => Buffer.AsSpan(HeaderSize, Length - HeaderSize);

        public void Dispose() => ArrayPool<byte>.Shared.Return(Buffer);
    }
}
