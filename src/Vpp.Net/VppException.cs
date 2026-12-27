namespace Vpp.Net;

/// <summary>VPP 不认识这条消息:名字或 CRC 和它运行的版本对不上.</summary>
public sealed class UnknownVppMessageException(string id)
    : Exception($"VPP does not know message {id}; the binding does not match the running VPP version")
{
    public string Id { get; } = id;
}

/// <summary>VPP 拒绝了请求,或回的东西不合定义.</summary>
public sealed class VppApiException(string message, int? retval = null) : Exception(message)
{
    /// <summary>VPP 回的 retval(vnet/error.h 里的负数);不是 VPP 拒绝的就是 null.</summary>
    public int? Retval { get; } = retval;
}

public sealed class VppTimeoutException(string message) : Exception(message);

public sealed class VppTransportException(string message, Exception? inner = null)
    : Exception(message, inner);
