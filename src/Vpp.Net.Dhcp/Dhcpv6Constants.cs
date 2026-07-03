namespace Vpp.Net.Dhcp;

/// <summary>DHCPv6 常量(RFC 8415).</summary>
public static class Dhcpv6Constants
{
    public const ushort ClientPort = 546;
    public const ushort ServerPort = 547;

    /// <summary>永久有效/首选生命周期(云主机静态绑定).</summary>
    public const uint PermanentLifetime = uint.MaxValue;

    public const ushort OptClientId = 1;
    public const ushort OptServerId = 2;
    public const ushort OptIaNa = 3;
    public const ushort OptIaAddr = 5;
    public const ushort OptDnsRecursive = 23;

    public const ushort DuidTypeLinkLayer = 3;
    public const ushort HardwareTypeEthernet = 1;
}

public enum Dhcpv6MessageType : byte
{
    Solicit = 1,
    Advertise = 2,
    Request = 3,
    Confirm = 4,
    Renew = 5,
    Rebind = 6,
    Reply = 7,
    Release = 8,
    Decline = 9,
    Reconfigure = 10,
    InformationRequest = 11,
}
