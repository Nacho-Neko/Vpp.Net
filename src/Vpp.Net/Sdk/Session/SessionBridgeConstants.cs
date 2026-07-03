namespace Vpp.Net.Sdk.Session;

public static class SessionBridgeConstants
{
    public const uint Magic = 0x5A504853; // "ZPHS"
    public const byte ProtocolVersion = 1;
    public const int HeaderBytes = 12;
    public const string DefaultBridgePath = "/run/zephyr/session-bridge.sock";
    public const int MaxPayloadBytes = 16 * 1024 * 1024;
}

public enum SessionBridgeMessageType : byte
{
    BridgeHello = 1,
    BridgeHelloAck = 2,
    SessionOpened = 3,
    SessionData = 4,
    SessionClosed = 5,
    SessionWrite = 6,
    BridgeError = 7,
}

[Flags]
public enum SessionOpenFlags : uint
{
    None = 0,
    HasOriginalDst = 1 << 0,
    IsIp6 = 1 << 1,
}

public enum SessionCloseReason : uint
{
    Unknown = 0,
    PeerClosed = 1,
    Reset = 2,
    BridgeShutdown = 3,
    HandlerClosed = 4,
}
