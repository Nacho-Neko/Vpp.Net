# vpp-session-bridge

VPP **Session/VCL**（TCP 已终结）与 .NET **`SessionHost`** 之间的 Unix 桥。

## 构建

```bash
make -C native/vpp-session-bridge          # 链接 libvppcom
make -C native/vpp-session-bridge mock    # 仅协议 echo,无 VCL
```

## 运行

**Mock（开发 / CI）**

```bash
./vpp-session-bridge-mock --socket /run/zephyr/session-bridge.sock
```

**.NET SessionHost**

```csharp
await using var host = new SessionHost();
host.AddStage(myTunnelStage);
await host.ConnectAsync();
host.Run(cancellationToken);
```

**VCL（需 VPP session + vcl.conf）**

```bash
# startup.conf 启用 session { enable ... }
export VCL_CONFIG=/etc/vpp/vcl.conf
./vpp-session-bridge --socket /run/zephyr/session-bridge.sock --listen 0.0.0.0:10808
```

## 协议

| 消息 | 方向 | 说明 |
|------|------|------|
| BridgeHello / Ack | .NET → Bridge | 握手 |
| SessionOpened | Bridge → .NET | VPP accept 后,含 original_dst |
| SessionData | Bridge → .NET | TCP 应用层 payload |
| SessionWrite | .NET → Bridge | 写回 VPP session |
| SessionClosed | Bridge → .NET | 连接结束 |

帧头 12 字节: magic `ZPHS`, version, type, flags, payload_len (big-endian).

## VPP 侧前置

1. `startup.conf` 启用 session / app socket api  
2. classify/abf 将需隧道或清洗的 TCP 重定向到 bridge 监听端口  
3. `app-original-dst` 开启时 Bridge 通过 `VPPCOM_ATTR_GET_ORIGINAL_DST` 传给 .NET

## 测试

```bash
dotnet test tests/Vpp.Net.Tests --filter SessionHostTests
VPP_INTEGRATION=1 dotnet test tests/Vpp.Net.Tests --filter SessionBridgeLiveIntegrationTests
```
