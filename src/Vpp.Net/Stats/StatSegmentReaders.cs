namespace Vpp.Net.Stats;

public static class StatSegmentReaders
{
    public const uint ColumnAll = uint.MaxValue;

    public static double ReadScalar(VppStatSegment segment, StatSegmentEntry entry)
        => entry.Value;

    public static (ulong Packets, ulong Bytes) ReadCombinedCounterSum(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        uint directoryIndex,
        uint columnIndex = ColumnAll)
    {
        var entry = segment.ReadEntryByDirectoryIndex(directory, directoryIndex);
        return ReadCombinedCounterSum(segment, directory, entry, columnIndex);
    }

    public static (ulong Packets, ulong Bytes) ReadCombinedCounterSum(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        StatSegmentEntry entry,
        uint columnIndex = ColumnAll)
    {
        ResolveSymlink(segment, directory, ref entry, ref columnIndex);

        if (entry.Type != StatDirectoryType.CounterVectorCombined)
            return (0, 0);

        var dataOff = segment.AdjustPointer(entry.DataPointer);
        if (dataOff < 0)
            return (0, 0);

        var threadCount = segment.ReadVecLengthAtDataOffset(dataOff);
        ulong packets = 0, bytes = 0;

        for (uint t = 0; t < threadCount; t++)
        {
            var perThreadPtr = segment.ReadPointerAtOffset(dataOff + (long)t * 8);
            var perThreadOff = segment.AdjustPointer(perThreadPtr);
            if (perThreadOff < 0)
                continue;

            var colCount = segment.ReadVecLengthAtDataOffset(perThreadOff);
            if (columnIndex != ColumnAll)
            {
                if (columnIndex >= colCount)
                    continue;
                var (p, b) = segment.ReadVlibCounterAt(perThreadOff, columnIndex);
                packets += p;
                bytes += b;
            }
            else
            {
                for (uint c = 0; c < colCount; c++)
                {
                    var (p, b) = segment.ReadVlibCounterAt(perThreadOff, c);
                    packets += p;
                    bytes += b;
                }
            }
        }

        return (packets, bytes);
    }

    public static ulong ReadSimpleCounterSum(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        uint directoryIndex,
        uint columnIndex = ColumnAll)
    {
        var entry = segment.ReadEntryByDirectoryIndex(directory, directoryIndex);
        ResolveSymlink(segment, directory, ref entry, ref columnIndex);

        if (entry.Type != StatDirectoryType.CounterVectorSimple)
            return 0;

        var dataOff = segment.AdjustPointer(entry.DataPointer);
        if (dataOff < 0)
            return 0;

        var threadCount = segment.ReadVecLengthAtDataOffset(dataOff);
        ulong sum = 0;

        for (uint t = 0; t < threadCount; t++)
        {
            var perThreadPtr = segment.ReadPointerAtOffset(dataOff + (long)t * 8);
            var perThreadOff = segment.AdjustPointer(perThreadPtr);
            if (perThreadOff < 0)
                continue;

            var colCount = segment.ReadVecLengthAtDataOffset(perThreadOff);
            if (columnIndex != ColumnAll)
            {
                if (columnIndex < colCount)
                    sum += (ulong)segment.ReadUInt64AtOffset(perThreadOff + (long)columnIndex * 8);
            }
            else
            {
                for (uint c = 0; c < colCount; c++)
                    sum += (ulong)segment.ReadUInt64AtOffset(perThreadOff + (long)c * 8);
            }
        }

        return sum;
    }

    public static StatSegmentEntry ResolveSymlinkEntry(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        StatSegmentEntry entry)
    {
        var columnIndex = ColumnAll;
        ResolveSymlink(segment, directory, ref entry, ref columnIndex);
        return entry;
    }

    /// <summary>读取 name vector 中 sw_if_index 对应的接口名.</summary>
    public static string? ReadNameVectorEntry(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        StatDirectoryItem item,
        uint swIfIndex)
    {
        var entry = segment.ReadEntryByDirectoryIndex(directory, item.Index);
        entry = ResolveSymlinkEntry(segment, directory, entry);
        if (entry.Type != StatDirectoryType.NameVector)
            return null;

        var dataOff = segment.AdjustPointer(entry.DataPointer);
        if (dataOff < 0)
            return null;

        const int nameBytes = 64;
        var off = dataOff + (long)swIfIndex * nameBytes;
        if ((nuint)(off + nameBytes) > segment.MappedLength)
            return null;

        var bytes = segment.ReadFixedBytesAtOffset(off, nameBytes);
        var nul = Array.IndexOf(bytes, (byte)0);
        var span = nul >= 0 ? bytes.AsSpan(0, nul) : bytes;
        if (span.Length == 0)
            return null;
        return System.Text.Encoding.UTF8.GetString(span);
    }

    private static StatSegmentEntry ResolveSymlink(
        VppStatSegment segment,
        IReadOnlyDictionary<string, StatDirectoryItem> directory,
        ref StatSegmentEntry entry,
        ref uint columnIndex)
    {
        while (entry.Type == StatDirectoryType.Symlink)
        {
            if (entry.Index2 != ColumnAll)
                columnIndex = entry.Index2;
            entry = segment.ReadEntryByDirectoryIndex(directory, entry.Index1);
        }
        return entry;
    }
}
