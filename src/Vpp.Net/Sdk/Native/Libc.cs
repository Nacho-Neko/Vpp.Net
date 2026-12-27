using System.Runtime.InteropServices;

namespace Vpp.Net.Sdk.Native;

/// <summary>用到的 Linux 系统调用,只在这一处声明.结构体按 x86-64 / arm64 的 glibc 布局.</summary>
internal static unsafe partial class Libc
{
    /// <summary>
    /// 写全名:只写 "libc" 的话运行时先找 libc.so,装了 libc6-dev 的机器上那是个链接脚本,打不开.
    /// </summary>
    private const string Name = "libc.so.6";

    public const int ProtRead = 0x1;
    public const int ProtWrite = 0x2;
    public const int MapShared = 0x01;
    public const int MapPrivate = 0x02;
    public const int MapAnonymous = 0x20;
    public const int MapHugetlb = 0x40000;
    public const int SeekEnd = 2;
    public const int ScPageSize = 30;
    public const int EfdNonblock = 0x800;
    public const int EfdCloexec = 0x80000;
    public const int SolSocket = 1;
    public const int ScmRights = 1;

    public static readonly void* MapFailed = (void*)-1;

    [LibraryImport(Name, EntryPoint = "mmap", SetLastError = true)]
    public static partial void* Mmap(void* address, nuint length, int protection, int flags, int fd, long offset);

    [LibraryImport(Name, EntryPoint = "munmap", SetLastError = true)]
    public static partial int Munmap(void* address, nuint length);

    [LibraryImport(Name, EntryPoint = "memfd_create", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int MemfdCreate(string name, uint flags);

    [LibraryImport(Name, EntryPoint = "ftruncate", SetLastError = true)]
    public static partial int Ftruncate(int fd, long length);

    [LibraryImport(Name, EntryPoint = "lseek", SetLastError = true)]
    public static partial long Lseek(int fd, long offset, int whence);

    [LibraryImport(Name, EntryPoint = "eventfd", SetLastError = true)]
    public static partial int Eventfd(uint initialValue, int flags);

    [LibraryImport(Name, EntryPoint = "write", SetLastError = true)]
    public static partial nint Write(int fd, void* buffer, nuint count);

    [LibraryImport(Name, EntryPoint = "close", SetLastError = true)]
    public static partial int Close(int fd);

    [LibraryImport(Name, EntryPoint = "sysconf", SetLastError = true)]
    public static partial nint Sysconf(int name);

    [LibraryImport(Name, EntryPoint = "recvmsg", SetLastError = true)]
    public static partial nint Recvmsg(nint socket, Msghdr* message, int flags);

    [LibraryImport(Name, EntryPoint = "sendmsg", SetLastError = true)]
    public static partial nint Sendmsg(nint socket, Msghdr* message, int flags);

    /// <summary>刚失败的那个调用的 errno.</summary>
    public static IOException Error(string call) => new($"{call} failed: errno {Marshal.GetLastPInvokeError()}");

    [StructLayout(LayoutKind.Sequential)]
    public struct Iovec
    {
        public void* Base;
        public nuint Length;
    }

    /// <summary>struct msghdr;NameLength 是 socklen_t(4 字节),后面按指针对齐补 4 字节.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Msghdr
    {
        public void* Name;
        public uint NameLength;
        public Iovec* Iov;
        public nuint IovLength;
        public void* Control;
        public nuint ControlLength;
        public int Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Cmsghdr
    {
        public nuint Length;
        public int Level;
        public int Type;
    }
}
