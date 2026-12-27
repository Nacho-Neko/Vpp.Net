using System.Net.Sockets;

namespace Vpp.Net.Sdk.Native;

/// <summary>unix socket 上随一条消息传一个文件描述符(SCM_RIGHTS).</summary>
internal static unsafe class UnixScmRights
{
    /// <summary>CMSG_SPACE(sizeof(int)):16 字节的 cmsghdr 加一个 int,按 8 对齐.</summary>
    private const int ControlBytes = 24;

    /// <summary>收一条消息;带了 fd 就返回它(归调用方关),没带返回 -1.</summary>
    public static int Receive(Socket socket, Span<byte> message)
    {
        fixed (byte* data = message)
        {
            var control = stackalloc byte[ControlBytes];
            var iov = new Libc.Iovec { Base = data, Length = (nuint)message.Length };
            var header = new Libc.Msghdr { Iov = &iov, IovLength = 1, Control = control, ControlLength = ControlBytes };
            if (Libc.Recvmsg(socket.Handle, &header, 0) < 0)
                throw Libc.Error("recvmsg");

            var cmsg = (Libc.Cmsghdr*)control;
            return header.ControlLength >= (nuint)sizeof(Libc.Cmsghdr) && cmsg->Level == Libc.SolSocket && cmsg->Type == Libc.ScmRights
                ? *(int*)(control + sizeof(Libc.Cmsghdr))
                : -1;
        }
    }

    public static void Send(Socket socket, ReadOnlySpan<byte> message, int fd)
    {
        fixed (byte* data = message)
        {
            var control = stackalloc byte[ControlBytes];
            new Span<byte>(control, ControlBytes).Clear();
            var cmsg = (Libc.Cmsghdr*)control;
            cmsg->Length = (nuint)(sizeof(Libc.Cmsghdr) + sizeof(int));
            cmsg->Level = Libc.SolSocket;
            cmsg->Type = Libc.ScmRights;
            *(int*)(control + sizeof(Libc.Cmsghdr)) = fd;

            var iov = new Libc.Iovec { Base = data, Length = (nuint)message.Length };
            var header = new Libc.Msghdr { Iov = &iov, IovLength = 1, Control = control, ControlLength = ControlBytes };
            if (Libc.Sendmsg(socket.Handle, &header, 0) < 0)
                throw Libc.Error("sendmsg");
        }
    }
}
