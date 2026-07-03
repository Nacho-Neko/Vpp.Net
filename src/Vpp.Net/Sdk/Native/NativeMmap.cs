using System.Runtime.InteropServices;

namespace Vpp.Net.Sdk.Native;

/// <summary>将 memif region fd 映射为进程地址空间;生命周期由调用方管理.</summary>
public static unsafe class NativeMmap
{
    public const int MapShared = 0x01;
    public const int MapPrivate = 0x02;
    public const int ProtRead = 0x1;
    public const int ProtWrite = 0x2;

    public static long AlignMapLength(long length)
        => (long)NativeHeap.AlignUp((nuint)length, NativeHeap.SystemPageSize);

    public static void* MapReadWrite(int fd, long length)
    {
        var mapSize = (nuint)AlignMapLength(length);
        var ptr = mmap(null, mapSize, ProtRead | ProtWrite, MapShared, fd, 0);
        if (ptr == MAP_FAILED)
            throw new IOException($"mmap failed: {Marshal.GetLastWin32Error()}");
        return ptr;
    }

    public static void Unmap(void* ptr, long length)
    {
        if (ptr is null)
            return;
        munmap(ptr, (nuint)AlignMapLength(length));
    }

    public static int CreateAnonymousRegion(long length, bool preferHugePages = false)
    {
        var mapSize = (long)NativeHeap.AlignUp((nuint)length, NativeHeap.SystemPageSize);
        if (preferHugePages && (nuint)mapSize >= NativeHeap.SystemHugePageSize)
            mapSize = (long)NativeHeap.AlignUp((nuint)mapSize, NativeHeap.SystemHugePageSize);

        var fd = memfd_create("vpp.net.sdk", preferHugePages ? MfdHuge : 0u);
        if (fd < 0 && preferHugePages)
            fd = memfd_create("vpp.net.sdk", 0);
        if (fd < 0)
            throw new IOException($"memfd_create failed: {Marshal.GetLastWin32Error()}");
        if (ftruncate(fd, mapSize) != 0)
            throw new IOException($"ftruncate failed: {Marshal.GetLastWin32Error()}");
        return fd;
    }

    private static void* MAP_FAILED => (void*)-1;

    [DllImport("libc", SetLastError = true)]
    private static extern void* mmap(void* addr, nuint length, int prot, int flags, int fd, long offset);

    [DllImport("libc", SetLastError = true)]
    private static extern int munmap(void* addr, nuint length);

    [DllImport("libc", SetLastError = true)]
    private static extern int memfd_create([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);

    [DllImport("libc", SetLastError = true)]
    private static extern int ftruncate(int fd, long length);

    private const uint MfdHuge = 0x0004;
}
