namespace Vpp.Net.Sdk.Native;

/// <summary>进程间共享的内存:memfd 建一块,映射进来;fd 传给对端(见 <see cref="UnixScmRights"/>),对端映射的是同一块.</summary>
public static unsafe class NativeMmap
{
    /// <summary>向上取到整页.</summary>
    public static long AlignMapLength(long length)
        => (long)NativeHeap.AlignUp((nuint)length, NativeHeap.SystemPageSize);

    /// <summary>建一块 <paramref name="length"/> 字节(取整页)的匿名共享内存,返回它的 fd.</summary>
    public static int CreateAnonymousRegion(long length)
    {
        var fd = Libc.MemfdCreate("vpp.net.sdk", 0);
        if (fd < 0)
            throw Libc.Error("memfd_create");
        if (Libc.Ftruncate(fd, AlignMapLength(length)) != 0)
        {
            var error = Libc.Error("ftruncate");
            Libc.Close(fd);
            throw error;
        }

        return fd;
    }

    public static void* MapReadWrite(int fd, long length)
    {
        var address = Libc.Mmap(null, (nuint)AlignMapLength(length), Libc.ProtRead | Libc.ProtWrite, Libc.MapShared, fd, 0);
        return address == Libc.MapFailed ? throw Libc.Error("mmap") : address;
    }

    public static void Unmap(void* address, long length)
    {
        if (address is not null)
            Libc.Munmap(address, (nuint)AlignMapLength(length));
    }
}
