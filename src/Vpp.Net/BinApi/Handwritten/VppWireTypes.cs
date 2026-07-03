using Vpp.Net.Codec;

namespace Vpp.Net.BinApi.Handwritten;

/// <summary>VPP wire 结构编码(对齐 vl_api_*_t packed layout).</summary>
public static class VppWireTypes
{
    public const int AddressSize = 17;
    public const int PrefixSize = 18;
    public const int FibPathSize = 231;

    public static byte[] EncodeIp4Address(byte a, byte b, byte c, byte d)
    {
        var buf = new byte[AddressSize];
        buf[0] = 0; // ADDRESS_IP4
        buf[1] = a;
        buf[2] = b;
        buf[3] = c;
        buf[4] = d;
        return buf;
    }

    public static byte[] EncodeIp4Prefix(byte a, byte b, byte c, byte d, byte prefixLen)
    {
        var prefix = new byte[PrefixSize];
        var addr = EncodeIp4Address(a, b, c, d);
        addr.CopyTo(prefix, 0);
        prefix[17] = prefixLen;
        return prefix;
    }

    /// <summary>单路径 IPv4 路由: via 接口 + 可选 next-hop.</summary>
    public static byte[] EncodeFibPathViaInterface(uint swIfIndex, byte[]? nextHopIp4 = null)
    {
        var path = new byte[FibPathSize];
        var w = WireBuffer.Writer(path);
        w.EncodeU32(swIfIndex);
        w.EncodeU32(0); // table_id
        w.EncodeU32(0); // rpf_id
        w.EncodeU8(1); // weight
        w.EncodeU8(0); // preference
        w.EncodeU32(VppConstants.FibPathTypeNormal);
        w.EncodeU32(VppConstants.FibPathFlagNone);
        w.EncodeU32(VppConstants.FibPathNhProtoIp4);
        if (nextHopIp4 is { Length: >= 4 })
        {
            w.EncodeBytes(nextHopIp4, 4);
            w.EncodeBytes(new byte[12], 12);
        }
        else
        {
            w.EncodeBytes(new byte[16], 16);
        }

        w.EncodeU32(0); // via_label
        w.EncodeU32(0); // obj_id
        w.EncodeU32(VppConstants.InvalidIndex); // classify_table_index
        w.EncodeU8(0); // n_labels
        // label_stack[16] already zero
        return path;
    }

    public static byte[] EncodeIpRoute(
        byte prefixA,
        byte prefixB,
        byte prefixC,
        byte prefixD,
        byte prefixLen,
        byte[] fibPath,
        uint tableId = 0,
        uint statsIndex = VppConstants.InvalidIndex)
    {
        var route = new byte[4 + 4 + PrefixSize + 1 + FibPathSize];
        var w = WireBuffer.Writer(route);
        w.EncodeU32(tableId);
        w.EncodeU32(statsIndex);
        w.EncodeBytes(EncodeIp4Prefix(prefixA, prefixB, prefixC, prefixD, prefixLen), PrefixSize);
        w.EncodeU8(1); // n_paths
        w.EncodeBytes(fibPath, FibPathSize);
        return route;
    }

    public static IpRouteEntry DecodeIpRoute(ReadOnlySpan<byte> payload)
    {
        const int headerSize = 4 + 4 + PrefixSize + 1;
        if (payload.Length < headerSize)
            return IpRouteEntry.Empty;

        var buf = WireBuffer.Reader(payload);
        var tableId = buf.DecodeU32();
        var statsIndex = buf.DecodeU32();
        var prefix = buf.DecodeFixedBytes(PrefixSize);
        var nPaths = buf.DecodeU8();
        return new IpRouteEntry(
            tableId,
            statsIndex,
            prefix[1],
            prefix[2],
            prefix[3],
            prefix[4],
            prefix[17],
            nPaths);
    }
}
