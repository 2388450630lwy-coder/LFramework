# ControllerManager

L4 业务容器。集中创建 Model、Service 和玩法 Controller。源码位于 `Assets/Scripts/HotPatch/Core/Controller`。对外入口：`ControllerManager.Instance`。分层约定见 [MVSC-ECS.md](MVSC-ECS.md)。

## 职责概览

- **数据**：`GetModel<T>()`。当前注册 Login、Player、Item、RedDot、Announcement。
- **服务**：`GetService<T>()`。当前注册 Login、Player、Announcement。Service 只由 Model 调用。
- **玩法与通用 Ctrl**：`RegisterCtrl`、`GetCtrl`、`TryEnter`、`Exit`、`ExitAll`。当前注册 `RedDotCtrl`（在 Model 之前初始化，逆序释放）；`IsReady` 为 false 时不进入玩法。
- **帧更新**：`OnUpdate` 只转发给已注册 Controller。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Controller/ControllerManager.cs` | 对外入口与注册清单 |
| `Core/Controller/Internal/ControllerRegistry.cs` | Enter / Exit / Update |
| `Core/Controller/Internal/ManagedObjectRegistry.cs` | Model 与 Service 容器 |
