# GameObject 对象池（ObjectPoolManager × ResourceManager）设计规格

> 日期：2026-08-27  
> 状态：已审阅  
> 关联计划：`docs/superpowers/plans/2026-08-27-gameobject-pool.md`（实现后补充）

---

## 1. 设计原因

### 1.1 背景与目标

ResourceManager Phase 1 已提供 Prefab Load/Instantiate（RefCount），但每次 `InstantiateSync` 都新建实例，高频 UI/特效场景 GC 与 Instantiate 开销大。ObjectPoolManager Phase 1 仅支持 C# 类池；DevRecord 规划 Phase 2 为 GameObject 池并依赖 ResourceManager。

**目标：** 在 ObjectPoolManager 上扩展 GameObject 懒创建池，Prefab 原型由 ResourceManager 引用计数管理，实例 Get/Release 复用。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| API 入口 | 仅 ObjectPoolManager | 与 CreateClassPool/Get/Release 统一；避免双 Manager 入口 |
| 池创建 | 懒创建 | 业务无需预注册；首次 Get 传 location 即可 |
| 池 Key | name 唯一 | 简单；同名不同 Prefab 用不同 name |
| Prefab 生命周期 | ResourceManager Load/Release | 复用 Phase 1 RefCount；池 Destroy 时 Release |
| 实例 Get | 不走 InstantiateSync | 避免 InstanceTracker 误登记；栈内复用或 Object.Instantiate(prefab) |
| Release 行为 | SetActive(false) + 挂 PoolRoot 子节点 | 隐藏且层级清晰；Get 时 SetActive(true) |
| 懒创建配置 | 默认 Capacity=16 | YAGNI；与 ClassObjectPool 默认一致 |
| 内部结构 | 专用 GameObjectObjectPool + ResHandle | 与 ClassObjectPool 并行；Prefab 释放对称 |

### 1.3 边界

| 负责 | 不负责 |
|------|--------|
| GameObject 实例 Get/Release/Destroy | Warmup、ExpireTime、AllowMultiSpawn |
| 全局 PoolRoot + 每池子节点 parent | ResourceManager 新增 GetFromPool 封装 |
| 池 Destroy 时 Release Prefab RefCount | 修改 Patch / Scene 加载 |

**Init 顺序：** ObjectPoolManager 仍早于 ResourceManager；`GetGameObject` 在运行时调用，两者均已 Init。

### 1.4 参考

- `DevRecord/ObjectPoolManager.md` Phase 2 规划
- `DevRecord/ResourceManager.md` Phase 2 预留
- `ClassObjectPool.cs`、`ResourceManager.cs`

---

## 2. 问答记录

| # | 问题 | 用户选择 |
|---|------|----------|
| 0 | 启用 Superpowers 完整流程 | 是 |
| 1 | 设计方向（ObjectPoolManager 扩展 + ResourceManager Prefab） | 认可 |
| 2 | API 入口 | 仅 ObjectPoolManager |
| 3 | 池创建方式 | 懒创建 |
| 4 | 池 Key 规则 | name 唯一；首次 Get 需 location |
| 5 | Release 行为 | SetActive(false) + 挂 PoolRoot |
| 6 | 懒创建配置 | 默认 ObjectPoolConfig Capacity=16 |
| 7 | 内部实现 | 专用 GameObjectObjectPool + ResHandle |
| 8 | 最终确认 | 写入设计文档并实现 |

---

## 3. 设计规格

### 3.1 架构

```
业务 ──GetGameObject / ReleaseGameObject──▶ ObjectPoolManager
                                              │
                                              ├─ PoolRoot (DontDestroyOnLoad)
                                              └─ GameObjectObjectPool (per name)
                                                     │
                                    Load Prefab ─────▼ ResourceManager (RefCount)
                                    Instantiate / 复用栈内实例
```

### 3.2 文件变更

```
Assets/Scripts/HotPatch/Core/ObjectPool/
├── ObjectPoolManager.cs              // + PoolRoot, GetGameObject, ReleaseGameObject
└── Internal/
    ├── GameObjectObjectPool.cs       // 新增
    └── ObjectPoolRegistry.cs         // + TryGetOrCreateGameObjectPool

DevRecord/ObjectPoolManager.md        // 更新 Phase 2 已实现部分
DevRecord/ResourceManager.md          // 更新 Phase 2 联动说明
```

### 3.3 对外 API

```csharp
// 首次调用必须传 location；池已存在时 location 可省略
GameObject GetGameObject(string name, string location = null, string packageName = ResourceManager.DefaultPackageName);

void ReleaseGameObject(string name, GameObject instance);
```

既有 `Get<T>` / `Release<T>` 仍仅用于 ClassPool；GameObject 池使用专用方法避免与 `ClassObjectPool<GameObject>` 混淆。

### 3.4 GameObjectObjectPool 行为

**懒创建（Registry）：**
1. name 已存在且为 GameObjectObjectPool → 直接返回
2. name 已存在但类型不符 → LogError
3. name 不存在且 location 为空 → LogError
4. 否则 `ResourceManager.LoadAssetSync<GameObject>(location)` → 创建池，parent 为 `PoolRoot/{name}`

**Get：**
1. 栈 Pop 或 `Object.Instantiate(prefab, poolParent)`
2. `SetActive(true)`；对 `GetComponentsInChildren<IPoolable>(true)` 调用 `OnGet`

**Release：**
1. 校验 in-use；`OnRelease` + 可选 reset（Phase 2 无自定义 reset，仅 deactivate）
2. `SetActive(false)`；`transform.SetParent(poolParent, false)`
3. 超 Capacity → Destroy 实例（**不** Release Prefab RefCount）

**Destroy（DestroyPool / OnRelease）：**
1. Destroy 全部 unused + in-use 实例
2. `ResourceManager.Release(_prefabHandle)`

### 3.5 ObjectPoolManager 生命周期

- **OnInit：** 创建 `[ObjectPoolRoot]` + DontDestroyOnLoad
- **OnRelease：** DestroyAllPools → Destroy PoolRoot

### 3.6 调试

现有 `ObjectPoolDebugWindow` / `ObjectPoolInformationWindow` 通过 `IObjectPoolInternal` 快照自动展示 GameObject 池（ObjectTypeName = GameObject）。

### 3.7 验收标准

1. 首次 `GetGameObject("ui_btn", "UI/CommonBtn")` 创建池并返回实例
2. Release 后再 Get 复用同一实例（非新 Instantiate）
3. RefCount：Load 后 ≥1；DestroyPool 后归零
4. 超 Capacity Release 销毁多余实例
5. ObjectPoolManager OnRelease 无泄漏 Log
6. `git diff --check` 通过
