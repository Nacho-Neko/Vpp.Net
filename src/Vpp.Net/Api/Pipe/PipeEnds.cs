namespace Vpp.Net.Api;

/// <summary>一根 pipe 的两头,进一头的包从另一头出来.</summary>
/// <remarks>
/// vnet/devices/pipe/pipe.api (VPP 26.06):<c>vl_api_interface_index_t pipe_sw_if_index[2];</c>
/// 手写:给两个下标起了名字,省掉一个数组.VPP 里两头叫 <c>pipeN.0</c> 和 <c>pipeN.1</c>.
/// </remarks>
[VppType]
public partial record struct PipeEnds
{
    public uint End0 { get; init; }

    public uint End1 { get; init; }
}
