# Vpp.Net

Pure managed [.NET](https://dotnet.microsoft.com/) client for [FD.io VPP](https://fd.io/vpp/). **Replaces the C++ sidecar** — Agent talks to VPP directly.

Design goal: **feature parity with [GoVPP](https://github.com/FDio/govpp)** — async/await, no C callbacks.

## Two channels (same as GoVPP)

| Channel | Socket | Transport | Package |
|---------|--------|-----------|---------|
| **Binary API** (config, invoke, dump) | `/run/vpp/api.sock` | framed messages | `Vpp.Net.Core`, `Vpp.Net.BinApi.*` |
| **Stats** (high-frequency counters) | `/run/vpp/stats.sock` | SCM_RIGHTS fd + **mmap** | `Vpp.Net.Stats` |

Stats **must stay mmap** — that is how VPP exposes counters at line rate. Moving stats into Vpp.Net does not change the transport; it consolidates the client library (GoVPP: `socketclient` + `statsclient`).

## Architecture (GoVPP mapping)

| GoVPP | Vpp.Net | Status |
|-------|---------|--------|
| `adapter/socketclient` | `Transport/SocketTransport`, `Core/VppConnection` | Implemented |
| `adapter/statsclient` | `Stats/VppStatSegment`, `StatSegmentReaders` | Implemented |
| `codec` | `Codec/WireBuffer`, `MessageCodec` | Implemented |
| `binapigen` | `tools/Vpp.Net.BinApiGen` | Scaffold |
| `proxy`, CLI | — | Planned |

## Usage

```csharp
// Binary API
await using var conn = await VppConnection.ConnectAsync();
var ver = await conn.InvokeAsync<ShowVersion, ShowVersionReply>(new ShowVersion());

// Stats (1Hz+ counter scrape)
using var stats = VppStatSegment.Attach();
var dir = StatSegmentDirectory.BuildIndex(stats);
var (rxPkts, rxBytes) = StatSegmentReaders.ReadCombinedCounterSum(stats, dir, dir["/if/rx"].Index);
```

## Code generation

```bash
dotnet run --project tools/Vpp.Net.BinApiGen -- /usr/share/vpp/api src/Vpp.Net/BinApi/Generated
```

Pin VPP version in CI; regenerate on upgrade.

## Sdk (shared memory data plane)

See [`Sdk/README.md`](Sdk/README.md). memif slave + zero-copy `Span` packet views.

### Session channel (TCP payload)

VPP Host Stack terminates TCP; [`native/vpp-session-bridge`](../../native/vpp-session-bridge) forwards
session bytes to .NET `SessionHost` (`Sdk/Session/`). Use for tunnels (VMess), stream scrubbing, etc.
Packet-mode punt remains memif (`MemifSlaveSession`).

## Vpp.Net.Dhcp

Separate package: `src/Vpp.Net.Dhcp` — per-VM vhost DHCP over memif (`VhostDhcpServerHost`).


## License

Apache-2.0 (consistent with GoVPP/VPP ecosystem).
