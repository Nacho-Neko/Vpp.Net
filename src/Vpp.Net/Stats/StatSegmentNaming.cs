namespace Vpp.Net.Stats;

/// <summary>VPP stat segment 里接口计数器的路径和查找.</summary>
public static class StatSegmentNaming
{
    public const string IfRxPath = "/if/rx";
    public const string IfTxPath = "/if/tx";
    public const string IfNamesPath = "/if/names";

    public static bool IsCounterLike(StatDirectoryType type)
        => type is StatDirectoryType.CounterVectorCombined
            or StatDirectoryType.CounterVectorSimple
            or StatDirectoryType.Symlink;

    public static StatDirectoryItem? FindInterfaceCombinedCounter(
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        string exactPath,
        string suffixFallback)
    {
        if (directory.TryGetValue(exactPath, out var item) && IsCounterLike(item.Type))
            return item;

        foreach (var kv in directory)
        {
            if (kv.Key.EndsWith(suffixFallback, StringComparison.Ordinal) && IsCounterLike(kv.Value.Type))
                return kv.Value;
        }

        return null;
    }

    /// <summary>从 <c>/if/names</c> name vector 读取接口名(列下标 = sw_if_index).</summary>
    public static string? TryReadInterfaceName(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        uint swIfIndex)
        => directory.TryGetValue(IfNamesPath, out var names) ? StatSegmentReaders.ReadName(segment, names.Index, swIfIndex) : null;
}
