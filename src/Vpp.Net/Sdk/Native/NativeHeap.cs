using System.Runtime.InteropServices;

namespace Vpp.Net.Sdk.Native;

[Flags]
public enum NativeHeapFlags
{
    None = 0,
    /// <summary>映射尺寸 ≥ 大页时尝试 MAP_HUGETLB;失败则回退普通页.</summary>
    PreferHugePages = 1 << 0,
}

/// <summary>非 GC 堆分配(mmap 匿名映射,页对齐;可选大页).</summary>
public static unsafe class NativeHeap
{
    private const int ProtReadWrite = Libc.ProtRead | Libc.ProtWrite;

    public static nuint SystemPageSize { get; } = DetectPageSize();

    public static nuint SystemHugePageSize { get; } = DetectHugePageSize();

    public static nuint AlignUp(nuint value, nuint alignment)
    {
        if (alignment == 0)
            throw new ArgumentOutOfRangeException(nameof(alignment));
        var mask = alignment - 1;
        return (value + mask) & ~mask;
    }

    /// <summary>映射一块清零的内存,返回的地址是页对齐的;用完交给 <see cref="Free"/>.</summary>
    public static void* Alloc(nuint byteCount, NativeHeapFlags flags = NativeHeapFlags.None)
    {
        if (byteCount == 0)
            throw new ArgumentOutOfRangeException(nameof(byteCount));

        var headerSize = (nuint)sizeof(BlockHeader);
        var userOffset = AlignUp(headerSize, SystemPageSize);
        var minMapSize = AlignUp(userOffset + byteCount, SystemPageSize);
        var basePtr = MmapAnonymousRegion(minMapSize, tryHugePages: (flags & NativeHeapFlags.PreferHugePages) != 0, out var mappedSize);
        var header = (BlockHeader*)basePtr;
        header->MapBase = basePtr;
        header->MappedSize = mappedSize;

        var userPtr = (byte*)basePtr + userOffset;
        NativeMemory.Clear(userPtr, byteCount);
        return userPtr;
    }

    public static void Free(void* userPtr)
    {
        if (userPtr is null)
            return;

        // 块头在用户区前面那一页的开头.
        var header = (BlockHeader*)((byte*)userPtr - AlignUp((nuint)sizeof(BlockHeader), SystemPageSize));
        if (Libc.Munmap(header->MapBase, header->MappedSize) != 0)
            throw Libc.Error("munmap");
    }

    private static void* MmapAnonymousRegion(nuint minSize, bool tryHugePages, out nuint mappedSize)
    {
        if (tryHugePages && minSize >= SystemHugePageSize)
        {
            var hugeSize = AlignUp(minSize, SystemHugePageSize);
            var hugePtr = Libc.Mmap(null, hugeSize, ProtReadWrite, Libc.MapPrivate | Libc.MapAnonymous | Libc.MapHugetlb, -1, 0);
            if (hugePtr != Libc.MapFailed)
            {
                mappedSize = hugeSize;
                return hugePtr;
            }
        }

        mappedSize = AlignUp(minSize, SystemPageSize);
        var ptr = Libc.Mmap(null, mappedSize, ProtReadWrite, Libc.MapPrivate | Libc.MapAnonymous, -1, 0);
        return ptr == Libc.MapFailed ? throw Libc.Error("mmap") : ptr;
    }

    private static nuint DetectPageSize()
    {
        var size = Libc.Sysconf(Libc.ScPageSize);
        if (size <= 0)
            return 4096;
        return (nuint)size;
    }

    /// <summary>glibc 无大页 sysconf;从 /proc/meminfo 的 Hugepagesize 读取,失败回退 2MiB.</summary>
    private static nuint DetectHugePageSize()
    {
        const nuint fallback = 2 * 1024 * 1024;
        try
        {
            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                if (!line.StartsWith("Hugepagesize:", StringComparison.Ordinal))
                    continue;
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 3 && ulong.TryParse(parts[1], out var kb)
                    && string.Equals(parts[2], "kB", StringComparison.OrdinalIgnoreCase))
                {
                    var value = (nuint)(kb * 1024);
                    if (IsPowerOfTwo(value) && value <= 1024 * 1024 * 1024)
                        return value;
                }
                break;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return fallback;
    }

    private static bool IsPowerOfTwo(nuint value)
        => value != 0 && (value & (value - 1)) == 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct BlockHeader
    {
        public void* MapBase;
        public nuint MappedSize;
    }
}
