using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Vpp.Net.Sdk.Native;

/// <summary>Unix domain SCM_RIGHTS fd 传递(Linux).</summary>
internal static unsafe class UnixScmRights
{
    private const int CmsgSpace = 24;

    public static unsafe int ReceiveSocketHandle(Socket socket, Span<byte> messageBuffer)
    {
        fixed (byte* buf = messageBuffer)
        {
            var iov = new Iovec { Base = buf, Length = (nuint)messageBuffer.Length };
            var cmsg = stackalloc byte[CmsgSpace];
            var msgh = new Msghdr
            {
                Name = null,
                NameLen = 0,
                Iov = &iov,
                IovLen = 1,
                Control = cmsg,
                ControlLen = CmsgSpace,
            };

            var read = recvmsg(socket.Handle, &msgh, 0);
            if (read < 0)
                throw new IOException($"recvmsg failed: {Marshal.GetLastWin32Error()}");

            return ParseFdFromControl(cmsg, msgh.ControlLen);
        }
    }

    public static unsafe void SendSocketHandle(Socket socket, ReadOnlySpan<byte> message, int fd)
    {
        fixed (byte* buf = message)
        {
            var iov = new Iovec { Base = buf, Length = (nuint)message.Length };
            var cmsg = stackalloc byte[CmsgSpace];
            BuildFdControl(cmsg, fd);
            var msgh = new Msghdr
            {
                Name = null,
                NameLen = 0,
                Iov = &iov,
                IovLen = 1,
                Control = cmsg,
                ControlLen = CmsgSpace,
            };

            if (sendmsg(socket.Handle, &msgh, 0) < 0)
                throw new IOException($"sendmsg failed: {Marshal.GetLastWin32Error()}");
        }
    }

    private static unsafe int ParseFdFromControl(byte* control, nuint controlLen)
    {
        var cmsg = (Cmsghdr*)control;
        if (controlLen < (nuint)sizeof(Cmsghdr) || cmsg->Level != SOL_SOCKET || cmsg->Type != SCM_RIGHTS)
            return -1;
        return *(int*)CmsgData(cmsg);
    }

    private static unsafe void BuildFdControl(byte* control, int fd)
    {
        var cmsg = (Cmsghdr*)control;
        cmsg->Length = CmsgLen((nuint)sizeof(int));
        cmsg->Level = SOL_SOCKET;
        cmsg->Type = SCM_RIGHTS;
        *(int*)CmsgData(cmsg) = fd;
    }

    private static unsafe byte* CmsgData(Cmsghdr* cmsg)
        => (byte*)cmsg + CmsgAlign((nuint)sizeof(Cmsghdr));

    private static nuint CmsgLen(nuint payload)
        => CmsgAlign((nuint)sizeof(Cmsghdr)) + payload;

    private static nuint CmsgAlign(nuint length)
        => (length + (nuint)(sizeof(nuint)) - 1) & ~((nuint)(sizeof(nuint)) - 1);

    private const int SOL_SOCKET = 1;
    private const int SCM_RIGHTS = 0x01;

    [DllImport("libc", SetLastError = true)]
    private static unsafe extern nint recvmsg(nint socket, Msghdr* message, int flags);

    [DllImport("libc", SetLastError = true)]
    private static unsafe extern nint sendmsg(nint socket, Msghdr* message, int flags);

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Iovec
    {
        public byte* Base;
        public nuint Length;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Msghdr
    {
        public void* Name;
        public nuint NameLen;
        public Iovec* Iov;
        public nuint IovLen;
        public byte* Control;
        public nuint ControlLen;
        public int Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Cmsghdr
    {
        public nuint Length;
        public int Level;
        public int Type;
    }
}
