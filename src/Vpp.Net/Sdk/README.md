# Vpp.Net.Sdk

VPP ↔ .NET **共享内存数据面 SDK**（办法 2）。后续 DHCP 等能力以独立包（如 `Vpp.Net.Dhcp`）建立在 SDK 之上。

## 目录

| 路径 | 说明 |
|------|------|
| `Native/` | `NativeHeap`(mmap 页对齐/可选大页)、`NativeMmap`；非 GC |
| `Memif/` | memif v2 slave、ring RX/TX |
| `Session/` | VPP Session(TCP 已终结) → `SessionHost` + `ISessionStage` |
| `Packets/` | `ref struct` 头解析 + `PacketView` / `MemifRxSlot` 批处理 |

## 数据路径

```text
VM → vhost-user → VPP classify(UDP/67) → memif master
  → M2S ring(共享内存) → .NET Span 解析
  → S2M ring → VPP → vhost → VM
```

控制面：`VppMemifHelper` + classify（Binary API）。

### Session（TCP 荷载 / 隧道 / 清洗）

```text
VM TCP → VPP Session 栈(握手) → vpp-session-bridge(VCL)
  → Unix 帧(SessionData) → .NET SessionHost + ISessionStage
  → SessionWrite → VPP → vhost
```

见 `backend/native/vpp-session-bridge/README.md`。

## 约束

- 热路径：无分配；仅用 `Span`/`ref` 头视图。
- `MemifRxSlot.Bytes` 在 `ReleaseRx` 之前有效。

## 扩展

新数据面插件（DHCP、DNS 等）应：

1. 引用 `Vpp.Net` + `Vpp.Net.Sdk` 模式；
2. 独立项目（如 `Vpp.Net.Dhcp`）；
3. 慢路径 memif + 控制面 BinApi，不嵌入 VPP 进程。
