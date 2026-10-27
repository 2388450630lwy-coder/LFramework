# ResourceManager 设计规格

> 日期：2026-08-27  
> 状态：已实现  
> 关联计划：`docs/superpowers/plans/2026-08-27-resource-manager.md`

---

## 1. 设计原因

### 1.1 背景与目标

项目已有 GameCore L0～L4 分层与 YooAsset 三包（Res / Table / DLL）；Patch 负责包 Init/Update/首场景，HotPatch 内各 Manager 仍缺少统一的 **Res 资源门面**。`GameManagerName.ResourceManager` 已预留但 `GameContext` 未注册；`ConfigDataManager` 直连 Table 包，`ObjectPoolManager` Phase 2 明确依赖 ResourceManager 做 GameObject 池。

**Phase 1 目标：** 在 YooAsset 之上提供 Res 包 Load/Release（引用计数）、Instantiate、Preload，并配套调试工具，为 UIManager / ScenesManager 等上层模块铺路。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 定位 | YooAsset 上层门面，非包管理 | Patch 已完成 Initialize；重复 Init 易冲突 |
| Phase 1 优先级 | 通用 Res Load/Release | 最小编排 unblock 多上层模块，不绑定单一 UI/Scene |
| 释放策略 | 引用计数 | 对齐 GameFramework / Addressables；同 location 多次 Load 共享 AssetHandle |
| Instantiate | Phase 1 包含 | 业务可直接 Instantiate Prefab，不必等 Phase 2 池化 |
| 包范围 | 默认 Res，API 预留 packageName | 职责清晰；Table 迁移非阻塞 |
| 架构 | Registry + Internal 拆分 | 对齐 ObjectPoolManager / HttpManager；RefCount 与 Tracker 可独立演进 |
| 调试 | Editor 窗 + GameDebugger | 对齐 ObjectPoolManager 可观测性惯例 |
| 错误策略 | Log + 无效 Handle，不抛异常 | 运行时宽容；ConfigDataManager 保持原行为直至迁移 |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| Res 包 Load / Release / Instantiate / Preload | YooAssets.Initialize、CDN 下载 |
| 引用计数与 AssetHandle 生命周期 | Patch 首场景加载 |
| 实例 GO 追踪（调试） | Table / DLL 包（Phase 1） |
| 调试快照 | Scene 切换（ScenesManager）、GameObject 池（Phase 2） |

**Init 顺序：** L0，`HttpManager` 之后、`ConfigDataManager` 之前。

### 1.4 参考

- `DevRecord/FrameWork.md`、`DevRecord/GameCore.md`、`DevRecord/YooAsset.md`、`DevRecord/ObjectPoolManager.md`
- 市面：Unity Game Framework ResourceComponent、QFramework ResKit、Addressables Handle 模型

---

## 2. 问答记录

### 2.1 流程启用

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| 启用 superpowers | 是否走完整流程 | Superpowers 完整流程 |

### 2.2 设计方向确认

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| 方向确认 | 阶段 1 定位与边界 | 认可，继续下一节 |
| 架构与文件 | 文件布局 | 认可 |
| 对外 API | API 草案 | 认可 |
| 引用计数 | RefCount 语义 | 认可 |
| 调试工具 | Editor + GameDebugger | 认可 |
| 错误与范围 | Phase 1 不做项 | 认可，写入设计文档 |

### 2.3 细节澄清（AskQuestion）

| # | 问题 | 用户选择 |
|---|------|----------|
| 1 | Phase 1 优先 unblock 哪个场景？ | 通用 Res 资源 Load/Release |
| 2 | 资源释放策略？ | 引用计数 |
| 3 | Phase 1 是否包含 Instantiate？ | Load + InstantiateSync/Async |
| 4 | 管理的资源包范围？ | 默认 Res，API 预留 packageName |
| 5 | Phase 1 调试工具？ | Editor 窗口 + GameDebugger 面板 |
| 6 | 批量预加载 API？ | PreloadAsync(locations[]) |
| 7 | 内部架构方案？ | Registry + Internal 拆分（方案 A） |

### 2.4 执行方式

