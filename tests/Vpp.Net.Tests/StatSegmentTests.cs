using System.Runtime.InteropServices;
using System.Text;
using Vpp.Net.Stats;

namespace Vpp.Net.Tests;

public sealed class StatSegmentTests
{
    private const long VppBase = 0x1000;

    [Fact]
    public void Directory_builds_name_index_from_fake_segment()
    {
        using var seg = BuildGaugeSegment("test/gauge", 42);
        var index = StatSegmentDirectory.BuildIndex(seg);
        Assert.True(index.ContainsKey("test/gauge"));
        Assert.Equal(StatDirectoryType.Gauge, index["test/gauge"].Type);
    }

    [Fact]
    public void Readers_read_gauge_scalar()
    {
        using var seg = BuildGaugeSegment("test/gauge", 42);
        var index = StatSegmentDirectory.BuildIndex(seg);
        var item = index["test/gauge"];
        var entry = seg.ReadEntryByDirectoryIndex(index, item.Index);
        Assert.Equal(42, StatSegmentReaders.ReadScalar(seg, entry));
    }

    [Fact]
    public void Readers_read_combined_counter_sum()
    {
        using var seg = BuildCombinedCounterSegment("if/rx", packets: 10, bytes: 1000);
        var index = StatSegmentDirectory.BuildIndex(seg);
        var item = index["if/rx"];
        var (packets, bytes) = StatSegmentReaders.ReadCombinedCounterSum(seg, index, item.Index);
        Assert.Equal(10ul, packets);
        Assert.Equal(1000ul, bytes);
    }

    private static VppStatSegment BuildGaugeSegment(string name, ulong value)
    {
        const int dirElem = 0x200;
        var buf = new byte[0x400];
        WriteHeader(buf, dirElemAbs: VppBase + dirElem);
        WriteVecHeader(buf, dirElem - 8, len: 1);
        WriteGaugeEntry(buf, dirElem, name, value);
        return VppStatSegment.AttachFromBuffer(buf);
    }

    private static VppStatSegment BuildCombinedCounterSegment(string name, ulong packets, ulong bytes)
    {
        const int dirElem = 0x200;
        const int threadVec = 0x400;
        const int counterVec = 0x500;

        var buf = new byte[0x800];
        WriteHeader(buf, dirElemAbs: VppBase + dirElem);
        WriteVecHeader(buf, dirElem - 8, len: 1);
        WriteCombinedEntry(buf, dirElem, name, dataAbs: VppBase + threadVec);
        WriteVecHeader(buf, threadVec - 8, len: 1);
        WritePointer(buf, threadVec, VppBase + counterVec);
        WriteVecHeader(buf, counterVec - 8, len: 1);
        WriteVlibCounter(buf, counterVec, packets, bytes);
        return VppStatSegment.AttachFromBuffer(buf);
    }

    private static void WriteHeader(byte[] buf, long dirElemAbs)
    {
        WriteU64(buf, 0, 2);
        WriteU64(buf, 8, (ulong)VppBase);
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
        var bytes = Encoding.UTF8.GetBytes(name);
        Array.Copy(bytes, 0, buf, offset, Math.Min(bytes.Length, 127));
    }

    private static void WriteU32(byte[] buf, int offset, uint v)
        => MemoryMarshal.Write(buf.AsSpan(offset, 4), in v);

    private static void WriteU64(byte[] buf, int offset, ulong v)
        => MemoryMarshal.Write(buf.AsSpan(offset, 8), in v);
}
