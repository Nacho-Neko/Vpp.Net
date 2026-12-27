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
        Assert.Equal(42ul, seg.ReadEntry(index["test/gauge"].Index).Value);
    }

    [Fact]
    public void Readers_read_combined_counter_sum()
    {
        using var seg = BuildCombinedCounterSegment("if/rx", packets: 10, bytes: 1000);
        var index = StatSegmentDirectory.BuildIndex(seg);
        var item = index["if/rx"];
        var (packets, bytes) = StatSegmentReaders.ReadCombinedCounterSum(seg, item.Index);
        Assert.Equal(10ul, packets);
        Assert.Equal(1000ul, bytes);
    }

    [Fact]
    public void Counter_columns_are_summed_across_threads_and_a_symlink_picks_one_column()
    {
        // 两个线程,各 3 列;第二项是指向第一项第 1 列的符号链接(VPP 里 /interfaces/<名字>/rx 就是这样).
        const int dirElem = 0x200;
        const int threads = 0x400;
        var buf = new byte[0x800];
        WriteHeader(buf, dirElemAbs: VppBase + dirElem);
        WriteVecHeader(buf, dirElem - 8, len: 2);
        WriteCombinedEntry(buf, dirElem, "/if/rx", dataAbs: VppBase + threads);
        WriteU32(buf, dirElem + 144, (uint)StatDirectoryType.Symlink);
        WriteU32(buf, dirElem + 144 + 8, 0);
        WriteU32(buf, dirElem + 144 + 12, 1);
        WriteName(buf, dirElem + 144 + 16, "/interfaces/tap0/rx");
        WriteVecHeader(buf, threads - 8, len: 2);
        foreach (var (thread, at) in new[] { (0, 0x500), (1, 0x600) })
        {
            WritePointer(buf, threads + thread * 8, VppBase + at);
            WriteVecHeader(buf, at - 8, len: 3);
            for (var column = 0; column < 3; column++)
                WriteVlibCounter(buf, at + column * 16, packets: (ulong)(10 * (thread + 1) + column), bytes: (ulong)(100 * (column + 1)));
        }

        using var seg = VppStatSegment.AttachFromBuffer(buf);
        var directory = StatSegmentDirectory.BuildIndex(seg);
        var rx = directory["/if/rx"].Index;
        Assert.Equal(3u, StatSegmentReaders.ColumnCount(seg, rx));
        Assert.Equal((10ul + 20 + 11 + 21 + 12 + 22, 2ul * (100 + 200 + 300)), StatSegmentReaders.ReadCombinedCounterSum(seg, rx));
        Assert.Equal((11ul + 21, 400ul), StatSegmentReaders.ReadCombinedCounterSum(seg, rx, column: 1));
        Assert.Equal((0ul, 0ul), StatSegmentReaders.ReadCombinedCounterSum(seg, rx, column: 3));
        Assert.Equal((11ul + 21, 400ul), StatSegmentReaders.ReadCombinedCounterSum(seg, directory["/interfaces/tap0/rx"].Index));
        Assert.Equal(0ul, StatSegmentReaders.ReadSimpleCounterSum(seg, rx));
    }

    [Fact]
    public void Name_vector_is_a_vector_of_pointers_to_strings()
    {
        // 和 VPP 一样的布局:/if/names → u8 ** → 每个接口一个带结尾 0 的 u8 向量;1 号接口删掉了,留下空指针.
        const int dirElem = 0x200;
        const int pointers = 0x400;
        var buf = new byte[0x800];
        WriteHeader(buf, dirElemAbs: VppBase + dirElem);
        WriteVecHeader(buf, dirElem - 8, len: 1);
        WriteU32(buf, dirElem, (uint)StatDirectoryType.NameVector);
        WriteU64(buf, dirElem + 8, VppBase + pointers);
        WriteName(buf, dirElem + 16, "/if/names");
        WriteVecHeader(buf, pointers - 8, len: 3);
        foreach (var (index, at, name) in new[] { (0, 0x500, "local0"), (2, 0x600, "GigabitEthernet0/8/0") })
        {
            WritePointer(buf, pointers + index * 8, VppBase + at);
            WriteVecHeader(buf, at - 8, len: (uint)name.Length + 1);
            WriteName(buf, at, name);
        }

        using var seg = VppStatSegment.AttachFromBuffer(buf);
        var directory = StatSegmentDirectory.BuildIndex(seg);
        Assert.Equal("local0", StatSegmentNaming.TryReadInterfaceName(seg, directory, 0));
        Assert.Null(StatSegmentNaming.TryReadInterfaceName(seg, directory, 1));
        Assert.Equal("GigabitEthernet0/8/0", StatSegmentNaming.TryReadInterfaceName(seg, directory, 2));
        Assert.Null(StatSegmentNaming.TryReadInterfaceName(seg, directory, 3));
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
