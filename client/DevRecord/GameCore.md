# GameCore（启动与 Manager 生命周期）

客户端核心框架：Manager 注册/Init/Update/Release、启动加载队列、单例访问约定。源码位于 `Assets/Scripts/HotPatch/Core/Common`。

## 职责概览

- **GameInit**：Unity 入口 MonoBehaviour，创建 `GameCenter` 并驱动每帧 Update / 焦点 / 退出释放。
- **GameCenter**：顶层编排，持有 `GameContext` + `GameLoadCtrl`，定义默认启动任务。
- **GameContext**：Manager 注册表，通过 `SingleTool` 按 `GameManagerName` 顺序 Init，逆序 Release。
- **GameLoadCtrl + WorkQueue**：分帧顺序执行启动任务（如 LoadConfig），汇报进度并在完成后触发 `OnLaunchOver`。
- **GameSingleObject\<T\>**：各 Manager 单例基类，提供 `Instance` / `TryGetInstance` 与安全访问约定。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Common/GameInit.cs` | Unity 场景入口（Awake/Start/Update） |
| `Core/Common/GameCenter.cs` | 顶层生命周期与默认 `BuildLoadTasks` |
| `Core/Common/GameContext.cs` | Manager 注册与转发 Init/Update/Release |
| `Core/Common/GameLoadCtrl.cs` | 启动加载控制器 |
| `Core/Common/WorkQueue.cs` | 分帧任务队列 |
| `Core/Common/WorkTask.cs` | 单任务（同步 / 异步回调） |
| `Core/Common/SingleTool.cs` | Manager 数组管理与生命周期遍历 |
| `Core/Common/SingleCase.cs` | Manager 生命周期抽象基类 |
| `Core/Common/GameSingleObject.cs` | 带静态 Instance 的 Manager 基类 |
| `Core/Common/GameEnum.cs` | `GameManagerName` 枚举（顺序 = Init 顺序） |

## 架构简图

```
GameInit (MonoBehaviour)
    │
    └─ GameCenter
           ├─ GameContext ── SingleTool ── GameSingleObject<T>[] 
           │       │              │
           │       │              ├─ Init（正序）
           │       │              ├─ Update / OnApplicationFocus
           │       │              └─ Release（逆序）
           │       │
           │       └─ AddGameManager<T>(GameManagerName)
           │
           └─ GameLoadCtrl ── WorkQueue
                  │
                  ├─ BuildLoadTasks（UI、配表、画质、本地化、公告、输入）
                  ├─ StartLoad → 分帧 DoWork
                  └─ 完成 → GameContext.OnLaunchOver()
