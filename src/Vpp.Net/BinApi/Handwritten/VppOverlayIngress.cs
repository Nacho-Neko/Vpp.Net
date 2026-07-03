namespace Vpp.Net.BinApi.Handwritten;

using Vpp.Net.Core;

/// <summary>
/// overlay 入向分流(Table 5) classify 约定(dataplane.md).
/// VNI 位于 Eth+IPv4+UDP 之后 VXLAN 头内,skip 2 × 16B,match 1 × 16B.
/// </summary>
public static class VppOverlayIngress
{
    public const uint LogicalTableId = 5;

    public const uint SkipNVectors = 2;
    public const uint MatchNVectors = 1;

    /// <summary>VNI 在 match vector 字节 9-11(24-bit VXLAN VNI).</summary>
    public static readonly byte[] VniMatchMask =
        VppApiHelper.ParseHexMask("000000000000000001ffff0000000000");

    public static byte[] BuildVniMatchVector(uint vni)
    {
        var vector = new byte[16];
        vector[9] = (byte)((vni >> 16) & 0xFF);
        vector[10] = (byte)((vni >> 8) & 0xFF);
        vector[11] = (byte)(vni & 0xFF);
        return vector;
    }

    public static byte[] BuildVniSessionMatch(uint vni)
        => VppApiHelper.BuildClassifySessionMatch(BuildVniMatchVector(vni), SkipNVectors);
}
