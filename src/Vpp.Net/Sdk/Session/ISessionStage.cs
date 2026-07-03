namespace Vpp.Net.Sdk.Session;

public enum SessionStageResult
{
    Continue,
    Consumed,
    CloseSession,
}

/// <summary>Session 级插件 stage;热路径避免分配.</summary>
public interface ISessionStage
{
    SessionStageResult OnOpened(in SessionOpenInfo info);

    SessionStageResult OnData(ulong sessionId, ReadOnlySpan<byte> payload, SessionOutput output);

    void OnClosed(ulong sessionId, SessionCloseReason reason);
}

/// <summary>Stage 写回 Bridge 的出口;直接持有 client,热路径零分配.</summary>
public readonly ref struct SessionOutput
{
    private readonly SessionBridgeClient? _client;

    internal SessionOutput(SessionBridgeClient client) => _client = client;

    public bool Write(ulong sessionId, ReadOnlySpan<byte> payload)
        => _client?.TryWrite(sessionId, payload) ?? false;
}
