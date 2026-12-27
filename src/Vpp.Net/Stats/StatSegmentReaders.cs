using System.Text;

namespace Vpp.Net.Stats;

/// <summary>
/// 按目录下标读计数器.计数器是"每个线程一个向量"的向量(<c>counter_t **</c> / <c>vlib_counter_t **</c>),
/// 列下标对接口计数器来说就是 sw_if_index;读出来的是各线程之和.
/// </summary>
public static class StatSegmentReaders
{
    public const uint ColumnAll = uint.MaxValue;

    /// <summary>vlib_counter_t:packets,bytes 各 8 字节.</summary>
    public static (ulong Packets, ulong Bytes) ReadCombinedCounterSum(VppStatSegment segment, uint index, uint column = ColumnAll)
        => Sum(segment, index, column, StatDirectoryType.CounterVectorCombined, width: 16);

    /// <summary>counter_t:一个 8 字节的数.</summary>
    public static ulong ReadSimpleCounterSum(VppStatSegment segment, uint index, uint column = ColumnAll)
        => Sum(segment, index, column, StatDirectoryType.CounterVectorSimple, width: 8).First;

    /// <summary>这个计数器有多少列(各线程里最长的那个).</summary>
    public static uint ColumnCount(VppStatSegment segment, uint index)
    {
        var entry = Resolve(segment, segment.ReadEntry(index), out _);
        if (entry.Type is not (StatDirectoryType.CounterVectorSimple or StatDirectoryType.CounterVectorCombined))
            return 0;

        var threads = segment.Offset(entry.DataPointer);
        uint columns = 0;
        for (uint t = 0, count = threads < 0 ? 0 : segment.VecLength(threads); t < count; t++)
        {
            if (segment.Offset(segment.ReadInt64(threads + (long)t * 8)) is >= 0 and var counters)
                columns = Math.Max(columns, segment.VecLength(counters));
        }

        return columns;
    }

    /// <summary>每列 <paramref name="width"/> 字节,由一个或两个 8 字节的数组成;把各线程的加起来.</summary>
    private static (ulong First, ulong Second) Sum(VppStatSegment segment, uint index, uint column, StatDirectoryType type, int width)
    {
        var entry = Resolve(segment, segment.ReadEntry(index), out var linked);
        if (linked != ColumnAll)
            column = linked;

        var threads = entry.Type == type ? segment.Offset(entry.DataPointer) : -1;
        ulong first = 0, second = 0;
        for (uint t = 0, count = threads < 0 ? 0 : segment.VecLength(threads); t < count; t++)
        {
            var counters = segment.Offset(segment.ReadInt64(threads + (long)t * 8));
            if (counters < 0)
                continue;

            var length = segment.VecLength(counters);
            var (from, to) = column == ColumnAll ? (0u, length) : (Math.Min(column, length), Math.Min(column + 1, length));
            for (var c = from; c < to; c++)
            {
                first += segment.ReadUInt64(counters + (long)c * width);
                if (width == 16)
                    second += segment.ReadUInt64(counters + (long)c * width + 8);
            }
        }

        return (first, second);
    }

    /// <summary>顺着符号链接找到真正的那一项.</summary>
    public static StatSegmentEntry Resolve(VppStatSegment segment, StatSegmentEntry entry, out uint column)
    {
        column = ColumnAll;
        while (entry.Type == StatDirectoryType.Symlink)
        {
            if (entry.Index2 != ColumnAll)
                column = entry.Index2;
            entry = segment.ReadEntry(entry.Index1);
        }

        return entry;
    }

    /// <summary>
    /// name vector 里第 <paramref name="position"/> 个名字(<c>/if/names</c> 的下标就是 sw_if_index).
    /// 官方布局(vlib/stats/shared.h 的 <c>uint8_t **string_vector</c>,读法见 vpp-api/client/stat_client.c):
    /// 一个指针向量,每个指针指向一个 u8 向量,里面是带结尾 0 的名字;删掉的接口留下空指针.
    /// </summary>
    public static string? ReadName(VppStatSegment segment, uint index, uint position)
    {
        var entry = Resolve(segment, segment.ReadEntry(index), out _);
        if (entry.Type != StatDirectoryType.NameVector)
            return null;

        var names = segment.Offset(entry.DataPointer);
        if (names < 0 || position >= segment.VecLength(names))
            return null;

        var name = segment.Offset(segment.ReadInt64(names + (long)position * 8));
        if (name < 0)
            return null;

        var bytes = segment.Bytes(name, (int)segment.VecLength(name));
        var end = bytes.IndexOf((byte)0);
        var text = Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
        return text.Length == 0 ? null : text;
    }
}
