using System.Diagnostics;
using Vpp.Net.Api;

namespace Vpp.Net.Tests.Core;

public sealed class VppConnectionTests : IAsyncLifetime
{
    private readonly FakeVppServer _vpp = new();
    private VppConnection _connection = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
        => _connection = await VppConnection.ConnectAsync(
            _vpp.Path, clientName: "tests", replyTimeout: TimeSpan.FromSeconds(5), cancellationToken: Ct);

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
        await _vpp.DisposeAsync();
    }

    private async Task<List<uint>> DumpAsync(uint rows)
    {
        var got = new List<uint>();
        await foreach (var row in _connection.DumpAsync(new RowDump { Value = rows }, Ct))
            got.Add(row.Value);
        return got;
    }

    private async Task<uint> EchoAsync(uint value, CancellationToken ct)
        => (await _connection.InvokeAsync(new Echo { Value = value }, ct)).Value;

    [Fact]
    public void Client_name_reaches_vpp() => Assert.Equal("tests", _vpp.ClientName);

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(50u)]
    public async Task Dump_keeps_every_row_in_order_when_all_frames_arrive_together(uint rows)
    {
        var expected = Enumerable.Range(0, (int)rows).Select(i => (uint)i).ToList();
        for (var round = 0; round < 300; round++)
            Assert.Equal(expected, await DumpAsync(rows));
    }

    [Fact]
    public async Task Rows_left_from_an_abandoned_dump_do_not_reach_the_next_request()
    {
        for (uint round = 0; round < 300; round++)
        {
            await foreach (var row in _connection.DumpAsync(new RowDump { Value = 5 }, Ct))
            {
                Assert.Equal(0u, row.Value);
                break;
            }

            Assert.Equal(round, await EchoAsync(round, Ct));
            Assert.Equal(3, (await DumpAsync(3)).Count);
        }
    }

    [Fact]
    public async Task Requests_sharing_the_connection_each_get_their_own_reply()
    {
        var replies = await Task.WhenAll(Enumerable.Range(0, 500).Select(i => EchoAsync((uint)i, Ct)));
        Assert.Equal(Enumerable.Range(0, 500).Select(i => (uint)i), replies);
    }

    [Fact]
    public async Task Request_vpp_accepts_completes_and_one_it_rejects_throws_its_retval()
    {
        await _connection.InvokeAsync(new Poke { Retval = 0 }, Ct);
        var rejected = await Assert.ThrowsAsync<VppApiException>(() => _connection.InvokeAsync(new Poke { Retval = -68 }, Ct));
        Assert.Equal(-68, rejected.Retval);
        Assert.Equal(7u, await EchoAsync(7, Ct));
    }

    /// <summary>这条回复的头里 context 前面多一个 client_index;按普通回复读,context 是 0,七条全丢.</summary>
    [Fact]
    public async Task Rx_placement_rows_captured_from_vpp_all_come_back()
    {
        for (var round = 0; round < 3; round++)
        {
            var queues = await _connection.DumpAsync(new SwInterfaceRxPlacementDump(), Ct).ToListAsync(Ct);
            Assert.Equal([3u, 8u, 11u, 12u, 2u, 7u, 1u], queues.Select(q => q.SwIfIndex));
            Assert.All(queues, q => Assert.Equal((0u, 0u, RxMode.Polling), (q.QueueId, q.WorkerId, q.Mode)));
            // 别的回复的头没变.
            Assert.Equal(2, (await DumpAsync(2)).Count);
            Assert.Equal(9u, await EchoAsync(9, Ct));
        }
    }

    [Fact]
    public async Task Reply_with_client_index_in_its_header_reaches_its_request()
    {
        var replies = await Task.WhenAll(Enumerable.Range(0, 100).Select(async i => (await _connection.InvokeAsync(new Stamp { Value = (uint)i }, Ct)).Value));
        Assert.Equal(Enumerable.Range(0, 100).Select(i => (uint)i), replies);
        Assert.Equal(5u, await EchoAsync(5, Ct));
    }

    [Fact]
    public async Task Message_vpp_does_not_know_is_refused_before_sending()
    {
        var unknown = await Assert.ThrowsAsync<UnknownVppMessageException>(() => _connection.InvokeAsync(new Missing(), Ct));
        Assert.Equal("missing_00000000", unknown.Id);
    }

    [Fact]
    public async Task Cancelled_request_leaves_the_connection_usable()
    {
        _vpp.Silent = true;
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var waiting = EchoAsync(1, cancel.Token);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);

        _vpp.Silent = false;
        Assert.Equal(2u, await EchoAsync(2, Ct));
    }

    [Fact]
    public async Task Silence_ends_in_a_timeout_not_a_cancellation()
    {
        await using var vpp = new FakeVppServer { Silent = true };
        await using var connection = await VppConnection.ConnectAsync(
            vpp.Path, replyTimeout: TimeSpan.FromMilliseconds(50), cancellationToken: Ct);
        await Assert.ThrowsAsync<VppTimeoutException>(() => connection.InvokeAsync(new Echo { Value = 1 }, Ct));
    }

    [Fact]
    public async Task Losing_vpp_fails_waiting_and_later_requests_at_once()
    {
        _vpp.Silent = true;
        var watch = Stopwatch.StartNew();
        var waiting = EchoAsync(1, Ct);
        _vpp.Drop();
        await Assert.ThrowsAsync<VppTransportException>(() => waiting);
        await Assert.ThrowsAsync<VppTransportException>(() => EchoAsync(2, Ct));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"{watch.Elapsed}");
    }
}
