namespace Vpp.Net.Stats;

/// <summary>VPP stat segment 路径约定与目录查找(规则/接口).</summary>
public static class StatSegmentNaming
{
    public const string IfRxPath = "/if/rx";
    public const string IfTxPath = "/if/tx";
    public const string IfNamesPath = "/if/names";

    public static string OverlayRuleId(uint vni, string vpcName)
        => $"overlay-{vni}-{vpcName}";

    public static string RuleStatName(string ruleId)
        => $"classify/filter-rule/{ruleId}";

    public static string RuleStatName(uint vni, string vpcName)
        => RuleStatName(OverlayRuleId(vni, vpcName));

    /// <summary>按约定名或目录模糊匹配解析规则 counter.</summary>
    public static bool TryFindRuleStat(
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        string ruleId,
        out StatDirectoryItem item)
    {
        var exact = RuleStatName(ruleId);
        if (directory.TryGetValue(exact, out item))
            return IsCounterLike(item.Type);

        foreach (var kv in directory)
        {
            if (!IsCounterLike(kv.Value.Type))
                continue;
            if (kv.Key.Contains(ruleId, StringComparison.Ordinal)
                && kv.Key.Contains("classify", StringComparison.OrdinalIgnoreCase))
            {
                item = kv.Value;
                return true;
            }
        }

        item = default;
        return false;
    }

    public static bool TryFindRuleStatByPath(
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        string statPath,
        out StatDirectoryItem item)
    {
        if (directory.TryGetValue(statPath, out item))
            return IsCounterLike(item.Type);
        item = default;
        return false;
    }

    public static bool IsValidCombinedCounter(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        StatDirectoryItem item)
    {
        var entry = segment.ReadEntryByDirectoryIndex(directory, item.Index);
        entry = StatSegmentReaders.ResolveSymlinkEntry(segment, directory, entry);
        return entry.Type == StatDirectoryType.CounterVectorCombined;
    }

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
    {
        if (!directory.TryGetValue(IfNamesPath, out var namesItem))
            return null;
        return StatSegmentReaders.ReadNameVectorEntry(segment, directory, namesItem, swIfIndex);
    }
}
