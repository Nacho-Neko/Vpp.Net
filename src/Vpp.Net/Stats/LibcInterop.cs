using System.Runtime.InteropServices;

namespace Vpp.Net.Stats;

internal static partial class LibcInterop
{
    internal const string Libc = "libc.so.6";

    public const int AF_UNIX = 1;
    public const int SOCK_SEQPACKET = 5;
    public const int SOL_SOCKET = 1;
    public const int SCM_RIGHTS = 1;
    public const int PROT_READ = 0x1;
    public const int MAP_SHARED = 0x1;
    public const int SEEK_END = 2;

    [LibraryImport(Libc, EntryPoint = "socket", SetLastError = true)]
    public static partial int Socket(int domain, int type, int protocol);

    [LibraryImport(Libc, EntryPoint = "connect", SetLastError = true)]
    public static unsafe partial int Connect(int fd, SockAddrUn* addr, uint addrlen);

    [LibraryImport(Libc, EntryPoint = "recvmsg", SetLastError = true)]
    public static unsafe partial nint RecvMsg(int fd, MsgHdr* msg, int flags);

    [LibraryImport(Libc, EntryPoint = "close", SetLastError = true)]
    public static partial int Close(int fd);

    [LibraryImport(Libc, EntryPoint = "lseek", SetLastError = true)]
    public static partial long Lseek(int fd, long offset, int whence);

    [LibraryImport(Libc, EntryPoint = "mmap", SetLastError = true)]
    public static partial IntPtr Mmap(IntPtr addr, nuint length, int prot, int flags, int fd, long offset);

    [LibraryImport(Libc, EntryPoint = "munmap", SetLastError = true)]
    public static partial int Munmap(IntPtr addr, nuint length);
}

internal sealed class VppLibcException(string operation, int errno)
    : Exception($"{operation} failed: errno={errno}")
{
    public int Errno { get; } = errno;
    public string Operation { get; } = operation;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SockAddrUn
{
    public ushort SunFamily;
    public fixed byte SunPath[108];
}

[StructLayout(LayoutKind.Sequential)]
internal struct IoVec
{
    public IntPtr Base;
    public nuint Len;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct MsgHdr
{
    public IntPtr Name;
    public uint NameLen;
    private uint _pad0;
    public IoVec* Iov;
    public nuint IovLen;
    public IntPtr Control;
    public nuint ControlLen;
    public int Flags;
    private int _pad1;
}

[StructLayout(LayoutKind.Sequential)]
internal struct CmsgHdr
{
    public nuint Len;
    public int Level;
    public int Type;
}
