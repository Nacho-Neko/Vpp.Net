using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Vpp.Net.Sdk.Session;

internal static class SessionBridgeWire
{
    public static void WriteHeader(Span<byte> header, SessionBridgeMessageType type, int payloadLength, ushort flags = 0)
    {
        BinaryPrimitives.WriteUInt32BigEndian(header, SessionBridgeConstants.Magic);
        header[4] = SessionBridgeConstants.ProtocolVersion;
        header[5] = (byte)type;
        BinaryPrimitives.WriteUInt16BigEndian(header[6..], flags);
        BinaryPrimitives.WriteUInt32BigEndian(header[8..], (uint)payloadLength);
    }

    public static bool TryReadHeader(ReadOnlySpan<byte> header, out SessionBridgeMessageType type, out int payloadLength, out ushort flags)
    {
        type = default;
        payloadLength = 0;
        flags = 0;
        if (header.Length < SessionBridgeConstants.HeaderBytes)
            return false;
        if (BinaryPrimitives.ReadUInt32BigEndian(header) != SessionBridgeConstants.Magic)
            return false;
        if (header[4] != SessionBridgeConstants.ProtocolVersion)
            return false;
        type = (SessionBridgeMessageType)header[5];
        flags = BinaryPrimitives.ReadUInt16BigEndian(header[6..]);
        payloadLength = checked((int)BinaryPrimitives.ReadUInt32BigEndian(header[8..]));
        return payloadLength >= 0 && payloadLength <= SessionBridgeConstants.MaxPayloadBytes;
    }

    public static byte[] EncodeHello(string appName)
    {
        var nameBytes = Encoding.UTF8.GetBytes(appName);
        return Encode(SessionBridgeMessageType.BridgeHello, nameBytes);
    }

    public static byte[] EncodeWrite(ulong sessionId, ReadOnlySpan<byte> payload)
    {
        var frame = new byte[SessionBridgeConstants.HeaderBytes + 8 + payload.Length];
        WriteHeader(frame, SessionBridgeMessageType.SessionWrite, 8 + payload.Length);
        BinaryPrimitives.WriteUInt64BigEndian(frame.AsSpan(SessionBridgeConstants.HeaderBytes), sessionId);
        payload.CopyTo(frame.AsSpan(SessionBridgeConstants.HeaderBytes + 8));
        return frame;
    }

    public static byte[] Encode(SessionBridgeMessageType type, ReadOnlySpan<byte> payload, ushort flags = 0)
    {
        var frame = new byte[SessionBridgeConstants.HeaderBytes + payload.Length];
        WriteHeader(frame, type, payload.Length, flags);
        payload.CopyTo(frame.AsSpan(SessionBridgeConstants.HeaderBytes));
        return frame;
    }

    public static SessionOpenInfo DecodeSessionOpened(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 38)
            throw new InvalidDataException("SessionOpened payload too short.");

        var sessionId = BinaryPrimitives.ReadUInt64BigEndian(payload);
        var vppHandle = BinaryPrimitives.ReadUInt32BigEndian(payload[8..]);
        var clientIp = ReadIp4(payload[12..]);
        var clientPort = BinaryPrimitives.ReadUInt16BigEndian(payload[16..]);
        var localIp = ReadIp4(payload[18..]);
        var localPort = BinaryPrimitives.ReadUInt16BigEndian(payload[22..]);
        var flags = (SessionOpenFlags)BinaryPrimitives.ReadUInt32BigEndian(payload[24..]);
        var originalIp = ReadIp4(payload[28..]);
        var originalPort = BinaryPrimitives.ReadUInt16BigEndian(payload[32..]);

        IPEndPoint? original = null;
        if (flags.HasFlag(SessionOpenFlags.HasOriginalDst))
            original = new IPEndPoint(originalIp, originalPort);

        return new SessionOpenInfo(
            sessionId,
            vppHandle,
            new IPEndPoint(clientIp, clientPort),
            new IPEndPoint(localIp, localPort),
            original,
            flags);
    }

    public static void DecodeSessionData(ReadOnlySpan<byte> payload, out ulong sessionId, out ReadOnlySpan<byte> data)
    {
        if (payload.Length < 8)
            throw new InvalidDataException("SessionData payload too short.");
        sessionId = BinaryPrimitives.ReadUInt64BigEndian(payload);
        data = payload[8..];
    }

    public static (ulong SessionId, SessionCloseReason Reason) DecodeSessionClosed(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 12)
            throw new InvalidDataException("SessionClosed payload too short.");
        var sessionId = BinaryPrimitives.ReadUInt64BigEndian(payload);
        var reason = (SessionCloseReason)BinaryPrimitives.ReadUInt32BigEndian(payload[8..]);
        return (sessionId, reason);
    }

    public static byte[] EncodeSessionOpened(in SessionOpenInfo info)
    {
        Span<byte> payload = stackalloc byte[38];
        BinaryPrimitives.WriteUInt64BigEndian(payload, info.SessionId);
        BinaryPrimitives.WriteUInt32BigEndian(payload[8..], info.VppSessionHandle);
        WriteIp4(payload[12..], info.ClientEndPoint.Address);
        BinaryPrimitives.WriteUInt16BigEndian(payload[16..], (ushort)info.ClientEndPoint.Port);
        WriteIp4(payload[18..], info.LocalEndPoint.Address);
        BinaryPrimitives.WriteUInt16BigEndian(payload[22..], (ushort)info.LocalEndPoint.Port);
        BinaryPrimitives.WriteUInt32BigEndian(payload[24..], (uint)info.Flags);
        var original = info.OriginalDestination;
        if (original is not null)
        {
            WriteIp4(payload[28..], original.Address);
            BinaryPrimitives.WriteUInt16BigEndian(payload[32..], (ushort)original.Port);
        }
        return Encode(SessionBridgeMessageType.SessionOpened, payload.ToArray());
    }

    private static IPAddress ReadIp4(ReadOnlySpan<byte> span) =>
        new(span[..4].ToArray());

    private static void WriteIp4(Span<byte> span, IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            span.Clear();
            return;
        }

        address.TryWriteBytes(span, out _);
    }
}
