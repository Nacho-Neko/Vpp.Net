using Vpp.Net.Stats;

namespace Vpp.Net.Tests;

public sealed class StatSegmentNamingTests
{
    [Fact]
    public void RuleStatName_uses_classify_path()
    {
        var ruleId = StatSegmentNaming.OverlayRuleId(100, "vpc-a");
        Assert.Equal("classify/filter-rule/overlay-100-vpc-a", StatSegmentNaming.RuleStatName(ruleId));
    }

    [Fact]
    public void TryFindRuleStat_matches_exact_directory_name()
    {
        using var seg = BuildSegmentWithRuleStat("classify/filter-rule/rule-1");
        var dir = StatSegmentDirectory.BuildIndex(seg);
        Assert.True(StatSegmentNaming.TryFindRuleStat(dir, "rule-1", out var item));
        Assert.Equal("classify/filter-rule/rule-1", item.Name);
        Assert.True(StatSegmentNaming.IsValidCombinedCounter(seg, dir, item));
    }

    [Fact]
    public void Prune_removes_missing_rule_stat()
    {
        using var seg = BuildGaugeSegment("other/stat", 1);
        var dir = StatSegmentDirectory.BuildIndex(seg);
        Assert.False(StatSegmentNaming.TryFindRuleStat(dir, "gone", out _));
    }

    private static VppStatSegment BuildSegmentWithRuleStat(string name)
    {
        const long vppBase = 0x1000;
        const int dirElem = 0x200;
        const int threadVec = 0x400;
        const int counterVec = 0x500;
        var buf = new byte[0x800];
        WriteHeader(buf, vppBase + dirElem, vppBase);
        WriteVecHeader(buf, dirElem - 8, 2);
        WriteCombinedEntry(buf, dirElem, StatSegmentNaming.IfRxPath, vppBase + threadVec);
        WriteCombinedEntry(buf, dirElem + 144, name, vppBase + counterVec);
        WriteVecHeader(buf, threadVec - 8, 1);
        WritePointer(buf, threadVec, vppBase + counterVec);
        WriteVecHeader(buf, counterVec - 8, 1);
        WriteVlibCounter(buf, counterVec, 3, 30);
        return VppStatSegment.AttachFromBuffer(buf);
    }

    private static VppStatSegment BuildGaugeSegment(string name, ulong value)
    {
        const long vppBase = 0x1000;
        const int dirElem = 0x200;
        var buf = new byte[0x400];
        WriteHeader(buf, vppBase + dirElem, vppBase);
        WriteVecHeader(buf, dirElem - 8, 1);
        WriteGaugeEntry(buf, dirElem, name, value);
        return VppStatSegment.AttachFromBuffer(buf);
    }

    private static void WriteHeader(byte[] buf, long dirElemAbs, long vppBase)
    {
        WriteU64(buf, 0, 2);
        WriteU64(buf, 8, (ulong)vppBase);
        WriteU64(buf, 16, 1);
        WriteU64(buf, 24, 0);
        WriteU64(buf, 32, (ulong)dirElemAbs);
    }

    private static void WriteVecHeader(byte[] buf, int offset, uint len)
        => WriteU32(buf, offset, len);

    private static void WriteGaugeEntry(byte[] buf, int offset, string name, ulong value)
    {
        WriteU32(buf, offset, (uint)StatDirectoryType.Gauge);
        WriteU64(buf, offset + 8, value);
        WriteName(buf, offset + 16, name);
    }

    private static void WriteCombinedEntry(byte[] buf, int offset, string name, long dataAbs)
    {
        WriteU32(buf, offset, (uint)StatDirectoryType.CounterVectorCombined);
        WriteU64(buf, offset + 8, (ulong)dataAbs);
        WriteName(buf, offset + 16, name);
    }

    private static void WritePointer(byte[] buf, int offset, long absPtr)
        => WriteU64(buf, offset, (ulong)absPtr);

    private static void WriteVlibCounter(byte[] buf, int offset, ulong packets, ulong bytes)
    {
        WriteU64(buf, offset, packets);
        WriteU64(buf, offset + 8, bytes);
    }

    private static void WriteName(byte[] buf, int offset, string name)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(name);
        Array.Copy(bytes, 0, buf, offset, Math.Min(bytes.Length, 127));
    }

    private static void WriteU32(byte[] buf, int offset, uint v)
        => System.Runtime.InteropServices.MemoryMarshal.Write(buf.AsSpan(offset, 4), in v);

    private static void WriteU64(byte[] buf, int offset, ulong v)
        => System.Runtime.InteropServices.MemoryMarshal.Write(buf.AsSpan(offset, 8), in v);
}
