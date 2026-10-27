# ObjectPoolManager

客户端 C# 对象池管理器，用于复用高频临时对象、减少 GC。源码位于 `Assets/Scripts/HotPatch/Core/ObjectPool`。对外唯一入口：`ObjectPoolManager.Instance`（继承 `GameSingleObject<ObjectPoolManager>`）。

> GameObject 池已在 Phase 2 接入；当前支持懒创建 GetGameObject / ReleaseGameObject，依赖 ResourceManager 加载 Prefab。

## 职责概览

- 按 **name** 注册多个独立 C# 对象池；GameObject 池**懒创建**（首次 `GetGameObject` 传 location）。
- 提供 **Get / Release**（C#）与 **GetGameObject / ReleaseGameObject**（GameObject）。
- 可选 **IPoolable** 生命周期 + create/reset/destroy 回调。
- 空闲池超出 **Capacity** 时拒绝入池并 Destroy + LogWarning。
- Play Mode 调试：Editor 窗口 + GameDebugger 浮窗面板。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/ObjectPool/ObjectPoolManager.cs` | 对外唯一入口 |
| `Core/ObjectPool/IObjectPool.cs` | 池只读统计接口 |
| `Core/ObjectPool/IPoolable.cs` | 可选生命周期接口（OnGet / OnRelease） |
| `Core/ObjectPool/ObjectPoolConfig.cs` | 创建参数（Capacity） |
| `Core/ObjectPool/ObjectPoolStats.cs` | 快照与操作记录 DTO |
| `Core/ObjectPool/Internal/ClassObjectPool.cs` | 泛型 C# 池实现 |
| `Core/ObjectPool/Internal/GameObjectObjectPool.cs` | GameObject 池（ResHandle + 实例栈） |
| `Core/ObjectPool/Internal/ObjectPoolRegistry.cs` | name → pool 注册表 |
| `Core/ObjectPool/Internal/ObjectPoolDebugRecorder.cs` | Get/Release 操作历史 |
| `Editor/ObjectPool/ObjectPoolDebugWindow.cs` | Editor 调试窗口 |

## 架构简图

```
业务 ──CreateClassPool / GetGameObject──▶ ObjectPoolManager
                                              │
                                              ├─ [ObjectPoolRoot] (DontDestroyOnLoad)
                                              └─ ObjectPoolRegistry
                                                     ├─ ClassObjectPool<T>
                                                     └─ GameObjectObjectPool ──▶ ResourceManager (Prefab RefCount)

GetGameObject ──▶ Pop 或 Instantiate(prefab) ──▶ SetActive(true) + IPoolable.OnGet
ReleaseGameObject ──▶ OnRelease ──▶ SetActive(false) + 挂 PoolRoot/{name}
```

## 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` 中 L0，紧随 FsmManager：
  `AddGameManager<ObjectPoolManager>(GameManagerName.ObjectPoolManager)`
- Init：ObjectPoolManager 就绪后可 CreateClassPool。
- Release：DestroyAllPools，销毁全部空闲与仍标记使用中的对象。

## 对外 API

```csharp
// 创建
bool CreateClassPool<T>(string name, ObjectPoolConfig config,
    Func<T> createFunc, Action<T> resetAction = null, Action<T> destroyAction = null)
    where T : class;

// 使用
T Get<T>(string name) where T : class;
void Release<T>(string name, T obj) where T : class;
void Release(string name, object obj);

// GameObject 池（懒创建，首次需 location）
GameObject GetGameObject(string name, string location = null, string packageName = ResourceManager.DefaultPackageName);
void ReleaseGameObject(string name, GameObject instance);
bool DestroyPool(string name);
void DestroyAllPools();

// 调试
IReadOnlyList<ObjectPoolStats> GetPoolSnapshot();
IReadOnlyList<ObjectPoolOperationRecord> GetOperationHistory();
int PoolCount { get; }
```

## 配置

| 字段 | 默认 | 说明 |
|------|------|------|
| Capacity | 16 | 空闲栈上限；Release 时超出则 Destroy 并 LogWarning |

## 使用示例

```csharp
ObjectPoolManager.Instance.CreateClassPool<StringBuilder>("StringBuilder", new ObjectPoolConfig { Capacity = 8 },
    () => new StringBuilder(64),
    sb => sb.Clear());

var sb = ObjectPoolManager.Instance.Get<StringBuilder>("StringBuilder");
// ... use sb ...
ObjectPoolManager.Instance.Release("StringBuilder", sb);

// GameObject 池
var btn = ObjectPoolManager.Instance.GetGameObject("ui_common_btn", "UI/CommonBtn");
// ... use btn ...
ObjectPoolManager.Instance.ReleaseGameObject("ui_common_btn", btn);
// 后续 Get 可省略 location
var btn2 = ObjectPoolManager.Instance.GetGameObject("ui_common_btn");
```

### IPoolable（可选）

```csharp
public sealed class BulletData : IPoolable
{
    public int Id;

    public void OnGet() { }

    public void OnRelease()
    {
        Id = 0;
    }
}
```

## 调试工具

| 入口 | 路径 |
|------|------|
| Editor 窗口 | **游戏框架 → 对象池 → 对象池管理器** |
| 运行时浮窗 | GameDebugger → **Profiler/Object Pool** |

## 使用规范

### 适用

- 高频临时 C# 对象（战斗数据、StringBuilder、List 包装类等）
- 同帧或短生命周期、可 Reset 的类型

### 不适用

| 场景 | 应使用 |
|------|--------|
| GameObject / Prefab | `GetGameObject` / `ReleaseGameObject`（懒创建，依赖 ResourceManager） |
| 低频 / 长生命周期 | 直接 new |
| 不可 Reset 的复杂状态 | 避免池化 |

### 反模式（禁止）

1. 各模块自建 Dictionary 池绕过 ObjectPoolManager
2. Get 后长期持有不 Release
3. Release 后仍使用对象
4. 对非本池对象或重复 Release（会 LogError）
5. 池化带 UnityEngine.Object 强引用且不在 OnRelease/reset 中清理

## 后续计划（Phase 3+）

- ExpireTime / AutoReleaseInterval
- Warmup、AllowMultiSpawn
- 懒创建时可选自定义 ObjectPoolConfig / parentOverride

## 已知注意点

- 第一版不做预加载 Warmup。
- DestroyPool / OnRelease 时若仍有 InUse 对象会 LogWarning 并强制 Destroy。
- 退出时 Init 逆序 Release：ResourceManager 先于 ObjectPoolManager 释放；池 Destroy 时若 ResourceManager 已不可用则跳过 Prefab Release（ResourceManager 已 ReleaseAll）。
- `ObjectPoolDebugRecorder` 依赖 `UnityEngine.Time`（仅运行时统计）。
