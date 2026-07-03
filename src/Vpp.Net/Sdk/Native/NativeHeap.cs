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
    private const int ScPageSize = 30; // _SC_PAGESIZE

    private const int MapPrivate = 0x02;
    private const int MapAnonymous = 0x20;
    private const int MapHugetlb = 0x40000;
    private const int ProtReadWrite = 0x3;

    private static readonly nuint PageSize = DetectPageSize();
    private static readonly nuint HugePageSize = DetectHugePageSize();

    public static nuint SystemPageSize => PageSize;
    public static nuint SystemHugePageSize => HugePageSize;

    public static nuint AlignUp(nuint value, nuint alignment)
    {
        if (alignment == 0)
            throw new ArgumentOutOfRangeException(nameof(alignment));
        var mask = alignment - 1;
        return (value + mask) & ~mask;
    }

    public static unsafe void* Alloc(nuint byteCount)
        => Alloc(byteCount, NativeHeapFlags.None);

    public static unsafe void* Alloc(nuint byteCount, NativeHeapFlags flags)
    {
        if (byteCount == 0)
            throw new ArgumentOutOfRangeException(nameof(byteCount));

        var headerSize = (nuint)sizeof(BlockHeader);
        var userOffset = AlignUp(headerSize, PageSize);
        var minMapSize = AlignUp(userOffset + byteCount, PageSize);
        var basePtr = MmapAnonymousRegion(minMapSize, tryHugePages: (flags & NativeHeapFlags.PreferHugePages) != 0, out var mappedSize);
        var header = (BlockHeader*)basePtr;
        header->MapBase = basePtr;
        header->MappedSize = mappedSize;
        header->UserSize = byteCount;

        var userPtr = (byte*)basePtr + userOffset;
        NativeMemory.Clear(userPtr, byteCount);
        return userPtr;
    }

    public static unsafe void Free(void* userPtr)
    {
        if (userPtr is null)
            return;

        var header = GetHeader(userPtr);
        if (munmap(header->MapBase, header->MappedSize) != 0)
            throw new IOException($"munmap failed: {Marshal.GetLastWin32Error()}");
    }

    public static unsafe ReadOnlySpan<byte> AsSpan(void* basePtr, int length)
        => new(basePtr, length);

    public static unsafe Span<byte> AsWritableSpan(void* basePtr, int length)
        => new(basePtr, length);

    /// <summary>校验指针是否为 <see cref="Alloc"/> 返回的页对齐用户区.</summary>
    public static unsafe bool IsPageAligned(void* userPtr)
        => userPtr != null && ((nuint)userPtr & (PageSize - 1)) == 0;

    private static BlockHeader* GetHeader(void* userPtr)
    {
        var userOffset = AlignUp((nuint)sizeof(BlockHeader), PageSize);
        return (BlockHeader*)((byte*)userPtr - userOffset);
    }

    private static void* MmapAnonymousRegion(nuint minSize, bool tryHugePages, out nuint mappedSize)
    {
        if (tryHugePages && minSize >= HugePageSize)
        {
            var hugeSize = AlignUp(minSize, HugePageSize);
            var hugePtr = mmap(null, hugeSize, ProtReadWrite, MapPrivate | MapAnonymous | MapHugetlb, -1, 0);
            if (hugePtr != MAP_FAILED)
            {
                mappedSize = hugeSize;
                return hugePtr;
            }
        }

        mappedSize = AlignUp(minSize, PageSize);
        var ptr = mmap(null, mappedSize, ProtReadWrite, MapPrivate | MapAnonymous, -1, 0);
        if (ptr == MAP_FAILED)
            throw new IOException($"mmap failed: {Marshal.GetLastWin32Error()}");
        return ptr;
    }

    private static nuint DetectPageSize()
    {
        var size = sysconf(ScPageSize);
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
        public nuint UserSize;
    }

    private static void* MAP_FAILED => (void*)-1;

    [DllImport("libc", SetLastError = true)]
    private static extern void* mmap(void* addr, nuint length, int prot, int flags, int fd, long offset);

    [DllImport("libc", SetLastError = true)]
    private static extern int munmap(void* addr, nuint length);

    [DllImport("libc", SetLastError = true)]
    private static extern nint sysconf(int name);
}
