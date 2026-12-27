# Vpp.Net

Pure managed [VPP](https://fd.io/) client for .NET: Binary API socket transport, stats segment (mmap), memif dataplane SDK, session bridge, and DHCPv4/v6 over memif.

## Packages

| Project | Description |
|---------|-------------|
| `src/Vpp.Net` | Binary API, stats, memif SDK, session host |
| `src/Vpp.Net.Dhcp` | Per-VM vhost DHCP/DHCPv6 over memif |
| `src/Vpp.Net.Generators` | Source generator: wire encoding for the DTOs in `src/Vpp.Net/Api` |
| `tools/Vpp.Net.BinApiGen` | Scaffolds DTO files from VPP's `*.api.json` / `*.api_types.h` |
| `native/vpp-session-bridge` | VCL → .NET SessionHost Unix bridge |

## Build & test

```bash
dotnet build Vpp.Net.slnx
dotnet test tests/Vpp.Net.Tests/Vpp.Net.Tests.csproj

# Optional live tests (VPP installed)
VPP_INTEGRATION=1 dotnet test tests/Vpp.Net.Tests/Vpp.Net.Tests.csproj --filter FullyQualifiedName~Integration
```

## Native session bridge

```bash
make -C native/vpp-session-bridge mock
make -C native/vpp-session-bridge
```

## Binary API bindings

Bound against VPP 26.06. One DTO per file under `src/Vpp.Net/Api/<module>/`, each carrying the official C
definition; see [`src/Vpp.Net/README.md`](src/Vpp.Net/README.md) for how to add a message or move to a new release.

## Submodule usage (Zephyr)

This repo is consumed by [Zephyr](https://github.com/Nacho-Neko/Zephyr) as a git submodule at `backend/lib/Vpp.Net`.
