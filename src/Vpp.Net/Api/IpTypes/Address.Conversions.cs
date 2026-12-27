using System.Net;

namespace Vpp.Net.Api;

public partial record struct Address
{
    public static implicit operator Address(IPAddress address)
        => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
            ? new Address { Af = AddressFamily.Ip4, Un = (Ip4Address)address }
            : new Address { Af = AddressFamily.Ip6, Un = (Ip6Address)address };

    public static Address Parse(string text) => IPAddress.Parse(text);

    public IPAddress ToIPAddress() => Af == AddressFamily.Ip4 ? Un.Ip4.ToIPAddress() : Un.Ip6.ToIPAddress();

    public override string ToString() => ToIPAddress().ToString();
}
