using System.Runtime.InteropServices;
using System.Text;

namespace Vpp.Net.Stats;

/// <summary>stat_directory_type_t(vlib/stats/shared.h).</summary>
public enum StatDirectoryType : uint
{
    Illegal = 0,
    ScalarIndex = 1,
    CounterVectorSimple = 2,
    CounterVectorCombined = 3,
    NameVector = 4,
    Empty = 5,
    Symlink = 6,
    HistogramLog2 = 7,
    RingBuffer = 8,
    Gauge = 9,
}

/// <summary>
/// vlib_stats_entry_t(vlib/stats/shared.h),144 字节:type 4 字节,补 4,一个 8 字节的联合体,name 128 字节.
/// 联合体是哪一个成员看 <see cref="Type"/>.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 144)]
public struct StatSegmentEntry
{
    [FieldOffset(0)] public StatDirectoryType Type;

    /// <summary>符号链接:指向目录的第几项.</summary>
    [FieldOffset(8)] public uint Index1;

    /// <summary>符号链接:只取那一项的第几列;~0 是全部.</summary>
    [FieldOffset(12)] public uint Index2;

    /// <summary>标量和 gauge 的值.</summary>
    [FieldOffset(8)] public ulong Value;

    /// <summary>计数器和名字向量:数据在 VPP 进程里的地址.</summary>
    [FieldOffset(8)] public long DataPointer;

    [FieldOffset(16)] private unsafe fixed byte _name[128];

    public readonly unsafe string Name
    {
        get
        {
            fixed (byte* name = _name)
            {
                var bytes = new ReadOnlySpan<byte>(name, 128);
                var end = bytes.IndexOf((byte)0);
                return Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
            }
        }
    }
}

public readonly record struct StatDirectoryItem(uint Index, StatDirectoryType Type, string Name);

public static class StatSegmentDirectory
{
    /// <summary>名字 → 目录项.<see cref="VppStatSegment.Epoch"/> 变了要重建.</summary>
    public static IReadOnlyDictionary<string, StatDirectoryItem> BuildIndex(VppStatSegment segment)
        => segment.OptimisticRead(static segment =>
        {
            var index = new Dictionary<string, StatDirectoryItem>(StringComparer.Ordinal);
            for (uint i = 0, count = segment.EntryCount; i < count; i++)
            {
                var entry = segment.ReadEntry(i);
                if (entry.Type is not (StatDirectoryType.Illegal or StatDirectoryType.Empty) && entry.Name is { Length: > 0 } name)
                    index[name] = new StatDirectoryItem(i, entry.Type, name);
            }

            return index;
        });
}
