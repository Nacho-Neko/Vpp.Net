using System.Net;

namespace Vpp.Net.Sdk.Session;

/// <summary>VPP 已终结 TCP 后,Bridge 通知 .NET 的新 Session 元数据.</summary>
public readonly record struct SessionOpenInfo(
    ulong SessionId,
    uint VppSessionHandle,
    IPEndPoint ClientEndPoint,
    IPEndPoint LocalEndPoint,
    IPEndPoint? OriginalDestination,
    SessionOpenFlags Flags);
