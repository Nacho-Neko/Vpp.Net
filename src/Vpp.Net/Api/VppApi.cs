namespace Vpp.Net.Api;

/// <summary>VPP Binary API 消息类型(对齐 GoVPP <see href="https://github.com/FDio/govpp"/>).</summary>
public enum VppMessageType
{
    Request,
    Reply,
    Event,
    Other,
}

/// <summary>所有 VPP API 消息的公共契约;生成代码与手写 bootstrap 消息均实现此接口.</summary>
public interface IVppMessage
{
    string MessageName { get; }

    string CrcString { get; }

    VppMessageType MessageType { get; }
}

/// <summary>可编码/解码的二进制消息.</summary>
public interface IVppCodecMessage : IVppMessage
{
    int Size { get; }

    void EncodePayload(Span<byte> payload);

    void DecodePayload(ReadOnlySpan<byte> payload);
}

/// <summary>带 retval 的回复消息;0 为成功.</summary>
public interface IHasRetval
{
    int Response { get; }
}

/// <summary>连接 VPP 并发起 Request/Reply、Dump/Detail、Event 订阅.</summary>
public interface IVppConnection : IAsyncDisposable
{
    uint ClientIndex { get; }

    IReadOnlyDictionary<string, ushort> MessageTable { get; }

    ushort GetMessageId(IVppMessage message);

    Task<TReply> InvokeAsync<TRequest, TReply>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IVppCodecMessage
        where TReply : IVppCodecMessage, new();

    IAsyncEnumerable<TDetail> DumpAsync<TDump, TDetail>(
        TDump dump,
        CancellationToken cancellationToken = default)
        where TDump : IVppCodecMessage
        where TDetail : IVppCodecMessage, new();

    IVppStream OpenStream(CancellationToken cancellationToken = default);
}

/// <summary>低级 Stream API(对齐 GoVPP Stream;单 goroutine/单 stream 串行).</summary>
public interface IVppStream : IAsyncDisposable
{
    Task SendAsync(IVppCodecMessage message, CancellationToken cancellationToken = default);

    Task<TReply> ReceiveAsync<TReply>(CancellationToken cancellationToken = default)
        where TReply : IVppCodecMessage, new();
}
