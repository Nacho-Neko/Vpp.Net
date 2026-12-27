namespace Vpp.Net.Api;

public partial record struct Prefix
{
    /// <summary><c>10.0.0.1/24</c>;和 <see cref="System.Net.IPNetwork"/> 不同,主机位可以不是 0(接口地址就是这样).</summary>
    public static Prefix Parse(string text)
    {
        var slash = text.IndexOf('/');
        return slash < 0
            ? throw new FormatException($"not an address/length: {text}")
            : new Prefix { Address = Address.Parse(text[..slash]), Len = byte.Parse(text.AsSpan(slash + 1)) };
    }

    public override string ToString() => $"{Address}/{Len}";
}
