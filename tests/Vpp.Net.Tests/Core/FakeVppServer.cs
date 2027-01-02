using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace Vpp.Net.Tests.Core;

/// <summary>unix socket 上的假 VPP,只懂下面几条消息.一次 dump 的所有回复合成一次写,客户端会同时收到.</summary>
internal sealed class FakeVppServer : IAsyncDisposable
{
    private static readonly string[] Messages =
    [
        "row_dump_00000000", "row_details_00000000", "echo_00000000", "echo_reply_00000000",
        "poke_00000000", "poke_reply_e8d4e804", "control_ping_51077d14", "control_ping_reply_f6b0b8ca",
        "sw_interface_rx_placement_dump_f9e6675e", "sw_interface_rx_placement_details_9e44a7ce",
        "stamp_00000000", "stamp_reply_00000000",
    ];

    /// <summary>
    /// 2027-01-02 从一台 VPP 26.10 的 API 套接字上抄下来的 sw_interface_rx_placement_details,一行一条,整条消息:
    /// u16 _vl_msg_id(那台上是 879),u32 client_index,u32 context(当时发的是 0x11223344),sw_if_index,queue_id,worker_id,mode.
    /// </summary>
    private static readonly string[] CapturedRxPlacement =
    [
        "036F000000001122334400000003000000000000000000000001",
        "036F000000001122334400000008000000000000000000000001",
        "036F00000000112233440000000B000000000000000000000001",
        "036F00000000112233440000000C000000000000000000000001",
        "036F000000001122334400000002000000000000000000000001",
        "036F000000001122334400000007000000000000000000000001",
        "036F000000001122334400000001000000000000000000000001",
    ];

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

    /// <summary>连上来的客户端报的名字.</summary>
    public string? ClientName { get; private set; }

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

        // sockclnt_create { u16 _vl_msg_id; u32 context; string name[64]; }
        var create = (await ReadAsync(stream))!;
        Assert.Equal(15, BinaryPrimitives.ReadUInt16BigEndian(create));
        Assert.Equal(6 + 64, create.Length);
        ClientName = Encoding.ASCII.GetString(create.AsSpan(6)).TrimEnd('\0');
        await stream.WriteAsync(Frame(Hello()), _stop.Token);

        uint rows = 0;
        var placement = false;
        while (await ReadAsync(stream) is { } request)
        {
            // 请求的头:u16 _vl_msg_id,u32 client_index,u32 context.
            var context = request.AsSpan(6, 4).ToArray();
            var body = request[10..];
            if (Silent)
                continue;
            switch (Messages[BinaryPrimitives.ReadUInt16BigEndian(request) - 1])
            {
                case "row_dump_00000000":
                    rows = BinaryPrimitives.ReadUInt32BigEndian(body);
                    break;
                case "sw_interface_rx_placement_dump_f9e6675e":
                    placement = true;
                    break;
                case "control_ping_51077d14" when placement:
                    placement = false;
                    // 只换成这里的消息编号和这次请求的 context,别的字节原样.
                    var captured = CapturedRxPlacement.Select(Convert.FromHexString)
                        .SelectMany(m => Frame([.. Id("sw_interface_rx_placement_details"), .. m.AsSpan(2, 4), .. context, .. m.AsSpan(10)]));
                    await stream.WriteAsync((byte[])[.. captured, .. Frame([.. Id("control_ping_reply"), .. context, .. U32(0), .. U32(1), .. U32(4242)])], _stop.Token);
                    break;
                // 回复的头里 context 前面多一个 client_index.
                case "stamp_00000000":
                    await stream.WriteAsync(Frame([.. Id("stamp_reply"), .. U32(0x80000002), .. context, .. U32(0), .. body]), _stop.Token);
                    break;
                case "control_ping_51077d14":
                    var batch = Enumerable.Range(0, (int)rows).SelectMany(i => Frame([.. Id("row_details"), .. context, .. U32((uint)i)]));
                    await stream.WriteAsync((byte[])[.. batch, .. Frame([.. Id("control_ping_reply"), .. context, .. U32(0), .. U32(1), .. U32(4242)])], _stop.Token);
                    break;
                case "echo_00000000":
                    await stream.WriteAsync(Frame([.. Id("echo_reply"), .. context, .. U32(0), .. body]), _stop.Token);
                    break;
                // 值原样当 retval 回去.
                case "poke_00000000":
                    await stream.WriteAsync(Frame([.. Id("poke_reply"), .. context, .. body]), _stop.Token);
                    break;
            }
        }
    }

    /// <summary>sockclnt_create_reply:头里有 client_index,然后 response,index,count,消息表.</summary>
    private static byte[] Hello()
    {
        var table = Messages.SelectMany((m, i) => (byte[])[.. U16((ushort)(i + 1)), .. Encoding.ASCII.GetBytes(m.PadRight(64, '\0'))]);
        return [.. U16(16), .. U32(0), .. U32(0), .. U32(0), .. U32(1), .. U16((ushort)Messages.Length), .. table];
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

    private static byte[] Id(string name) => U16((ushort)(Array.FindIndex(Messages, m => m.StartsWith(name + "_", StringComparison.Ordinal) && m.Length == name.Length + 9) + 1));

    private static byte[] Frame(byte[] payload) => [.. new byte[8], .. U32((uint)payload.Length), .. new byte[4], .. payload];

    private static byte[] U16(ushort value) => [(byte)(value >> 8), (byte)value];

    private static byte[] U32(uint value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];
}

/// <summary>要 <c>Value</c> 行,编号从 0 起.</summary>
[VppMessage("row_dump", 0, Details = typeof(RowDetails))]
internal partial record struct RowDump
{
    public uint Value { get; init; }
}

[VppMessage("row_details", 0)]
internal partial record struct RowDetails
{
    public uint Value { get; init; }
}

[VppMessage("echo", 0, Reply = typeof(EchoReply))]
internal partial record struct Echo
{
    public uint Value { get; init; }
}

[VppMessage("echo_reply", 0)]
internal partial record struct EchoReply
{
    public uint Value { get; init; }
}

[VppMessage("stamp", 0, Reply = typeof(StampReply))]
internal partial record struct Stamp
{
    public uint Value { get; init; }
}

[VppMessage("stamp_reply", 0, ClientIndex = true)]
internal partial record struct StampReply
{
    public uint Value { get; init; }
}

/// <summary>回复只有 retval,就是 <c>Retval</c>.</summary>
[VppMessage("poke", 0)]
internal partial record struct Poke
{
    public int Retval { get; init; }
}

/// <summary>假 VPP 的消息表里没有它.</summary>
[VppMessage("missing", 0)]
internal partial record struct Missing;
