using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using Vpp.Net.Api;
using Vpp.Net.BinApi.Memclnt;
using Vpp.Net.Codec;

namespace Vpp.Net.Tests.Core;

/// <summary>unix socket 上的假 VPP:只懂 <see cref="RowDump"/> 和 <see cref="Echo"/>.一次 dump 的所有回复合成一次写,客户端会同时收到.</summary>
internal sealed class FakeVppServer : IAsyncDisposable
{
    private static readonly IVppMessage[] Messages =
        [new RowDump(), new RowDetails(), new Echo(), new EchoReply(), new ControlPing(), new ControlPingReply()];

    private readonly Socket _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private Socket? _client;

    public FakeVppServer()
    {
        _listener.Bind(new UnixDomainSocketEndPoint(Path));
        _listener.Listen();
        _loop = Task.Run(ServeAsync);
    }

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"vpp-{Guid.NewGuid():N}.sock");

    /// <summary>收下请求,不回复.</summary>
    public volatile bool Silent;

    /// <summary>像 VPP 退出一样断开.</summary>
    public void Drop() => _client?.Close();

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _client?.Dispose();
        _listener.Dispose();
        try { await _loop; }
        catch { /* 断开时读写都会报错 */ }
        File.Delete(Path);
        _stop.Dispose();
    }

    private async Task ServeAsync()
    {
        _client = await _listener.AcceptAsync(_stop.Token);
        await using var stream = new NetworkStream(_client);
        await ReadAsync(stream);
        await stream.WriteAsync(Frame(Hello()), _stop.Token);

        uint rows = 0;
        while (await ReadAsync(stream) is { } request)
        {
            var context = request.AsSpan(6, 4).ToArray();
            var value = request.Length > MessageCodec.RequestHeaderSize ? request[MessageCodec.RequestHeaderSize..] : [];
            if (Silent)
                continue;
            switch (Messages[BinaryPrimitives.ReadUInt16BigEndian(request) - 1])
            {
                case RowDump:
                    rows = BinaryPrimitives.ReadUInt32BigEndian(value);
                    break;
                case ControlPing:
                    var batch = Enumerable.Range(0, (int)rows).SelectMany(i => Frame([.. Id<RowDetails>(), .. context, .. U32((uint)i)]));
                    await stream.WriteAsync((byte[])[.. batch, .. Frame([.. Id<ControlPingReply>(), .. context, .. U32(0)])], _stop.Token);
                    break;
                case Echo:
                    await stream.WriteAsync(Frame([.. Id<EchoReply>(), .. context, .. value]), _stop.Token);
                    break;
            }
        }
    }

    private static byte[] Hello()
    {
        var table = Messages.SelectMany((m, i) => (byte[])
            [.. U16((ushort)(i + 1)), .. Encoding.ASCII.GetBytes($"{m.MessageName}_{m.CrcString}".PadRight(64, '\0'))]);
        return [.. new byte[10], .. U32(0), .. U32(1), .. U16((ushort)Messages.Length), .. table];
    }

    private async Task<byte[]?> ReadAsync(NetworkStream stream)
    {
        var header = new byte[16];
        if (await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, _stop.Token) < header.Length)
            return null;
        var payload = new byte[BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8))];
        await stream.ReadExactlyAsync(payload, _stop.Token);
        return payload;
    }

    private static byte[] Id<T>() => U16((ushort)(Array.FindIndex(Messages, m => m is T) + 1));

    private static byte[] Frame(byte[] payload) => [.. new byte[8], .. U32((uint)payload.Length), .. new byte[4], .. payload];

    private static byte[] U16(ushort value) => [(byte)(value >> 8), (byte)value];

    private static byte[] U32(uint value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];
}

internal abstract class ValueMessage(string name, VppMessageType type) : IVppCodecMessage
{
    public uint Value { get; set; }
    public string MessageName => name;
    public string CrcString => "00000000";
    public VppMessageType MessageType => type;
    public int Size => 4;
    public void EncodePayload(Span<byte> payload) => BinaryPrimitives.WriteUInt32BigEndian(payload, Value);
    public void DecodePayload(ReadOnlySpan<byte> payload) => Value = BinaryPrimitives.ReadUInt32BigEndian(payload);
}

/// <summary>要 <c>Value</c> 行,编号从 0 起.</summary>
internal sealed class RowDump() : ValueMessage("row_dump", VppMessageType.Request);

internal sealed class RowDetails() : ValueMessage("row_details", VppMessageType.Reply);

internal sealed class Echo() : ValueMessage("echo", VppMessageType.Request);

internal sealed class EchoReply() : ValueMessage("echo_reply", VppMessageType.Reply);
