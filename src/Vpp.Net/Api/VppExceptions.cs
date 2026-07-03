namespace Vpp.Net.Api;

public sealed class UnknownVppMessageException(string messageName, string crc)
    : Exception($"unknown VPP message: {messageName}_{crc}")
{
    public string MessageName { get; } = messageName;
    public string CrcString { get; } = crc;
}

public sealed class VppApiException : Exception
{
    public VppApiException(string message) : base(message) { }
    public VppApiException(string message, Exception inner) : base(message, inner) { }

    public int? Retval { get; init; }
}

public sealed class VppTimeoutException(string message) : Exception(message);

public sealed class VppTransportException(string message, Exception? inner = null)
    : Exception(message, inner);
