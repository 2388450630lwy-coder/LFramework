# ScenesManager

L3 场景加载。通过 YooAsset 的默认包 `Res` 加载场景，同一时间只跑一个加载或卸载。源码位于 `Assets/Scripts/HotPatch/Core/Scene`。对外入口：`ScenesManager.Instance`。

## 职责概览

- **附加加载**：`LoadAdditiveAsync`。
- **卸载**：`UnloadAsync`。
- **切换**：`SwitchAdditiveAsync`，先卸再装。
- **查询**：`IsLoaded`、`IsBusy`、`TryGetRuntimeInfo`、`TrySetActiveScene`。
- **释放**：`OnRelease` 同步卸掉已登记场景。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Scene/ScenesManager.cs` | 对外入口 |
| `Core/Scene/Internal/SceneLoadExecutor.cs` | 加载、卸载和激活 |
| `Core/Scene/Internal/SceneEntryRegistry.cs` | 已加载场景登记 |
