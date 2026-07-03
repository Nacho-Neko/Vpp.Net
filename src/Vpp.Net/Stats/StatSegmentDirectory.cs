using System.Runtime.InteropServices;
using System.Text;

namespace Vpp.Net.Stats;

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

[StructLayout(LayoutKind.Explicit, Size = 144)]
public struct StatSegmentEntry
{
    [FieldOffset(0)] public StatDirectoryType Type;
    [FieldOffset(8)] public uint Index1;
    [FieldOffset(12)] public uint Index2;
    [FieldOffset(8)] public ulong Index;
    [FieldOffset(8)] public ulong Value;
    [FieldOffset(8)] public long DataPointer;
    [FieldOffset(16)] public unsafe fixed byte NameBytes[128];

    public string ReadName()
    {
        unsafe
        {
            fixed (byte* p = NameBytes)
            {
                var len = 0;
                while (len < 128 && p[len] != 0)
                    len++;
                return len == 0 ? string.Empty : Encoding.UTF8.GetString(p, len);
            }
        }
    }
}

public readonly record struct StatDirectoryItem(uint Index, StatDirectoryType Type, string Name);

public static class StatSegmentDirectory
{
    public const int EntrySize = 144;
    public const int VecHeaderSize = 8;

    public static IReadOnlyDictionary<string, StatDirectoryItem> BuildIndex(VppStatSegment segment)
        => segment.OptimisticRead(BuildIndexCore);

    private static Dictionary<string, StatDirectoryItem> BuildIndexCore(VppStatSegment segment)
    {
        var result = new Dictionary<string, StatDirectoryItem>(StringComparer.Ordinal);
        var dirOffset = segment.AdjustPointer(segment.DirectoryVectorRaw);
        if (dirOffset < 0)
            return result;

        var count = segment.ReadVecLengthAtDataOffset(dirOffset);
        for (uint i = 0; i < count; i++)
        {
            var entry = segment.ReadEntryAtDirectoryOffset(dirOffset, i);
            if (entry.Type is StatDirectoryType.Illegal or StatDirectoryType.Empty)
                continue;
            var name = entry.ReadName();
            if (name.Length == 0)
                continue;
            result[name] = new StatDirectoryItem(i, entry.Type, name);
        }
        return result;
    }

    public static IEnumerable<StatDirectoryItem> Match(IReadOnlyDictionary<string, StatDirectoryItem> index, string pattern)
    {
        if (pattern == "*")
        {
            foreach (var kv in index)
                yield return kv.Value;
            yield break;
        }

        var prefix = pattern.EndsWith('*') ? pattern[..^1] : null;
        var suffix = pattern.StartsWith('*') ? pattern[1..] : null;

        foreach (var kv in index)
        {
            var name = kv.Key;
            if (prefix is not null && name.StartsWith(prefix, StringComparison.Ordinal))
                yield return kv.Value;
            else if (suffix is not null && name.EndsWith(suffix, StringComparison.Ordinal))
                yield return kv.Value;
            else if (string.Equals(name, pattern, StringComparison.Ordinal))
                yield return kv.Value;
        }
    }
}
