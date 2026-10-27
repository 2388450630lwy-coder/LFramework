# NetWorkManager（Fantasy 长连接）

客户端 Gate 长连接与登录 RPC，基于 [Fantasy.Unity](https://github.com/qq362946/Fantasy) + trunk 共享协议。

## 职责

- 热更程序集 `EnsureLoaded` 后初始化 `Entry.Initialize()` / `Scene.Create(MainThread)`。
- TCP 连接 Gate（默认 `127.0.0.1:20000`，与 `Server/Entity/Fantasy.config` 一致）。
- 对外 `ConnectGateAsync` / `LoginAsync`；`LoginUIModule.LoginAsync` 供 UI/GM 调用。

## 关键路径

| 路径 | 说明 |
|------|------|
| `Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs` | L3 Manager |
| `Assets/Scripts/HotPatch/Core/Network/NetworkGateSettings.cs` | 默认地址/超时 |
| `Assets/Scripts/HotPatch/Network/Generate/NetworkProtocol/` | 协议导出（勿手改） |
| `D:/Fork/trunk/Tools/NetworkProtocol/` | proto 源 |
| `D:/Fork/trunk/Tools/export-protocol.bat` | 双端导出 |
| `D:/Fork/trunk/Server/Hotfix/Network/C2G_LoginHandler.cs` | 登录 Handler |

## 协议更新流程

1. 编辑 `Tools/NetworkProtocol/Outer/OuterMessage.proto`。
2. Unity **游戏框架/服务器/一键导出网络协议**，或运行 `Tools/export-protocol.bat`。
3. 重新编译 Server、`BuildDLLCommand` 打热更 DLL（真机）。

## 联调

1. Unity **游戏框架/服务器/一键启动 Gate 服务器**（或 `StartServer.bat`）；**不要重复启动**——端口占用时用 **停止 Gate 服务器**（`StopServer.bat`）后再启。
2. Unity 进游戏 → `NetWorkManager` Init → 登录模块调用 `LoginAsync(account, password)`。
