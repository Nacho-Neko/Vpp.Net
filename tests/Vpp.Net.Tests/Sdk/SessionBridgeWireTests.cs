using System.Net;
using Vpp.Net.Sdk.Session;

namespace Vpp.Net.Tests.Sdk;

public sealed class SessionBridgeWireTests
{
    [Fact]
    public void SessionOpened_roundtrip_preserves_endpoints()
    {
        var info = new SessionOpenInfo(
            SessionId: 42,
            VppSessionHandle: 7,
            ClientEndPoint: new IPEndPoint(IPAddress.Parse("10.0.0.5"), 54321),
            LocalEndPoint: new IPEndPoint(IPAddress.Parse("10.0.0.254"), 10808),
            OriginalDestination: new IPEndPoint(IPAddress.Parse("8.8.8.8"), 443),
            Flags: SessionOpenFlags.HasOriginalDst);

        var frame = SessionBridgeWire.EncodeSessionOpened(info);
        Assert.True(SessionBridgeWire.TryReadHeader(frame.AsSpan(), out var type, out var len, out _));
        Assert.Equal(SessionBridgeMessageType.SessionOpened, type);
        Assert.Equal(len, 38);

        var decoded = SessionBridgeWire.DecodeSessionOpened(frame.AsSpan(SessionBridgeConstants.HeaderBytes));
        Assert.Equal(info, decoded);
    }

    [Fact]
    public void SessionData_roundtrip_preserves_payload()
    {
        ReadOnlySpan<byte> payload = "hello-tcp-payload"u8;
        var frame = SessionBridgeWire.EncodeWrite(99, payload);
        var body = frame.AsSpan(SessionBridgeConstants.HeaderBytes);
        SessionBridgeWire.DecodeSessionData(body, out var sessionId, out var data);
        Assert.Equal(99ul, sessionId);
        Assert.True(payload.SequenceEqual(data));
    }
}
