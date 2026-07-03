using System.Buffers.Binary;
using Vpp.Net.Api;
using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Core;
using Vpp.Net.Sdk.Memif;

namespace Vpp.Net.Tests.Integration;

[Collection("VppLive")]
public sealed class MemifLiveIntegrationTests
{
    private const string SocketPath = "/run/vpp/sockets/vpp.net-memif-test.sock";

    [VppLiveFact]
    public async Task Memif_master_slave_connects()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var (swIf, socketId) = await CreateMasterAsync(session.Connection, id: 42);
        try
        {
            await using var memif = await MemifSlaveSession.ConnectAsync(
                new MemifSlaveOptions(SocketPath, Id: 42, RingEntries: 512, BufferSize: 2048));

            Assert.NotEqual(0u, swIf);
        }
        finally
        {
            await CleanupMasterAsync(session.Connection, swIf, socketId);
        }
    }

    [VppLiveFact]
    public async Task Memif_slave_tx_reaches_vpp_and_vpp_tx_reaches_slave()
    {
        await using var session = await VppLiveSession.ConnectAsync();
        var (swIf, socketId) = await CreateMasterAsync(session.Connection, id: 43);
        try
        {
            await using var memif = await MemifSlaveSession.ConnectAsync(
                new MemifSlaveOptions(SocketPath, Id: 43, RingEntries: 512, BufferSize: 2048));

            await session.AdminUpAsync(swIf);
            await session.AddIp4Async(swIf, 172, 30, 99, 1, 24);
            await WaitForMemifUpAsync();

            // --- slave → VPP:发广播 ARP 请求,VPP 接口 rx 计数应增长 ---
            var rxBefore = ReadInterfaceCounter("rx packets");
            var arp = BuildArpRequest(
                senderMac: [0x02, 0x5A, 0x00, 0x00, 0x00, 0x02],
                senderIp: [172, 30, 99, 2],
                targetIp: [172, 30, 99, 1]);
            Assert.True(memif.TryTransmit(arp));
            await Task.Delay(300);
            var rxAfter = ReadInterfaceCounter("rx packets");
            Assert.True(rxAfter > rxBefore, $"VPP rx counter did not grow ({rxBefore} -> {rxAfter})");

            // --- VPP → slave:VPP 回 ARP 应答(以及后续可能的流量),slave RX ring 应有帧 ---
            var slots = new MemifRxSlot[16];
            var received = 0;
            for (var attempt = 0; attempt < 50 && received == 0; attempt++)
            {
                received = memif.FillRxBatch(slots);
                if (received == 0)
                    await Task.Delay(50);
            }

            if (received == 0)
            {
                var diag = "show memif:\n" + VppLiveSession.RunVppCtlCapture("show memif")
                    + "\nshow int:\n" + VppLiveSession.RunVppCtlCapture("show interface")
                    + "\nshow errors:\n" + VppLiveSession.RunVppCtlCapture("show errors");
                Assert.Fail("slave did not receive any frame from VPP\n" + diag);
            }
            Assert.True(slots[0].Bytes.Length >= 14, "received frame shorter than Ethernet header");
            memif.ReleaseRx(received, slots.AsSpan(0, received));
        }
        finally
        {
            await CleanupMasterAsync(session.Connection, swIf, socketId);
        }
    }

    private static async Task<(uint SwIfIndex, uint SocketId)> CreateMasterAsync(IVppConnection conn, uint id)
    {
        if (File.Exists(SocketPath))
            File.Delete(SocketPath);
        var options = new MemifMasterOptions(Id: id, SocketPath: SocketPath, RingEntries: 512, BufferSize: 2048, SocketId: id);
        var (swIf, socketId, _) = await VppMemifHelper.CreateMasterAsync(conn, options);
        return (swIf, socketId);
    }

    private static async Task CleanupMasterAsync(IVppConnection conn, uint swIfIndex, uint socketId)
    {
        try
        {
            await conn.InvokeAsync<MemifDelete, RetvalReply>(new MemifDelete { SwIfIndex = swIfIndex });
        }
        catch { /* best effort */ }
        try
        {
            await conn.InvokeAsync<MemifSocketFilenameAddDelV2, MemifSocketFilenameAddDelV2Reply>(
                new MemifSocketFilenameAddDelV2 { IsAdd = false, SocketId = socketId, SocketFilename = SocketPath });
        }
        catch { /* best effort */ }
    }

    private static async Task WaitForMemifUpAsync()
    {
        for (var i = 0; i < 40; i++)
        {
            var output = VppLiveSession.RunVppCtlCapture("show memif");
            if (output.Contains("flags admin-up connected", StringComparison.Ordinal)
                || (output.Contains("admin-up", StringComparison.Ordinal)
                    && output.Contains("connected", StringComparison.Ordinal)))
                return;
            await Task.Delay(50);
        }
    }

    private static ulong ReadInterfaceCounter(string counterName)
    {
        var output = VppLiveSession.RunVppCtlCapture("show interface");
        ulong total = 0;
        var lines = output.Split('\n');
        var inMemif = false;
        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.StartsWith("memif", StringComparison.Ordinal))
            {
                inMemif = true;
            }
            else if (line.Length > 0 && !char.IsWhiteSpace(line[0]))
            {
                inMemif = false;
            }

            if (!inMemif)
                continue;
            var idx = line.IndexOf(counterName, StringComparison.Ordinal);
            if (idx < 0)
                continue;
            var tail = line[(idx + counterName.Length)..].Trim();
            if (ulong.TryParse(tail, out var value))
                total += value;
        }

        return total;
    }

    private static byte[] BuildArpRequest(byte[] senderMac, byte[] senderIp, byte[] targetIp)
    {
        var frame = new byte[42];
        frame.AsSpan(0, 6).Fill(0xFF); // dst broadcast
        senderMac.CopyTo(frame, 6);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(12), 0x0806); // ARP
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(14), 1); // ethernet
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(16), 0x0800); // IPv4
        frame[18] = 6;
        frame[19] = 4;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(20), 1); // request
        senderMac.CopyTo(frame, 22);
        senderIp.CopyTo(frame, 28);
        // target MAC 全零
        targetIp.CopyTo(frame, 38);
        return frame;
    }
}
