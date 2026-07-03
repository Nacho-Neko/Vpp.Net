namespace Vpp.Net.Dhcp;

public static class DhcpConstants
{
    public const byte BootRequest = 1;
    public const byte BootReply = 2;
    public const ushort ServerPort = 67;
    public const ushort ClientPort = 68;
    public const int BootpHeaderSize = 236;
    public const int MagicCookieOffset = 236;

    /// <summary>BOOTP flags 广播位(RFC 951);与 ciaddr==0 共同决定 OFFER/ACK 是否 L2/L3 广播.</summary>
    public const ushort BootpBroadcastFlag = 0x8000;

    /// <summary>
    /// 云主机永久租约(RFC 2131 Option 51 = 0xFFFFFFFF).
    /// 客户端不应因租约到期触发续租,避免 RENEW/REBIND 导致断网.
    /// </summary>
    public const uint PermanentLeaseSeconds = uint.MaxValue;

    public static ReadOnlySpan<byte> MagicCookie => [99, 130, 83, 99];
}

public enum DhcpMessageType : byte
{
    Discover = 1,
    Offer = 2,
    Request = 3,
    Decline = 4,
    Ack = 5,
    Nak = 6,
    Release = 7,
    Inform = 8,
}