| 问题 | 用户选择 |
|------|----------|
| 实现计划执行方式 | Subagent-Driven |

---

## 3. 设计规格

### 3.1 架构

```
业务层 (UI / Audio / 战斗等)
        │
        ▼
ResourceManager (GameSingleObject)
        │
        ├─ ResourceRegistry        // (package, location) → Entry
        ├─ ResourcePackageAccessor // GetPackage / 校验
        └─ ResourceInstanceTracker // 实例 GO ↔ Handle
        │
        ▼
YooAsset (Res Package)
```

### 3.2 文件布局

```
Assets/Scripts/HotPatch/Core/Resource/
├── ResourceManager.cs
├── ResHandle.cs
├── ResourceStats.cs
└── Internal/
    ├── ResourceEntry.cs
    ├── ResourceRegistry.cs
    ├── ResourcePackageAccessor.cs
    └── ResourceInstanceTracker.cs

Assets/Scripts/Editor/Resource/
└── ResourceDebugWindow.cs

Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/
└── ResourceInformationWindow.cs
```

### 3.3 对外 API

```csharp
ResHandle LoadAssetSync<T>(string location, string packageName = "Res");
UniTask<ResHandle> LoadAssetAsync<T>(string location, string packageName = "Res", CancellationToken ct = default);

GameObject InstantiateSync(string location, Transform parent = null, string packageName = "Res");
UniTask<GameObject> InstantiateAsync(string location, Transform parent = null, string packageName = "Res", CancellationToken ct = default);

void Release(ResHandle handle);
void ReleaseInstance(GameObject instance);

UniTask PreloadAsync(IReadOnlyList<string> locations, string packageName = "Res", CancellationToken ct = default);

bool IsLoaded(string location, string packageName = "Res");
int GetRefCount(string location, string packageName = "Res");
IReadOnlyList<ResourceStats> GetLoadedSnapshot();
```

**ResHandle：** Location、PackageName、Asset、IsValid；不暴露 AssetHandle。

**ResourceStats：** PackageName、Location、RefCount、AssetTypeName、InstanceCount。

### 3.4 引用计数与生命周期

- **Key：** `(packageName, location)`
- **Load：** 已存在则 RefCount++；否则新建 AssetHandle，RefCount=1
- **Release：** RefCount--；归零则 AssetHandle.Release() 并移除 Entry
- **Instantiate：** 先 Load 原型；ReleaseInstance 只 Destroy 实例，不减原型 RefCount
- **OnRelease：** Destroy 全部追踪实例 + Release 全部 Entry

### 3.5 预加载

`PreloadAsync`：顺序 Load 列表中 location；失败 LogError 并继续；Phase 1 无 IProgress。

### 3.6 调试工具

- Editor：`游戏框架/资源/资源管理器`（左栏列表 + 主区详情）
- GameDebugger：`Profiler/Resource`（只读）

### 3.7 错误处理

| 场景 | 行为 |
|------|------|
| 包不存在 / 加载失败 | LogError，无效 Handle |
| Instantiate 非 GameObject | LogError，null |
| Manager 未 Init | TryGetInstance + LogError |
| Release 无效 handle | LogWarning |

Phase 1 不向业务抛异常。

### 3.8 GameContext 集成

```csharp
AddGameManager<ResourceManager>(GameManagerName.ResourceManager);
```

文档：`DevRecord/ResourceManager.md`，更新 `FrameWork.md`、`GameCore.md`。

### 3.9 Phase 1 不做 & Phase 2 预留

| Phase 1 不做 | Phase 2 预留 |
|--------------|--------------|
| Scene API | GetFromPool / ReturnToPool + ObjectPoolManager |
| GameObject 池 | ConfigDataManager 迁移 |
| ConfigDataManager 迁移 | 低内存 / LRU |
| Preload IProgress | Warmup |

### 3.10 验收标准

1. Res 包 Sync/Async Load，RefCount 正确
2. Instantiate + ReleaseInstance 正常
3. PreloadAsync 后 IsLoaded 为 true
4. Release 归零无 Registry 残留
5. Editor + GameDebugger 可查看快照
6. GameContext 注册编译通过，OnRelease 无泄漏
7. `git diff --check` 通过
