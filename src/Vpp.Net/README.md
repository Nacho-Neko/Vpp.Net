# Vpp.Net

Pure managed [.NET](https://dotnet.microsoft.com/) client for [FD.io VPP](https://fd.io/vpp/). **Replaces the C++ sidecar** — Agent talks to VPP directly.

## Two channels

| Channel | Socket | Transport | Code |
|---------|--------|-----------|------|
| **Binary API** (config, invoke, dump) | `/run/vpp/api.sock` | framed messages | `VppConnection`, `Api/` |
| **Stats** (high-frequency counters) | `/run/vpp/stats.sock` | SCM_RIGHTS fd + **mmap** | `Stats/` |

Stats **must stay mmap** — that is how VPP exposes counters at line rate.

## Binary API

```csharp
await using var vpp = await VppConnection.ConnectAsync();

var version = await vpp.InvokeAsync(new ShowVersion());                 // reply type is inferred
await vpp.InvokeAsync(new SwInterfaceSetFlags { SwIfIndex = 1, Flags = IfStatusFlags.AdminUp });
await foreach (var port in vpp.DumpAsync(new SwInterfaceDump()))        // one request, many replies
    Console.WriteLine($"{port.SwIfIndex} {port.InterfaceName} {port.L2Address}");
```

A non-zero `retval` throws `VppApiException` (`Retval` carries the code). A message whose name or CRC the
running VPP does not know throws `UnknownVppMessageException` before anything is sent.

### Messages are DTOs

`Api/<module>/<Name>.cs` holds one DTO per official message, type or enum, grouped by the `.api` module it
comes from. A DTO is only fields, in wire order, with the official C definition kept in its doc comment:

```csharp
/// <remarks>
/// vnet/interface.api (VPP 26.06), CRC 0xf5aec1b8
/// <code>
/// typedef struct __attribute__ ((packed)) _vl_api_sw_interface_set_flags {
///     u16 _vl_msg_id;
///     u32 client_index;
///     u32 context;
///     vl_api_interface_index_t sw_if_index;
///     vl_api_if_status_flags_t flags;
/// } vl_api_sw_interface_set_flags_t;
/// </code>
/// </remarks>
[VppMessage("sw_interface_set_flags", 0xf5aec1b8)]
public partial record struct SwInterfaceSetFlags
{
    public uint SwIfIndex { get; init; }
    public IfStatusFlags Flags { get; init; }
}
```

- The encoding (`Size` / `Write` / `Read`) is generated at compile time by `src/Vpp.Net.Generators` from the
  field order and types. `[VppFixed(n)]` marks `string x[n]` / `T x[n]`; `[VppVector(sizeof(uint))]` marks an
  array preceded by its count field. A field type the generator cannot lay out is a compile error.
- DTOs are structs and replies are decoded straight from the receive buffer through a `ref struct` reader:
  a reply made of numbers, enums, addresses and nested structs costs no heap allocation. `string` and array
  fields become one object each.
- Header fields (`_vl_msg_id`, `client_index`, `context`) and a reply's leading `retval` are handled by the
  connection and are not part of the DTO. Defaults are the official ones (`[default=...]` in the `.api`),
  nothing more: `IsAdd` is only pre-set where VPP pre-sets it.
- Types C# cannot express as a DTO are hand-written next to the others: `MacAddress`, `Ip4Address`,
  `Ip6Address`, `AddressUnion` (and `Mtu`, a name for `u32 mtu[4]`).

### Adding a message, upgrading VPP

`tools/Vpp.Net.BinApiGen` writes the DTO files from VPP's own `*.api.json` and `*.api_types.h`
(`/usr/share/vpp/api` and `/usr/include` on a node with `vpp-dev`, or `vppapigen` output from a source tree):

```bash
dotnet run --project tools/Vpp.Net.BinApiGen -- 26.06 src/Vpp.Net/Api \
    --from /usr/share/vpp/api --from /usr/include  sw_interface_set_rx_mode
```

It also writes the reply / details DTO and every type and enum the message uses. Existing files are left
alone unless `--force` is given.

`tests/Vpp.Net.Tests/Api/ConformanceTests` checks every DTO against the official JSON in
`tests/Vpp.Net.Tests/Fixtures/vpp-26.06`: name, CRC, field order, the bytes each field occupies, and which
reply a request is paired with. To move to a new VPP release, replace the fixtures and run the tests; each
failure names the DTO that changed, and its doc comment shows what it looked like before.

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
