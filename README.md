# Vpp.Net

Pure managed [VPP](https://fd.io/) client for .NET: Binary API socket transport, stats segment (mmap), memif dataplane SDK, session bridge, and DHCPv4/v6 over memif.

## Packages

| Project | Description |
|---------|-------------|
| `src/Vpp.Net` | Binary API, stats, memif SDK, session host |
| `src/Vpp.Net.Dhcp` | Per-VM vhost DHCP/DHCPv6 over memif |
| `tools/Vpp.Net.BinApiGen` | VPP JSON API → C# code generator |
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

## Binapi generation

```bash
dotnet run --project tools/Vpp.Net.BinApiGen -- /usr/share/vpp/api src/Vpp.Net/BinApi/Generated
```

## Submodule usage (Zephyr)

This repo is consumed by [Zephyr](https://github.com/Nacho-Neko/Zephyr) as a git submodule at `backend/lib/Vpp.Net`.
