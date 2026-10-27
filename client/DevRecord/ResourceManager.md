# ResourceManager

HotPatch 运行时 Res 资源门面，封装 YooAsset 加载/引用计数/实例化/预加载。源码位于 `Assets/Scripts/HotPatch/Core/Resource`。对外唯一入口：`ResourceManager.Instance`（继承 `GameSingleObject<ResourceManager>`）。

> Patch 层负责 YooAsset 三包 Init 与首场景；ResourceManager 不重复初始化包。

## 职责概览

- 对 **Res 包**（默认）提供 Sync/Async Load、引用计数 Release、Prefab Instantiate、批量 Preload。
- API 预留可选 `packageName`；Phase 1 不迁移 ConfigDataManager（Table 包）。
- 追踪 Instantiate 出的 GameObject 实例（调试快照）。
- Play Mode 调试：Editor 窗口 + GameDebugger 浮窗面板。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Resource/ResourceManager.cs` | 对外唯一入口 |
| `Core/Resource/ResHandle.cs` | 只读资源句柄 |
| `Core/Resource/ResourceStats.cs` | 调试快照 DTO |
| `Core/Resource/Internal/ResourceRegistry.cs` | 引用计数表 |
| `Core/Resource/Internal/ResourcePackageAccessor.cs` | GetPackage 封装 |
| `Core/Resource/Internal/ResourceInstanceTracker.cs` | 实例 GO 追踪 |
| `Editor/Resource/ResourceDebugWindow.cs` | Editor 调试窗口 |
| `ThirdParty/GameDebugger/SubDebuggerWindows/ResourceInformationWindow.cs` | 运行时面板 |

## 架构简图

```
业务 ──Load/Instantiate──▶ ResourceManager
                              │
                              ├─ ResourceRegistry (RefCount + AssetHandle)
                              ├─ ResourcePackageAccessor
                              └─ ResourceInstanceTracker
                                     │
                                     ▼
                              YooAsset (Res Package)
```

## 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` L0，紧随 HttpManager：
  `AddGameManager<ResourceManager>(GameManagerName.ResourceManager)`
- Init：Patch 完成、进入 HotPatch 后可用；OnInit 校验默认 Res 包存在。
- Release：Destroy 全部追踪实例 + Release 全部 AssetHandle。

## 对外 API

```csharp
// 加载
ResHandle LoadAssetSync<T>(string location, string packageName = "Res");
UniTask<ResHandle> LoadAssetAsync<T>(string location, string packageName = "Res", CancellationToken ct = default);

// 实例化
GameObject InstantiateSync(string location, Transform parent = null, string packageName = "Res");
UniTask<GameObject> InstantiateAsync(string location, Transform parent = null, string packageName = "Res", CancellationToken ct = default);

// 释放
void Release(ResHandle handle);
void ReleaseInstance(GameObject instance);

// 预加载
UniTask PreloadAsync(IReadOnlyList<string> locations, string packageName = "Res", CancellationToken ct = default);

// 查询
bool IsLoaded(string location, string packageName = "Res");
int GetRefCount(string location, string packageName = "Res");
IReadOnlyList<ResourceStats> GetLoadedSnapshot();
```

## 引用计数约定

| 操作 | RefCount |
|------|----------|
| 首次 Load | +1，创建 AssetHandle |
| 重复 Load 同一 location | +1，复用 AssetHandle |
| Release(handle) | -1；归零时 AssetHandle.Release() |
| Instantiate | 先 Load 原型（RefCount 至少 1） |
| ReleaseInstance(go) | Destroy 实例，**不**减原型 RefCount |

业务应在不再需要原型时显式 `Release(handle)`。

## 使用示例

```csharp
// 加载并实例化 UI Prefab
ResHandle handle = ResourceManager.Instance.LoadAssetSync<GameObject>("UI/MainPanel");
GameObject panel = ResourceManager.Instance.InstantiateSync("UI/MainPanel");

// 关闭 UI
ResourceManager.Instance.ReleaseInstance(panel);
ResourceManager.Instance.Release(handle);

// 启动预加载
await ResourceManager.Instance.PreloadAsync(new[] { "UI/MainPanel", "UI/CommonBtn" });
```

## 调试

| 入口 | 路径 |
|------|------|
| Editor 窗口 | 菜单 `游戏框架/资源/资源管理器` |
| GameDebugger | `Profiler/Resource` |

## Phase 2 已实现（ObjectPoolManager 联动）

GameObject 池由 **ObjectPoolManager** 提供 `GetGameObject` / `ReleaseGameObject`；ResourceManager 负责 Prefab `LoadAssetSync` + 池 Destroy 时 `Release`（RefCount）。实例 **不** 走 `InstantiateSync`，避免 InstanceTracker 重复登记。

## Phase 3 预留

- ConfigDataManager 迁至 ResourceManager（Table 包）
- 低内存 / LRU 卸载策略

## 已知注意点

- 默认包名 `"Res"`，须与 Patch `ResPackageNames[0]` 一致。
- 加载失败返回无效 `ResHandle`（`IsValid == false`），LogError，不向业务抛异常。
- Scene 加载留给 ScenesManager，不在 ResourceManager Phase 1 范围。
- DLL 包由 Patch / HybridCLR 专用，不经 ResourceManager。

## 参考

- 设计规格：`docs/superpowers/specs/2026-08-27-resource-manager-design.md`
- YooAsset：[YooAsset.md](YooAsset.md)
- 对象池联动：[ObjectPoolManager.md](ObjectPoolManager.md)（`GetGameObject` / `ReleaseGameObject`）
- GameCore：[GameCore.md](GameCore.md)
