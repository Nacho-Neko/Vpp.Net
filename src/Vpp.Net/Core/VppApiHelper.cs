using Vpp.Net.Api;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Codec;

namespace Vpp.Net.Core;

public static class VppApiHelper
{
    public static async Task<TReply> InvokeOkAsync<TRequest, TReply>(
        IVppConnection conn,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IVppCodecMessage
        where TReply : IVppCodecMessage, new()
    {
        var reply = await conn.InvokeAsync<TRequest, TReply>(request, cancellationToken).ConfigureAwait(false);
        if (reply is IHasRetval { Response: not 0 } r)
            throw new VppApiException($"{typeof(TRequest).Name} failed with retval {r.Response}")
            {
                Retval = r.Response,
            };
        return reply;
    }

    public static byte[] BuildIp4Prefix(byte a, byte b, byte c, byte d, byte prefixLen = 32)
    {
        var prefix = new byte[18];
        prefix[0] = 0; // ADDRESS_IP4
        prefix[1] = a;
        prefix[2] = b;
        prefix[3] = c;
        prefix[4] = d;
        prefix[17] = prefixLen;
        return prefix;
    }

    public static byte[] ParseHexMask(string hex)
    {
        var bytes = Convert.FromHexString(hex);
        return bytes;
    }

    /// <summary>
    /// Classify session match = skip vectors + match vectors (each 16 bytes).
    /// </summary>
    public static byte[] BuildClassifySessionMatch(byte[] matchVector, uint skipNVectors = 1)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(matchVector.Length, 16);
        var match = new byte[(int)((skipNVectors + 1) * 16)];
        matchVector.CopyTo(match, (int)(skipNVectors * 16));
        return match;
    }

    /// <summary>IP4 源地址匹配向量(skip=1 时 16 字节，源 IP 在字节 10-13)。</summary>
    public static byte[] BuildIp4SrcClassifyMatchVector(byte a, byte b, byte c, byte d)
    {
        var vector = new byte[16];
        vector[10] = a;
        vector[11] = b;
        vector[12] = c;
        vector[13] = d;
        return vector;
    }

    public static async Task<IReadOnlyList<IpRouteEntry>> DumpIp4RoutesAsync(
        IVppConnection conn,
        uint tableId = 0,
        CancellationToken cancellationToken = default)
    {
        var routes = new List<IpRouteEntry>();
        await foreach (var detail in conn.DumpAsync<IpRouteDump, IpRouteDetails>(
                           new IpRouteDump { TableId = tableId },
                           cancellationToken).ConfigureAwait(false))
        {
            routes.Add(detail.Route);
        }

        return routes;
    }

    public static async Task<IReadOnlyList<SwInterfaceDetails>> DumpInterfacesAsync(
        IVppConnection conn,
        CancellationToken cancellationToken = default)
    {
        var details = new List<SwInterfaceDetails>();
        await foreach (var detail in conn.DumpAsync<SwInterfaceDump, SwInterfaceDetails>(
                           new SwInterfaceDump(),
                           cancellationToken).ConfigureAwait(false))
        {
            details.Add(detail);
        }

        return details;
    }

    public static async Task<Dictionary<string, uint>> DumpInterfaceNameMapAsync(
        IVppConnection conn,
        CancellationToken cancellationToken = default)
    {
        var map = new Dictionary<string, uint>(StringComparer.Ordinal);
        foreach (var detail in await DumpInterfacesAsync(conn, cancellationToken).ConfigureAwait(false))
            IndexInterface(map, detail);

        return map;
    }

    /// <summary>VPP vhost 显示名是 <c>VirtualEthernet0/0/N</c>,创建时写的是 <c>tag</c>,两边都要能解析.</summary>
    public static void IndexInterface(Dictionary<string, uint> map, SwInterfaceDetails detail)
    {
        if (!string.IsNullOrEmpty(detail.InterfaceName))
            map[detail.InterfaceName] = detail.SwIfIndex;
        if (!string.IsNullOrEmpty(detail.Tag))
            map[detail.Tag] = detail.SwIfIndex;
    }
}
