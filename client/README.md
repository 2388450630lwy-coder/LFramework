# 客户端技术说明

[返回框架首页](../README.md) · [启动流程](#从启动到进游戏) · [模块注册](#注册顺序) · [界面导航](#uimanager) · [业务分层](#怎么分层) · [编辑器窗口](#编辑器窗口)

Unity 6 客户端由 Patch 负责资源与程序集更新，HotPatch 负责运行时框架和业务逻辑。阅读源码可从 [GameCenter](Assets/Scripts/HotPatch/Core/Common/GameCenter.cs) 的启动队列和 [GameContext](Assets/Scripts/HotPatch/Core/Common/GameContext.cs) 的管理器注册表开始。

引擎版本：**Unity 6000.4.2f1**（从 2022.3 迁入）。脚本运行时：**NET Standard 2.1**。

## 技术栈

| 组件 | 版本 / 位置 | 做什么 |
|------|-------------|--------|
| HybridCLR | `com.code-philosophy.hybridclr` | IL2CPP 下加载热更程序集。Patch 是 AOT，HotPatch 进热更 DLL |
| YooAsset | `com.tuyoogame.yooasset` 2.3.18 | 收集、构建、运行时加载 AssetBundle。三个包：Res、Table、DLL |
| Luban | `Tables/Tools/Luban/Luban.dll` | Excel 打成 C# 和 JSON。仓库导表脚本使用 .NET 10 SDK，版本策略见 [global.json](../global.json) |
| UniTask | 包内 | 异步。HTTP、下载、场景、资源加载使用 |
| Fantasy | Gate 长连接 | TCP 连 Gate，登录 RPC。协议在 `HotPatch/Network/Generate`，不要手改 |
| GameLogger | `Assets/Scripts/ThirdParty/GameLogger` | 按通道过滤的日志 |
| GameDebugger | `Assets/Scripts/ThirdParty/GameDebugger` | 运行时浮窗和编辑器调试窗口 |

## 目录

```
client/
├── Assets/
│   ├── Scripts/
│   │   ├── Patch/                 # AOT。热更流程，不能只靠热更 DLL 替换
│   │   │   ├── Procedure/         # Launch → StartGame 状态机
│   │   │   ├── Settings/          # PatchSettings、CDN、程序集列表
│   │   │   └── InitialCtrl/       # 启动进度条和热更弹窗
│   │   ├── HotPatch/
│   │   │   ├── Core/              # GameCore 与各 Manager
│   │   │   ├── GamePlay/          # Model、Service、UIModule、GUI
│   │   │   ├── Network/Generate/  # 导出的网络协议
│   │   │   └── Tables/            # Luban 生成的表代码
│   │   ├── Editor/                # Luban、事件、状态图、日志等编辑器窗口
│   │   └── ThirdParty/            # GameLogger、GameDebugger、UI 控件
│   ├── GameRes/
│   │   ├── Art/                   # Res 包源资源
│   │   ├── Table/                 # Luban 打出的 JSON，进 Table 包
│   │   └── DLL/                   # 热更与 AOT 元数据 .bytes，进 DLL 包
│   ├── Resources/PatchSettings/   # PatchSettings、YooAsset Collector
│   └── HybridCLRGenerate/         # link.xml、AOT 泛型引用，由 HybridCLR 插件生成
├── Packages/manifest.json
├── yoo/                           # YooAsset 运行时缓存，本地产物
└── Bundles/                       # 本地构建 / Simulate 输出

../Tables/                         # 与 client 同级，不是 Unity 资源
├── Excel/Data/                    # 业务 xlsx、__tables__、__beans__、__enums__
├── Excel/luban.conf
├── Excel/gen.bat                  # 命令行打表，不跑 Unity 后处理
└── Tools/Luban/Luban.dll
```

协议源位于仓库根目录下的 [Tools/NetworkProtocol](../Tools/NetworkProtocol)。Unity 菜单 **游戏框架 → 服务器 → 服务器工具 → 导出协议**，或运行 `Tools/export-protocol.bat`。

## 程序集边界

| 程序集 | 位置 | 热更 |
|--------|------|------|
| Patch | `Assets/Scripts/Patch/Patch.asmdef` | 否。改 Procedure、PatchSettings 读取、HybridCLR 加载都要重新打母包 |
| HotPatch | `Assets/Scripts/HotPatch`，当前主热更程序集是 `Assembly-CSharp.dll` | 是 |
| GameDebugger | `GameDebugger.asmdef` / `GameDebugger.Editor.asmdef` | 视 `PatchHybridConfig` 的热更列表 |

`PatchHybridConfig`（挂在 PatchSettings 上）列出：

- `HotUpdateAssemblies`：要 `Assembly.Load` 的热更 DLL
- `AOTMetaAssemblies`：真机补充元数据
- `LogicMainDllName`：主逻辑程序集名

DLL 从 **DLL** 包加载，地址是程序集名加 `.bytes`。

## 从启动到进游戏

入口场景是 Launcher。`ProcedureProcess` 驱动 Patch，全程共用 `InitialCtrl` 的进度条（`UI_HotfixLoading`）。

| 顺序 | Procedure | 行为 |
|------|-----------|------|
| 1 | Launch | `targetFrameRate = 60`，切 Splash |
| 2 | Splash | `InitialCtrl.Initialize()`。Splash 动画目前是占位，直接进下一步 |
| 3 | InitPackage | `YooAssets.Initialize()`，按 `ResPackageNames` 初始化 Res、Table、DLL。失败弹窗可重试 |
| 4 | UpdateVersion | 各包请求远端版本 |
| 5 | UpdateManifest | 更新资源清单 |
| 6 | CreateDownloader | 创建 YooAsset 下载器 |
| 7 | DownloadFile | 下载差异文件 |
| 8 | DownloadOver | 下载结束 |
| 9 | ClearCache | 清无用缓存 |
| 10 | LoadAssembly | 加载热更 DLL |
| 11 | StartGame | 从 Res 包加载 `GameApp`，`InitialCtrl.Dispose()` |

切换用 `ProcedureProcess.ChangeProcedure<T>`：先 Exit 当前节点，再 Execute 下一节点，并 `InitialCtrl.ResetLoading()`。切换时会把进度打满，各节点自己再写标题和进度。

`PatchSettings` 在 `Resources/PatchSettings/PatchSettings`，创建菜单 **Patch → PatchSettings**。

`PatchServerTypeEnum`：

| 值 | 模式 | 行为 |
|----|------|------|
| Editor | EditorSimulateMode | 本地 SimulateBuild，不走 CDN |
| Intranet / Extranet / Formal | HostPlayMode | 内置包 + 缓存，按 CDN 拉差异 |
| None | 未配置 | 不要用来跑 |

CDN 路径：`{CDN基址}/{packageName}/{Platform}/{fileName}`。Platform 示例：`Windows64`、`Android`、`IOS`、`MacOS`。四套地址写在 `PatchResourcesConfig`：Editor、Inner、Extra、Formal。默认包名 `Res`、`Table`、`DLL`，首场景名 `GameApp`。StartGame 把 `ResPackageNames` 第一项设为 YooAsset 默认包，第一项必须是 Res。

LoadAssembly：

- 编辑器，或未启用 HybridCLR：从已加载域取主逻辑程序集。
- 真机且启用 HybridCLR：先对每个 AOT 元数据 DLL 调 `RuntimeApi.LoadMetadataForAOTAssembly`（SuperSet），再 `Assembly.Load` 热更 bytes。

热更失败弹窗的两个按钮是 **重试** 和 **退出**。文案在 Patch 自己的多语言表里，不走后面的 `LocalizationManager`。

Patch 只负责「三包就绪 + DLL 加载 + 进入 GameApp」。`GameInit` 在 HotPatch 场景里才创建 `GameCenter`。

## GameCore

源码在 `Assets/Scripts/HotPatch/Core/Common`。

```
GameInit（MonoBehaviour）
    └─ GameCenter
           ├─ GameContext → SingleTool → 各 Manager
           │     Init 按 GameManagerName 正序
           │     Release 逆序
           └─ GameLoadCtrl → WorkQueue
                 分帧执行启动任务
                 全部完成后 GameContext.OnLaunchOver()
```

每帧先 `GameContext.Update`（各 Manager `OnUpdate`），再推进 WorkQueue。退出时先释放加载控制器，再逆序释放 Manager。单个 Manager 的 Init / Update / Release 有 try-catch，一个失败不挡住其余 Manager。同一枚举重复 `AddSingle` 会警告并覆盖。

`GameSingleObject<T>.Instance` 在 Init 前或 Release 后访问会打错误日志。不确定生命周期时用 `TryGetInstance`。

默认启动任务（`GameCenter.BuildLoadTasks`），按这个顺序：

```csharp
queue.AddTask(UIManager.Instance.Load, "LoadUi");
queue.AddTask(ConfigDataManager.Instance.Load, "LoadConfig");
queue.AddTask(QualityManager.Instance.Load, "LoadQuality");
queue.AddTask(LocalizationManager.Instance.Load, "LoadLocalization");
queue.AddTask(AnnouncementManager.Instance.Load, "LoadAnnouncement");
queue.AddTask(InputManager.Instance.Load, "LoadInput");
```

构造 `GameCenter` 时可以传入自定义 `Action<WorkQueue>` 替换这组任务。`StartLoad` 之后不能再 `AddTask`。同步任务一次 `DoWork` 完成；异步任务收到 `Action` 回调，做完必须调用它。单个任务抛错会打日志并跳过，队列不会卡死。进度是 `completedCount / totalCount`，回调 `(progress, taskName)`，显示在 Patch 那条进度条上，直到 StartGame 里 `InitialCtrl.Dispose()`。

队列完成后，`GameLoadCtrl` 打开登录页。收到该页的 `UIModuleShownEvent` 后，它尝试显示已准备好的公告，再关闭加载遮罩。

### 注册顺序

`GameManagerName` 的枚举值就是 Init 顺序。新增 Manager 插到对应层，并在 `GameContext.RegisterGameManagers` 里 `AddGameManager<T>`。

| 层 | 已注册 | 枚举已留、代码未注册 |
|----|--------|----------------------|
| L0 基础设施 | Event、Fsm、ObjectPool、Timer、Http、Download、Resource | |
| L1 运行时环境 | Quality、Input | Camera、Shader |
| L2 数据 | Config、Localization | SDK |
| L3 表现 | Scenes、UI、NetWork | Audio |
| L4 业务 | Controller、Announcement | Notification |

依赖事件的 Manager 在 `OnInit` 里 `RegisterEvent`，在 `OnRelease` 里 `UnregisterEvent(this)`。EventManager 最先 Init、最后 Clear。

## L0 基础设施

### EventManager

`Assets/Scripts/HotPatch/Core/Event`。模块之间用它通信，不要互相拿引用硬调。

两条通道：

- 强类型 `TEvent`：业务和 UI 用这个。`RegisterEvent` / `RegisterEventOnce` / `BroadcastEvent`，可带 owner 和 priority。
- 整型 `GameEventId`：L0 / L1 系统事件，参数是 `GameEventArgs`。

广播经过 Middleware。编辑器和开发环境默认有日志和零订阅告警。注销可以按单条 handler，也可以 `UnregisterEvent(owner)` 一次摘掉该对象的全部订阅。不要在 Update 里反复注册。

### FsmManager

`Core/Fsm`。流程和实体 AI 用它，不用于 Patch 那套 Procedure（Procedure 是 AOT 自己的状态机）。

- `CreateFsm`，按 Owner 类型加名字唯一。结束或 Owner 销毁时 `DestroyFsm`。
- 状态生命周期：`OnInit` / `OnEnter` / `OnUpdate` / `OnLeave` / `OnDestroy`。
- 主路径是 `ChangeState<T>()`。`AddTransition` 做条件自动切换，同一帧最多自动切一次。
- `CompositeFsmState` 可嵌套，深度上限 8。
- 黑板：`SetData` / `GetData` / `TryGetData`。支持 Pause / Resume。每帧由 Manager Tick。

菜单 **游戏框架/状态机/状态图编辑器** 用 GraphView 排层级和简单条件。复杂行为仍写在状态类里。

### ObjectPoolManager

`Core/ObjectPool`。按名字管理多个池。

- C# 对象：`CreateClassPool`、`Get`、`Release`。可选 `IPoolable`（`OnGet` / `OnRelease`）。
- GameObject：首次 `GetGameObject` 时按 location 懒创建，经 ResourceManager 加载 Prefab。`ReleaseGameObject` 归还。根节点 `ObjectPoolRoot` 跨场景保留。
- 空闲数量超过 `Capacity` 时不再入池，直接 Destroy 并打警告。

不要把每帧 new 的大对象、或者带外部生命周期的 Manager 放进池。

### TimerManager

`Core/Timer`。在 `OnUpdate` 里推进，不用协程。

- `AddDelay`：可选择不受 `timeScale` 影响。
- `AddLoop`：`repeatCount < 0` 时一直重复。
- `AddFrameDelay`：按帧。
- `Remove(timerId)`、`RemoveByOwner(owner)`、`RemoveAll`。Release 时清空。

UI 模块延迟销毁用带 owner 的计时器，模块真正销毁时按 owner 取消。

### HttpManager

`Core/Http`。运行时 REST，`UnityWebRequest` + UniTask。热更包下载不走这里。

- 异步：`GetAsync` / `PostAsync` / `PostJsonAsync` / `PutAsync` / `DeleteAsync`，返回 `HttpResponse`。
- 回调：`Get` / `Post` / `PostJson`，返回 `HttpRequestHandle`，用 `Cancel(requestId)` 取消。
- 默认最多 6 路并发，超出排队，`OnUpdate` 调度。`SetMaxConcurrentRequests` 可改。
- `SetBaseUrl`、`SetDefaultHeader` / `RemoveDefaultHeader`。
- `CancelAll` 在 Release 时调用。`ActiveRequestCount` / `PendingRequestCount` 可观察。

`HttpResponse.IsSuccess` 为 false 时看 `Body` 和失败信息。不要在业务里直接 new `UnityWebRequest`。

### DownloadManager

`Core/Download`。普通文件下载队列，同样基于 `UnityWebRequest`。YooAsset 热更下载不走这里。

- `DownloadFileAsync` 返回 `UniTask<DownloadResult>`。
- `DownloadFile` 走回调并返回 `DownloadHandle`。
- 默认最多 3 路（`DefaultMaxConcurrentDownloads`），`SetMaxConcurrentDownloads` 可改。
- `Cancel` / `CancelAll`。Release 时取消全部。

### ResourceManager

`Core/Resource`。HotPatch 对 **Res** 包的门面。它不初始化 YooAsset，包必须已经由 Patch Init 好。配表走 Table 包，不经过这个类。

```csharp
ResHandle LoadAssetSync<T>(string location, string packageName = "Res");
UniTask<ResHandle> LoadAssetAsync<T>(string location, string packageName = "Res", CancellationToken ct = default);
GameObject InstantiateSync(string location, Transform parent = null, string packageName = "Res");
UniTask<GameObject> InstantiateAsync(string location, Transform parent = null, string packageName = "Res", CancellationToken ct = default);
void Release(ResHandle handle);
void ReleaseInstance(GameObject instance);
UniTask PreloadAsync(IReadOnlyList<string> locations, string packageName = "Res", CancellationToken ct = default);
```

同一 location 引用计数。`Release` 把计数减到 0 才真正还回 YooAsset。实例由 `ResourceInstanceTracker` 跟踪，Manager Release 时销毁全部实例并释放句柄。释放后不要再碰 `AssetHandle.Status`，句柄内部用已释放标记挡住这次访问，避免退出时 YooAsset 对已释放图集打警告。

`IsLoaded`、`GetRefCount`、`GetLoadedSnapshot` 给调试用。编辑器窗口和 GameDebugger 都有资源面板。

## L1 运行时环境

### QualityManager

`Core/Quality`。六档 `QualityTier`（0～5），和六份独立 URP Asset 一一对应：`Settings/URP/URP_Asset_Tier0` 到 `Tier5`。Tier0～2 用 `URP_Renderer_Mobile`，Tier3～5 用 `URP_Renderer_PC`。切档只调 `QualitySettings.SetQualityLevel`，不克隆、不改 ScriptableObject。

- `OnInit`（Phase A）：读 PlayerPrefs，再用代码里的 CPU / 内存 / GPU 规则给一个能用的档。
- 配表加载后（Phase B，听 `ConfigLoadedEvent`）：读 Luban 的档位和 GPU 白名单。自动模式会按表重算。
- 变更广播 `QualityChangedEvent`。

常用 API：`CurrentTier`、`IsAutoQuality`、`DetectRecommendedTier`、`SetAutoQuality`、`SetQuality`、`SetTargetFrameRate`。`SetRenderScale` 目前被忽略，渲染比例绑在对应档的 URP Asset 上。调试面板在 GameDebugger 的 Information / Other / Quality。

相关表：`GlobalData.xlsx`（含默认帧率等静态项）、`QualityTier.xlsx`、`GpuProfile.xlsx`。

### InputManager

`Core/Input`。基于 Unity Input System。启动任务名 `LoadInput`。

- 读取：`GetVector2`、`GetAxis1D`、`IsPressed`、`WasPressedThisFrame`、`WasReleasedThisFrame`、`GetHoldDuration`、`GetSnapshot`。
- 上下文栈：`PushContext` / `PopContext` / `ReplaceTopContext`，按优先级决定谁吃输入。
- 屏蔽：`PushBlocker` / `PopBlocker`，以及 `SetGlobalInputEnabled`。
- 设备：键鼠、手柄、移动端。`SetMobileControlUIVisible` 控制虚拟摇杆。
- 回调：`RegisterAction` / `UnregisterAction`。`MatchInputSequence` 匹配按键序列。

玩法进入时 Push 自己的上下文和屏蔽，退出时成对 Pop。

## L2 数据

### ConfigDataManager

`Core/Config`。启动任务 `LoadConfig`，从 **Table** 包同步加载 JSON，构建 `cfg.Tables`。完成后 `IsLoaded = true`，广播 `ConfigLoadedEvent` 和 `GameEventId.ConfigLoadComplete`。Release 时清空表并释放 YooAsset 句柄。

```csharp
void Load(Action onComplete);   // 已加载则直接回调
bool IsLoaded { get; }
// ConfigDataManager.g.cs 生成，例如：
TbItem TbItem { get; }
TbReward TbReward { get; }
```

业务在 `IsLoaded` 之后访问，例如 `ConfigDataManager.Instance.TbItem.Get(1001)`。全局静态项用 `Game.Core.GlobalData` 的字段，例如 `GlobalData.QualityDefaultTargetFps`。这些字段在 Load 成功后赋值，Release 时重置，不是 const，也不要拿来存运行时状态。

打表命令（编辑器和 `Tables/Excel/gen.bat` 相同）：

```text
dotnet Tables/Tools/Luban/Luban.dll
  -t client
  -c cs-simple-json
  -d json
  --conf Tables/Excel/luban.conf
  -x outputCodeDir=Assets/Scripts/HotPatch/Tables
  -x outputDataDir=Assets/GameRes/Table
```

编辑器打表成功后还会跑 `LubanConfigCodegen`（生成 `ConfigDataManager.g.cs`）和 `LubanGlobalDataCodegen`（生成 `GlobalData.g.cs`）。命令行 `gen.bat` 只跑 Luban，不跑这两步后处理。只改 GlobalData 的 Value 可以只更新 JSON；新增、改名、改类型必须走编辑器一键打表并重新编译。

Excel 行约定沿用 Luban：`##var`、`##type`、`##group`、`##comment`，数据从后面的行开始。表要在 `Tables/Excel/Data/__tables__.xlsx` 注册，分组用客户端 `c`。新 Bean / Enum 改 `__beans__.xlsx` / `__enums__.xlsx`。JSON 文件名小写，例如 `tbitem.json`，Table 包按文件名寻址。

当前表：

| 表 | 源 | JSON | 代码 |
|----|----|------|------|
| 物品 | `Data/item.xlsx` | `tbitem.json` | `TbItem` |
| 奖励 | `Data/reward.xlsx` | `tbreward.json` | `TbReward` |
| 全局静态参数 | `Data/GlobalData.xlsx` | `tbglobaldata.json` | `GlobalData` |
| 多语言 | `Data/localization.xlsx` | 对应 tb | `TbLocalization` |
| 画质档 / GPU | `QualityTier.xlsx`、`GpuProfile.xlsx` | 对应 tb | 画质分档读取 |

GlobalData 每行是 `Key / Type / Value / Desc`。Key 用 PascalCase、不要下划线，生成后就是公开静态字段名。Type 可以是 `int`、`long`、`float`、`bool`、`string`。bool 写 `true` / `false`。long 按文本解析成 Int64，不经过 double。

菜单都在 **游戏框架/Luban**：

| 菜单 | 作用 |
|------|------|
| 配表编辑器 | 内嵌看表、改表、校验、打表 |
| 一键打表 | 打开编辑器并立刻打表 |
| 打开 Data 目录 | `Tables/Excel/Data` |
| 打开输出代码目录 | `HotPatch/Tables` |
| 打开输出数据目录 | `Assets/GameRes/Table` |

编辑器快捷键：Ctrl+S 保存，Ctrl+Z / Ctrl+Y 撤销重做，Ctrl+F 搜索，F3 / Shift+F3 跳转。流程是改完保存、校验通过、一键打表、再进 Play 看 `ConfigLoadedEvent`。

### LocalizationManager

`Core/Localization`。启动任务 `LoadLocalization` 只做语言存档读取。真正的表在 `ConfigLoadedEvent` 之后从 `TbLocalization` 查，没有单独再缓存一份。

宽表字段：`id`、`key`、`desc`、`zh_cn`、`zh_tw`、`en`、`export_code`。一行一个 key。

| 列 | `GameLanguage` |
|----|----------------|
| zh_cn | ZhCN，默认 |
| zh_tw | ZhTW |
| en | En |

`export_code = true` 的 key 打表后生成 `LocalizationKey.g.cs`，C# 用常量。`false` 只给 Prefab 上的 `LocalizeText` 用。

```csharp
LocalizationManager.Instance.Get("ui.common.confirm");
LocalizationManager.Instance.Get(LocalizationKey.UiBagItemCount, 3);
LocalizationManager.Instance.SetLanguage(GameLanguage.ZhTW);
LocalizationManager.Instance.ContainsKey("ui.login.title");
```

查不到时的回退：当前语言 → zh_cn → 返回 key 并 `LogWarning`。`IsReady == false` 或格式化失败同样返回 key 或原模板并打警告。`LocalizeText` 挂在 TMP / Text 上，`SetLanguage` 后自动刷新。

## L3 表现

### ScenesManager

通过 YooAsset 默认包 Res 的 `LoadSingleAsync` 替换当前场景。切换期间 `IsBusy` 为 true，预加载和场景加载共用进度事件。

需要保留当前场景时可调用 `LoadAdditiveAsync`。

Patch 首次进入 GameApp。登录成功后进入 Lobby 并保留 GameCenter；主动登出返回 GameApp 后，常驻的 GameInit 释放旧 GameCenter，再创建新 GameCenter 和全部已注册 Manager。

### UIManager

[UIManager](Assets/Scripts/HotPatch/Core/UI/UIManager.cs) 提供 `Open`、`Close`、`CloseAll`、`Back` 和 `IsShowing`。需要等待操作完成时使用 `OpenAsync`、`CloseAsync` 或 `CloseAllAsync`。

[UIModuleRegistry.RegisterAll](Assets/Scripts/HotPatch/Core/UI/Configuration/UIModuleRegistry.cs) 声明每个模块的 Canvas 层、实例策略、默认导航方式和覆盖策略。例如大厅使用 `Reset`，公会界面使用 `HidePrevious` 挂起下层页面，加载遮罩使用 `Free` 独立显示。

| [导航模式](Assets/Scripts/HotPatch/Core/UI/Configuration/UIModuleOptions.cs) | 行为 |
| --- | --- |
| `Push` / `Replace` | 新页面入栈或替换栈顶。目标为已存在的单例时返回该页 |
| `Pop` / `PopTo` | 返回上一页或指定记录，可用 `returnEntryId` 区分同一界面的不同实例 |
| `Reset` / `Switch` | 重置页面栈，或只切换 Middle 层并保留最近的 Base 页面 |
| `Free` | 由 [UIOverlayManager](Assets/Scripts/HotPatch/Core/UI/Runtime/UIOverlayManager.cs) 独立管理，不加入返回栈。阻断输入的浮层也会阻止返回 |

[UINavigator](Assets/Scripts/HotPatch/Core/UI/Navigation/UINavigator.cs) 按队列处理栈操作。当前请求执行期间保留在队首，生命周期回调触发的新请求会排到后面。[UIStack](Assets/Scripts/HotPatch/Core/UI/Navigation/UIStack.cs) 先计算变更，目标页面准备好并刷新显示后才提交。加载失败或请求取消时释放未打开的实例。

[UIModulePool](Assets/Scripts/HotPatch/Core/UI/Runtime/UIModulePool.cs) 按 `AutoDestroyTime` 回收页面。值为零时立即销毁，正数表示延迟销毁，负数时保留一个空闲实例，多余实例使用默认超时。复用时取消对应的销毁计时器。

[UILayers](Assets/Scripts/HotPatch/Core/UI/View/UILayers.cs) 管理 Root、Base、Middle、Popup、Top、Guide 和 Loading 等显示层，另有 UIPool 挂载空闲模块。[SpriteController](Assets/Scripts/HotPatch/Core/UI/Atlas/SpriteController.cs) 为图片和图集加载请求分配版本号，丢弃过期回调并释放对应句柄。通用控件在 [UIComponents](Assets/Scripts/ThirdParty/UIComponents)。

界面绑定从 [BaseGUI.Bind](Assets/Scripts/HotPatch/Core/UI/View/BaseGUI.cs) 进入 `FindComponents()`。编辑器中的 `GUIBinding` 保存对象引用，保存预制体时按需更新已有 GUI 类的字段和查找路径。详见[绑定示例与构建检查](../docs/GettingStarted.md#界面绑定)。

### NetWorkManager

[NetWorkManager](Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs) 管理 Fantasy 长连接，提供 `ConnectGateAsync`、`ReconnectGateAsync` 和 `Disconnect`。默认地址为 `127.0.0.1:20000`，见 [NetworkGateSettings](Assets/Scripts/HotPatch/Core/Network/NetworkGateSettings.cs) 和 [Fantasy.config](../Server/Fantasy.config)。

编辑器中的 [LoginUIModule](Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LoginUIModule.cs) 调用 `LoginModel.Instance.LoginAsync(account)`。账号直登只适用于本地 Debug 联调。

改协议：编辑 `Tools/NetworkProtocol/Outer/OuterMessage.proto`，再 **游戏框架 → 服务器 → 服务器工具 → 导出协议**。导出代码在 `HotPatch/Network/Generate/NetworkProtocol`，不要手改。然后重新编译 Server；真机还要重打热更 DLL。

联调：菜单 **游戏框架 → 服务器 → 服务器工具**。端口被占用时先 **停止 Gate 服务器**，不要开第二个进程。

HTTP 公告、配置、短请求用 HttpManager。登录后的 Gate 消息用 NetWorkManager。不要混用。

## L4 业务

### 怎么分层

系统界面（背包、设置、邮件、商店浏览）用 MVS：Model 存数据，View 只显示和把点击转成事件，Service 发协议。关界面后不再占输入、不改场景、不每帧 Update 的，不要上 Controller。

当操作需要在界面关闭后继续占用输入、修改场景或逐帧更新时，可以用 Controller 管理玩法生命周期。下面的 Entity、Component 和 System 是扩展场景玩法时的职责约定。

| 层 | 做什么 | 不要做 |
|----|--------|--------|
| Helper | 配表解析、DTO 转换、错误码映射 | 玩法分支、打开 UI、每帧 Update |
| Model | 业务数据、跨界面状态、纯规则 | 绑 Transform、直接 Open UI、直接改 Entity |
| View（GUI / UIModule） | 绑定、动画、点击转发 | HTTP、ECS、复杂分支 |
| Service | 请求和推送入口 | 打开界面、写 Component。只有 Model 调用 Service |
| Controller | Enter / Exit，协调 Model、UI 和 System 组 | 代替 System 写每帧实体逻辑 |
| Entity / Component | 场景内对象和数据 | |
| System | 只驱动 Entity / Component | 引用 UIManager、发 HTTP、Open UI |

三条限制：System 不碰 UI；Service 不碰 Entity / World；改场景世界走 Command，由 System 执行。需要持久化和给 UI 看的数据放 Model。服务器确认后的路径是 Service → Helper → 更新 Model → System 刷 Component。

`ControllerManager`（`Core/Controller`）是容器：

- `GetModel<T>()`。已注册：`LoginModel`、`PlayerModel`、`ItemModel`、`RedDotModel`、`AnnouncementModel`。
- `GetService<T>()`。已注册：`LoginService`、`PlayerService`、`AnnouncementService`。
- `RegisterCtrl`、`GetCtrl`、`TryEnter`、`Exit`、`ExitAll`。`IsReady` 为 false 时不进入玩法。
- `OnUpdate` 转发给已进入的 Controller，`OnLateUpdate` 集中派发红点通知。

新玩法：Model / Service 在 `RegisterModels` / `RegisterServices` 注册；场景级 Ctrl 在进入玩法时 `RegisterCtrl` + `TryEnter`，离开时 `Exit`。System 组由 Ctrl 启停，不要在 UIModule 里写场景循环。

### AnnouncementManager

`Core/Announcement`。公告正文在 `AnnouncementModel`，不在 Manager 里。

[启动任务](Assets/Scripts/HotPatch/Core/Announcement/AnnouncementManager.cs)调用 `AnnouncementModel.PrepareForLaunchAsync`。即使准备被取消或抛错，`finally` 也会完成队列回调。登录页显示后，若缓存中有可展示的数据，调用 `UIManager.Open` 打开公告弹窗。

### 红点与跳转

[ControllerManager](Assets/Scripts/HotPatch/Core/Controller/ControllerManager.cs) 注册 `RedDotCtrl` 和 `JumpCtrl`。前者管理节点与通知，后者协调功能跳转。

- [RedDotModel](Assets/Scripts/HotPatch/GamePlay/Model/RedDot/RedDotModel.cs) 注册 [AnnouncementRedDotModule](Assets/Scripts/HotPatch/GamePlay/Model/RedDot/AnnouncementRedDotModule.cs)，监听公告变化。单条已读时按分类 ID 和公告 ID 清除对应提示。
- [RedDotCtrl](Assets/Scripts/HotPatch/Core/RedDot/RedDotCtrl.cs) 使用 `SetRedDot` 更新节点，`GetState` 查询状态，`AddListener` 和 `RemoveListener` 管理监听。`FlushNotifications` 批量派发变更。
- [JumpCtrl](Assets/Scripts/HotPatch/Core/Jump/JumpCtrl.cs) 提供 `CanJump` 和 `TryJumpAsync`。[JumpRegistry](Assets/Scripts/HotPatch/GamePlay/Jump/JumpRegistry.cs) 登记大厅、任务、设置、公告、选关和外部链接等处理器。

## 资源三包

Collector 在 `Assets/Resources/PatchSettings/AssetBundleCollectorSetting.asset`。包名必须和 `PatchResourcesConfig.ResPackageNames` 一致。

| 包 | 收集 | 打包 | 谁读 |
|----|------|------|------|
| Res | `Assets/GameRes/Art` 下 Effect、Font、Material、Prefabs、Scene、Shader、UIRaw 等 | 多数按目录；场景按文件名 | ResourceManager、ScenesManager、UI、StartGame |
| Table | `Assets/GameRes/Table` | 按目录，按文件名寻址 | ConfigDataManager 读 `{name}.json` |
| DLL | `Assets/GameRes/DLL` | 每个 `.bytes` 单独成包 | ProcedureLoadAssembly |

YooAsset 全局设置里的默认目录名是 `yoo`，对应工程下的 `yoo/`。Simulate 输出示例：

```text
Bundles/StandaloneWindows64/Res/Simulate/
Bundles/StandaloneWindows64/Table/Simulate/
Bundles/StandaloneWindows64/DLL/Simulate/
```

日常：`PatchSettings` 的 ServerType 设为 Editor，改完 `GameRes` 后 Play。Table JSON 或 DLL bytes 变了却仍读到旧数据时，对该包重新 Simulate Build。菜单 **YooAsset → AssetBundle Collector** 看规则，**YooAsset → AssetBundle Builder** 出包。

真机：按目标平台构建三包，上传到对应 CDN，ServerType 改为 Intranet、Extranet 或 Formal。

## 热更 DLL 怎么出

菜单 **HybridCLR → Build → BuildAssets And Copy ToAssemblyTextAssetPath**（`BuildDLLCommand.BuildAndCopyDlls`）：

1. 按当前 Build Target 编译热更 DLL。
2. 把裁剪后的 AOT 元数据复制成 `.bytes`。
3. 把热更 DLL 复制成 `.bytes` 到 `Assets/GameRes/DLL`。
4. 刷新 AssetDatabase。

AOT 补充 DLL 来自一次完整 Build Player 之后的 IL2CPP Strip 输出。第一次或报「文件不存在」时，先打一次 Player，再执行上面的菜单，然后构建 DLL 包。

`Assets/HybridCLRGenerate/link.xml` 和 `AOTGenericReferences.cs` 由 HybridCLR 插件生成，不要随手改。

发一次热更的顺序：改 HotPatch → 需要时重新生成 link / AOT 泛型 → BuildAssets And Copy → 构建有变化的 YooAsset 包 → 上传 CDN → 真机从 UpdateVersion 走到进游戏。只改 HotPatch C# 不打 DLL 包，真机不会变。只改 Patch C#，必须重新出母包。

## 编辑器窗口

自定义工具窗用 `Game.Editor.Common` 的同一套 IMGUI 壳，菜单根是 **游戏框架/<模块>/<窗口名>**。不要新建 `Window/` 或 `Tools/` 根菜单。窗口标题用中文短名，和菜单最后一段一致。

骨架固定：

```
顶栏：主操作在左，次要操作在右
左栏：列表（可无）
主区：表格 / 检视 / 画布
右栏：属性（可无）
底栏：状态、未保存、错误
```

顶栏不要自己填一套颜色。已接入的窗口：

| 窗口 | 主区 | 菜单 |
|------|------|------|
| 配表 | 表格 + 日志 | 游戏框架/Luban/配表编辑器 |
| 事件 | 订阅 / 广播 | 游戏框架/事件/事件管理器 |
| 资源 | 资源快照与引用计数 | 游戏框架/资源/资源管理器 |
| 定时器 | 定时任务快照 | 游戏框架/定时器/定时器管理器 |
| 本地化 | 语言与文本 | 游戏框架/Localization/本地化调试 |
| 对象池 | 池列表 / 操作历史 | 游戏框架/对象池/对象池管理器 |
| 状态图 | GraphView，右侧属性 | 游戏框架/状态机/状态图编辑器 |
| 日志 | 通道开关 | 游戏框架/日志/日志窗口 |
| 调试器 | 与运行时同一棵窗口树 | 游戏框架/调试器，快捷键 Ctrl+G |

**游戏框架/打开目录** 用来打开常用工程目录。

## 日志

使用 `Game.Logger.Logger`，不要直接 `Debug.Log`。

```csharp
Logger.Log(message, Channel.UI);
Logger.LogWarning(message, Channel.Resource);
Logger.LogError(message, Channel.NetWork);
Logger.LogFatalError(message, Channel.Default);
```

`message` 按 `string.Format` 解析，占位符和参数个数必须一致。通道是 `[Flags]`：`Default`、`Patch`、`Resource`、`NetWork`、`UI`、`Localisation`、`Audio`。新增通道时枚举值用 2 的幂，并在 `channelToColour` 里配颜色，否则运行时回退白色并报错。

优先级：Info → `Debug.Log`，Warning → `LogWarning`，Error → `LogError`。FatalError 在编辑器里弹窗，并可 `Debug.Break()`，最终仍以 LogError 输出。`Logger.OnLog` 在通过通道过滤并写完 Debug 之后触发。正式包关掉不需要的通道。

可恢复的配置或数据错误：`LogError` 带上类型、方法和关键 Id，返回空、false、0 或空集合。不要为了这种错误在业务路径上随手 `throw`。启动期必须中断的不变量才抛。

## 调试器

运行时入口是 `WhosyourDaddy`。浮标默认在屏幕右上角，显示 FPS。反引号 `` ` `` 打开完整窗口。坐标在 GUI 设计空间里：按 1920×1080（竖屏 1080×1920）和窗口缩放算出屏幕对应位置。编辑器入口不依赖运行时单例。

窗口树：

```
Console
GM
Hierarchy
Information/System、Environment、Screen、Graphics、Input、Other（含 Quality）
Profiler/Summary、Memory（贴图、网格、材质、Shader 等）
Other/Settings、Operations
```

新面板继承 `DebuggerWindowBase`，在 `DebuggerManager.Register.cs` 用路径注册，路径里的 `/` 会变成分组。

GM 窗口目前是骨架：输入框的发送只打一条日志，没有命令解析；F1–F12 的 `GameMasterCtrl` 没有轮询。不要把现有 GM 按钮当成已经接好的业务命令。

## 代码约定

类型、方法、属性、事件、公开字段用 PascalCase。局部变量和参数用 camelCase，私有字段用 `_camelCase`，接口用 `I` 前缀。布尔名用 `is` / `has` / `can` / `should`。回调用 `OnXxx`。异步方法用 `Async` 后缀，返回 `UniTask` 或 `Task`，除事件处理外不用 `async void`。`TryGetXxx` 返回 bool，值走 `out`。

Allman 大括号，四空格缩进。一行尽量不超过 120 字符。单行能写下的赋值和单参数调用不要在 `=` 或 `(` 后面拆开。方法保持单一职责，嵌套超过三层就拆。空检查放在主逻辑前面。申请和释放、订阅和注销成对出现。`IDisposable` 用 `using`。不要随手加 try-catch；框架基类里已经隔离了 Manager 生命周期异常。

注释只写非显而易见的原因，不写代码正在做什么。删掉注释掉的废代码。日志里带操作名和关键 Id，不要用日志控制分支。

成员顺序：常量、静态字段、实例字段、属性、构造、生命周期、公开方法、事件接线、私有核心方法、辅助方法。

## 日常怎么跑

1. 用 Unity 6000.4.2f1 打开 `client`。
2. HybridCLR 装在 Package Manager 里。确认 `Project Settings > HybridCLR Settings`。
3. `Resources/PatchSettings/PatchSettings` 里选 ServerType。编辑器开发用 Editor。
4. 已提交的配表可直接使用。修改源表后，在 **游戏框架 → Luban → 配表编辑器** 中执行一键打表。
5. 日常开发点击工具栏 **开始游戏** 直接进入 GameApp。检查完整启动流程时，从 Launcher 按 Play。
6. 热更逻辑写在 `Assets/Scripts/HotPatch`。Patch 目录的改动要重新打母包。

需要登录时，在 **游戏框架 → 服务器 → 服务器工具** 中启动本地 Gate。完整步骤见[本地联调指南](../docs/GettingStarted.md#快速开始)。

## 排错

**HybridCLR 复制 AOT DLL 报文件不存在。** 裁剪后的元数据要先打一次 Player 才会生成。打完再执行 BuildAssets And Copy。

**配表打不出来。** 看配表编辑器底部日志，点日志跳到出错的行。确认 `Tables/Tools/Luban/Luban.dll` 存在，`dotnet` 可用，表已写入 `__tables__.xlsx`。编辑器打表失败时，`GlobalData.g.cs` 和 `ConfigDataManager.g.cs` 不应被半截写入。

**Play 里表是旧的。** Table 包还在用上一次 Simulate 结果。重新构建 Table 包，或清对应 Simulate 目录后再 Play。

**真机资源下载失败。** 看 `PatchServerType` 是不是指到了有包的那套 CDN。路径是 `{CDN}/{包名}/{平台}/{文件名}`。Editor 模式不会访问这套地址。

**改了 C# 真机没变化。** HotPatch 要重新 BuildAssets And Copy 并发布 DLL 包。Patch 的改动只存在母包里。

**退出时出现 spriteatlas 的 Operation handle is released。** 这是关游戏时资源句柄已经 Release，又有人去读 YooAsset 状态。资源入口应在释放后直接视为无效，不要再访问 `AssetHandle.Status`。

**Gate 连不上。** 确认只启动了一个服务器进程，地址仍是 `NetworkGateSettings` 里的主机和端口，协议导出后 Server 与客户端一起重新编译过。
