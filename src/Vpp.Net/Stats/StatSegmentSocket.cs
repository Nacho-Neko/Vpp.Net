using System.Runtime.InteropServices;
using System.Text;

namespace Vpp.Net.Stats;

/// <summary>
/// 连接 VPP stats Unix seqpacket socket(默认 <c>/run/vpp/stats.sock</c>)并经 <c>SCM_RIGHTS</c> 收取
/// 共享内存 fd(对齐 GoVPP <c>adapter/statsclient</c> 与 VPP stat_client.c).
/// </summary>
public static class StatSegmentSocket
{
    public const string DefaultSocketPath = "/run/vpp/stats.sock";

    private const int CmsgHdrSize = 16;
    private const int CmsgDataOffset = 16;

    public static unsafe (int Fd, long Size) ReceiveSegmentFd(string socketPath = DefaultSocketPath)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("VPP stat segment requires Linux");

        var sock = LibcInterop.Socket(LibcInterop.AF_UNIX, LibcInterop.SOCK_SEQPACKET, 0);
        if (sock < 0)
            throw new VppLibcException("socket(AF_UNIX,SOCK_SEQPACKET)", Marshal.GetLastPInvokeError());

        try
        {
            var addr = default(SockAddrUn);
            addr.SunFamily = LibcInterop.AF_UNIX;
            var pathBytes = Encoding.UTF8.GetBytes(socketPath);
            if (pathBytes.Length >= 108)
                throw new ArgumentException($"socket path too long: {socketPath}");
            for (var i = 0; i < pathBytes.Length; i++)
                addr.SunPath[i] = pathBytes[i];

            var addrLen = (uint)(2 + pathBytes.Length + 1);
            if (LibcInterop.Connect(sock, &addr, addrLen) < 0)
                throw new VppLibcException($"connect({socketPath})", Marshal.GetLastPInvokeError());

            var dataBuf = stackalloc byte[64];
            var iov = new IoVec { Base = (IntPtr)dataBuf, Len = 64 };
            var control = stackalloc byte[24];

            var msg = default(MsgHdr);
            msg.Iov = &iov;
            msg.IovLen = 1;
            msg.Control = (IntPtr)control;
            msg.ControlLen = 24;

            if (LibcInterop.RecvMsg(sock, &msg, 0) < 0)
                throw new VppLibcException("recvmsg(stat segment)", Marshal.GetLastPInvokeError());

            var cmsg = (CmsgHdr*)control;
            if (msg.ControlLen < (nuint)CmsgHdrSize
                || cmsg->Level != LibcInterop.SOL_SOCKET
                || cmsg->Type != LibcInterop.SCM_RIGHTS)
                throw new InvalidOperationException("stat segment: missing SCM_RIGHTS fd in ancillary data");

            var memFd = *(int*)(control + CmsgDataOffset);
            var size = LibcInterop.Lseek(memFd, 0, LibcInterop.SEEK_END);
            if (size < 0)
            {
                LibcInterop.Close(memFd);
                throw new VppLibcException("lseek(SEEK_END)", Marshal.GetLastPInvokeError());
            }

            return (memFd, size);
        }
        finally
        {
            LibcInterop.Close(sock);
        }
    }
}
