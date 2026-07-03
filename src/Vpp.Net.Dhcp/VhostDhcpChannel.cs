using Vpp.Net.Core;
using Vpp.Net.Sdk.Memif;

namespace Vpp.Net.Dhcp;

/// <summary>单个 VM vhost 对应的 memif DHCP/DHCPv6 通道.</summary>
public sealed class VhostDhcpChannel : IAsyncDisposable
{
    private readonly MemifSlaveSession _memif;
    private readonly string _subnetId;
    private readonly IIpamLeaseSource _ipam;
    private readonly byte[] _txBuffer;
    private readonly MemifRxSlot[] _rxScratch;
    private int _lastReplyLength;

    public VhostDhcpChannel(
        string vmId,
        string subnetId,
        MemifSlaveSession memif,
        IIpamLeaseSource ipam,
        int bufferSize = MemifConstants.DefaultBufferSize,
        int batchSize = 16)
    {
        VmId = vmId;
        _subnetId = subnetId;
        _memif = memif;
        _ipam = ipam;
        _txBuffer = new byte[bufferSize];
        _rxScratch = new MemifRxSlot[batchSize];
    }

    public string VmId { get; }

    public uint MemifSwIfIndex { get; init; }
    public uint MemifSocketId { get; init; }
    public string MemifSocketPath { get; init; } = "";

    internal bool InjectMasterFrameForTest(ReadOnlySpan<byte> frame)
        => _memif.TryInjectMasterToSlave(frame);

    internal int LastReplyLength => _lastReplyLength;
    internal ReadOnlySpan<byte> LastReplyFrame => _txBuffer.AsSpan(0, _lastReplyLength);

    public bool PollOnce()
    {
        var batch = _rxScratch.AsSpan();
        var count = _memif.FillRxBatch(batch);
        if (count <= 0)
            return false;

        ProcessRxBatch(batch[..count]);
        _memif.ReleaseRx(count, batch[..count]);
        return true;
    }

    public void ProcessRxBatch(scoped ReadOnlySpan<MemifRxSlot> slots)
    {
        for (var i = 0; i < slots.Length; i++)
        {
            ref readonly var slot = ref slots[i];
            if (TryProcessDhcpv4(slot.Bytes))
                continue;
            TryProcessDhcpv6(slot.Bytes);
        }
    }

    private bool TryProcessDhcpv4(ReadOnlySpan<byte> frame)
    {
        if (!DhcpPacket.TryParseRequest(frame, out var mac, out var msgType, out var reqIp))
            return false;

        switch (msgType)
        {
            case DhcpMessageType.Discover:
                if (_ipam.TryAllocate(mac, _subnetId, out var offerLease))
                    TrySendV4Reply(frame, offerLease);
                break;

            case DhcpMessageType.Request:
                if (_ipam.TryRenew(mac, reqIp, out var ackLease))
                    TrySendV4Reply(frame, ackLease);
                else
                    TrySendV4Nak(frame);
                break;

            case DhcpMessageType.Decline:
            case DhcpMessageType.Release:
            case DhcpMessageType.Inform:
                break;
        }

        return true;
    }

    private bool TryProcessDhcpv6(ReadOnlySpan<byte> frame)
    {
        if (!Dhcpv6Packet.TryParseRequest(frame, out var mac, out var msgType, out _, out _, out _))
            return false;

        switch (msgType)
        {
            case Dhcpv6MessageType.Solicit:
                if (_ipam.TryAllocateV6(mac, _subnetId, out var advLease))
                    TrySendV6Reply(frame, advLease, Dhcpv6MessageType.Advertise);
                break;

            case Dhcpv6MessageType.Request:
            case Dhcpv6MessageType.Renew:
            case Dhcpv6MessageType.Rebind:
                if (_ipam.TryRenewV6(mac, _subnetId, out var replyLease))
                    TrySendV6Reply(frame, replyLease, Dhcpv6MessageType.Reply);
                break;

            case Dhcpv6MessageType.Release:
            case Dhcpv6MessageType.Decline:
            case Dhcpv6MessageType.Confirm:
            case Dhcpv6MessageType.InformationRequest:
                break;
        }

        return true;
    }

    private void TrySendV4Reply(ReadOnlySpan<byte> requestFrame, DhcpLease lease)
    {
        var len = DhcpPacket.WriteOfferReply(_txBuffer, requestFrame, lease);
        if (len > 0 && _memif.TryTransmit(_txBuffer.AsSpan(0, len)))
            _lastReplyLength = len;
    }

    private void TrySendV4Nak(ReadOnlySpan<byte> requestFrame)
    {
        var gateway = _ipam.GetGatewayHostOrder(_subnetId);
        var len = DhcpPacket.WriteNak(_txBuffer, requestFrame, gateway);
        if (len > 0 && _memif.TryTransmit(_txBuffer.AsSpan(0, len)))
            _lastReplyLength = len;
    }

    private void TrySendV6Reply(ReadOnlySpan<byte> requestFrame, Dhcpv6Lease lease, Dhcpv6MessageType replyType)
    {
        var gateway = _ipam.GetGatewayV6(_subnetId);
        if (gateway.IsEmpty)
            return;

        var len = Dhcpv6Packet.WriteReply(_txBuffer, requestFrame, lease, gateway, replyType);
        if (len > 0 && _memif.TryTransmit(_txBuffer.AsSpan(0, len)))
            _lastReplyLength = len;
    }

    public ValueTask DisposeAsync() => _memif.DisposeAsync();
}