```

## Manager 分层（GameManagerName）

| 层级 | 枚举 | 当前状态 |
|------|------|----------|
| L0 基础设施 | EventManager, FsmManager, ObjectPoolManager, TimerManager, HttpManager, DownloadManager, ResourceManager | 已全部注册 |
| L1 运行时环境 | QualityManager, InputManager, CameraManager, ShaderManager | Quality、Input 已注册；Camera、Shader 未注册 |
| L2 数据与平台 | ConfigDataManager, LocalizationManager, SDKManager | Config、Localization 已注册；SDK 未注册 |
| L3 表现与交互 | ScenesManager, AudioManager, UIManager, NetWorkManager | Scene、UI、NetWork 已注册；Audio 未注册 |
| L4 业务层 | ControllerManager, AnnouncementManager, NotificationManager | Controller、Announcement 已注册（RedDotCtrl 与 RedDotModel 由 ControllerManager 托管）；Notification 未注册 |

**顺序纪律**：`GameManagerName` 枚举顺序即 `SingleTool.Init` 顺序；`Release` 逆序。新增 Manager 必须插入正确层级位置。

## 启动流程

1. **GameInit.Start**：创建 `GameCenter`，传入进度回调（更新 `InitialCtrl` 加载 UI）。
2. **GameCenter 构造**：
   - `new GameContext(this)` → `RegisterGameManagers()` → `SingleTool.Init()`（各 Manager `OnInit`）。
   - `new GameLoadCtrl(...)` → `StartGame()` → `WorkQueue.StartLoad`。
3. **每帧 GameCenter.Update**：先 `GameContext.Update`（各 Manager `OnUpdate`），再 `GameLoadCtrl.Update`（推进 WorkQueue）。
4. **WorkQueue 全部完成**：`GameContext.OnLaunchOver()`（各 Manager `OnLaunchOver`）。
5. **退出/销毁**：`GameCenter.Release()` → LoadCtrl Release → Context Release（Manager 逆序释放）。

### 默认启动任务

```csharp
// GameCenter.BuildLoadTasks
queue.AddTask(UIManager.Instance.Load, "LoadUi");
queue.AddTask(ConfigDataManager.Instance.Load, "LoadConfig");
queue.AddTask(QualityManager.Instance.Load, "LoadQuality");
queue.AddTask(LocalizationManager.Instance.Load, "LoadLocalization");
queue.AddTask(AnnouncementManager.Instance.Load, "LoadAnnouncement");
queue.AddTask(InputManager.Instance.Load, "LoadInput");
```

扩展启动任务：构造 `GameCenter` 时传入自定义 `Action<WorkQueue> buildLoadTasks`，或在子类/后续改造中扩展 `BuildLoadTasks`。

## WorkQueue 约定

| 能力 | 说明 |
|------|------|
| `AddTask(Action, name)` | 同步任务，单次 `DoWork` 完成 |
| `AddTask(Action<Action>, name)` | 异步任务，需回调 `FinishWork` |
| `StartLoad` 后 | 不可再 `AddTask`，否则 LogError |
| 异常隔离 | 单任务异常会 LogError 并跳过，避免队列卡死 |
| 进度 | `completedCount / totalCount`，回调 `(float progress, string taskName)` |

## 对外 API 要点

### GameContext

```csharp
GameCenter Center { get; }
void Init();
void Update();
void Release();
void OnApplicationFocus(bool focus);
void OnLaunchOver();
void AddGameManager<TSingleCase>(GameManagerName name)
    where TSingleCase : GameSingleObject<TSingleCase>, new();
```

### GameSingleObject\<T\>

```csharp
static T Instance { get; }           // Init 前 / Release 后访问会 LogError
static bool TryGetInstance(out T instance);
GameCenter Center { get; }            // 通过 Context 访问
```

### 新增 Manager Checklist

1. 在 `GameManagerName` 正确层级插入枚举值（Init 顺序）。
2. 继承 `GameSingleObject<TSelf>`，实现 `OnInit` / `OnUpdate` / `OnRelease`。
3. 在 `GameContext.RegisterGameManagers()` 中 `AddGameManager<T>(...)`。
4. 需要启动加载的任务加入 `GameCenter.BuildLoadTasks`（或自定义 buildLoadTasks）。
5. 若依赖 EventManager，在 `OnInit` 中 RegisterEvent，在 `OnRelease` 中 UnregisterEvent(this)。
6. 流程/AI 状态机使用 `FsmManager.Instance.CreateFsm`，业务结束或 Owner 销毁时 `DestroyFsm`。

## 与 Patch 层衔接

Patch 负责资源包初始化、热更下载与 HybridCLR 加载，最终进入 `GameApp` 场景。详见 [Patch.md](Patch.md)。

- **InitialCtrl**：Patch 阶段加载 UI；`GameInit.Start` 将 `GameCenter` 进度映射到 `InitialCtrl.SetProgress` / `SetLoadTitle`，StartGame 完成后 `Dispose`。
- Patch 完成进入 HotPatch 场景后，`GameInit` 才开始驱动 GameCore 生命周期。

## 已知注意点

- `SingleTool.AddSingle` 同索引重复注册会 LogWarning 并覆盖。
- `SingleCase` / `SingleTool` 各生命周期方法均有 try-catch，单个 Manager 异常不阻断其他 Manager。
- 当前已注册：EventManager、FsmManager、ObjectPoolManager、HttpManager、ResourceManager、ConfigDataManager；其余 `GameManagerName` 在 `RegisterGameManagers` 中注释预留，按需取消注释即可接入。
- `GameContext` 继承空基类 `SingleContext`，便于未来扩展上下文类型。

## 参考

- 热更新启动：[Patch.md](Patch.md)
- 事件系统：[EventManager.md](EventManager.md)
- 有限状态机：[FsmManager.md](FsmManager.md)
- 对象池：[ObjectPoolManager.md](ObjectPoolManager.md)
- HTTP 请求：[HttpManager.md](HttpManager.md)
- 配表加载：[ConfigDataManager.md](ConfigDataManager.md)
