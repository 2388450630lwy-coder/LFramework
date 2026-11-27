# 单场景登录、登出重启与断线恢复 Implementation Plan

> 执行者按复选框跟踪进度。按选定方式使用 superpowers:executing-plans 或 superpowers:subagent-driven-development。项目要求用户明确授权后才提交 Git。

**目标**　登录进入唯一的 Lobby；在线登出后在新 GameApp 中重建全部游戏 Manager；意外断线期间留在原大厅，持续重连并屏蔽退出。

**架构**　ScenesManager 负责单场景替换。GameInit 拥有 GameCenter，LoginModel 拥有会话状态，LogoutController 是主动退出入口。重连复用认证和快照写入，UI 根据模型状态显示独立浮层。

**技术栈**　Unity 6000.4.2f1、YooAsset、UniTask、Fantasy、UGUI、TextMeshPro。业务基线见[已通过的设计](../specs/2026-11-27-session-lifecycle-design.md)。

---

## 工作位置

以下路径相对于 client。现有未提交改动包含 Lobby 场景和 LogoutController，实施从当前工作树继续。各任务的文件位置如下。

| 任务 | 文件及职责 |
| --- | --- |
| 1 · 单场景加载 | `Assets/Scripts/HotPatch/Core/Scene/{ScenesManager,SceneDefinitions,SceneFrameworkEvents}.cs` 和同目录 `Internal/` 管理加载与事件；`Assets/GameRes/Art/Scenes/{GameApp,Lobby}.unity` 定义场景根节点与相机。 |
| 2 · 登出重启 | `Assets/Scripts/HotPatch/Core/Common/GameInit.cs` 持有启动根；`GamePlay/Controller/LogoutController.cs` 编排登出；`GamePlay/UI/UIModule/{Setting,Login}UIModule.cs` 处理操作。下文 Core、GamePlay 路径均相对于 `Assets/Scripts/HotPatch/`。 |
| 3 · 认证与重试 | `GamePlay/Model/Login/{LoginModel,LoginState}.cs` 管理重连状态与取消；`GamePlay/Service/Login/{LoginService,PlayerService,G2C_PlayerSyncHandler}.cs` 校验当前连接及快照归属。 |
| 4 · 提示层 | 新增 `Assets/GameRes/Art/Prefabs/UI/GUI/ReconnectGUI.prefab`、`GamePlay/UI/GUI/ReconnectGUI.cs`、`GamePlay/UI/UIModule/ReconnectUIModule.cs` 及 Unity 元数据；在 `Core/UI/Module/{UIModuleName,UIModuleRegistry}.cs` 注册，在 `Core/Common/GameLoadCtrl.cs` 订阅状态。 |
| 5 · 联调 | Unity Editor、Debug Gate、MongoDB。同步 client 的 README.md、README.en.md 和 DevRecord/ScenesManager.md 中的场景 API，以及 Server/README.md 的断线行为。 |

## 任务 1 · 用 Single 替换场景

- [x] 在改动前从 GameApp 登录并记录 `SceneManager.sceneCount`、活动场景名和 `ScenesManager.Instance`。当前附加加载会留下 GameApp；验收值为 1。
- [x] 用 `LoadSingleAsync(string sceneLocation, SceneLoadOptions options = null, CancellationToken cancellationToken = default)` 统一运行时加载。复用预加载、进度、失败事件与排他锁。替换所有附加加载调用点并移除仅服务于多场景的登记和独立卸载入口。保留 Patch 首次加载 GameApp 的路径。
- [x] 在预加载结束后最后一次检查取消。Unity 已经开始的 Single 加载要观察到完成再释放排他锁。YooAsset 在 Unity 卸载场景时回收成功句柄；失败时先记录错误再释放。旧 Manager 释放后不得通过新 EventManager 发布旧操作的事件。

```csharp
cancellationToken.ThrowIfCancellationRequested();
var handle = package.LoadSceneAsync(sceneLocation, LoadSceneMode.Single);
while (!handle.IsDone)
{
    ReportSceneProgress(sceneLocation, preloadWeight + sceneWeight * handle.Progress);
    await UniTask.Yield();
}
if (handle.Status != EOperationStatus.Succeed)
{
    _host.BroadcastLoadFailed(sceneLocation, handle.LastError);
    handle.Release();
    return false;
}
```

- [x] 给 Lobby 添加与现有 GameApp 设置一致的 Main Camera。首次认证成功后加载 Lobby，加载成功且会话有效才打开大厅。验证 `SceneManager.GetActiveScene().name == SceneLocations.Lobby`、`SceneManager.sceneCount == 1`，且登录前后的 GameCenter 引用相同。模拟 Lobby 资源加载失败，验证清除本次登录并回到可重试登录态。

## 任务 2 · 登出后重建所有已注册 Manager

- [x] 将 AppDelegate、GameSDK 和调试器设置为独立常驻根节点。各自的脚本负责丢弃 GameApp 重载创建的重复实例，GameSDK 保留 Android 消息入口的对象名。
- [x] 为 LoginState 增加 LoggingOut 和 Reconnecting。LogoutController 只接受在线、已认证且场景管理器空闲的退出请求。在第一个 await 前进入 LoggingOut，随后清除账号、令牌、玩家资料、背包和已记住账号，断开连接。清理方法应保留 LoggingOut 直至旧上下文释放；重复点击或手动断线事件不能进入重连。
- [x] 由 LogoutController 调用 ScenesManager 返回 GameApp。加载成功后让常驻 GameInit 释放旧 GameCenter，并创建新 GameCenter。加载失败保留原上下文，设置窗口可重试本次返回。

```csharp
if (await scenes.LoadSingleAsync(SceneLocations.GameApp))
    GameInit.Instance.RestartGameCenter();
```

- [x] 新 GameCenter 使用现有 GameLoadCtrl 启动，登录页由启动队列打开。移除旧 LogoutController 在场景切换成功后手动清池、打开登录页的代码。退出按钮仅调用统一入口。
- [x] 运行两轮登录与登出，在 SingleTool.Init、SingleTool.Release 对已注册项记录类型及引用。每轮旧 Manager 各释放一次，新 Manager 按注册顺序初始化一次。检查 UI 根、事件订阅、相机和调试器均无重复。模拟 GameApp 加载失败后重试，确认最终只创建一个新 GameCenter。

## 任务 3 · 在原 Lobby 恢复同一账号

- [x] 将 LoginService 中的认证 RPC 和快照提交用于首次认证、重新认证两个入口。LoginModel 负责阶段切换。重连的每轮尝试不得调用会执行 Lobby 加载的 LoginModel.LoginAsync，也不得通过 BeginLogin 把 Reconnecting 临时改成 LoggingIn。
- [x] 使用已认证的 Account 和 PlayerId 作为本次恢复目标，清除失效令牌和运行时快照前捕获两者。区分首次进大厅的加载阶段与真正已进入的 Lobby。仅已进入大厅的会话对 ConnectionLost 或 ApplicationPaused 启动恢复；ManualDisconnect、Shutdown、LoggingOut 都不会启动。先设置 Reconnecting，再通知 UI、清理快照和启动异步循环，防止重复断开事件创建两个循环。
- [x] 将恢复操作绑定到此 LoginModel 的 CancellationTokenSource，在 Dispose 中取消并释放。每轮先等应用在前台，调用 ConnectGateAsync，然后记录该连接的 Session，再通过该连接发起 C2G_Login。现有 Debug 测试登录允许同一账号获取绑定新连接的新令牌。成功响应必须有非空令牌、玩家快照及匹配的 PlayerId；写入前检查取消状态、Session 引用以及模型仍处于本轮恢复状态。按玩家快照、令牌、Succeeded 通知的顺序提交。
- [x] 失败保持 Reconnecting；采用真实时间间隔重试，初始实现取 2 秒。登录服务负责处理超时与断线，模型释放引发的取消结束循环。间隔只影响尝试频率，尝试次数不限。下段中 `TryRestoreAsync` 是本任务在 LoginService 新增的认证入口，返回 true 表示快照和令牌均已提交。

```csharp
while (State == LoginState.Reconnecting)
{
    await UniTask.WaitUntil(() => !NetWorkManager.Instance.IsPaused, cancellationToken: token);
    if (await LoginService.Instance.TryRestoreAsync(account, playerId, token))
        return;
    await UniTask.Delay(TimeSpan.FromSeconds(2), ignoreTimeScale: true, cancellationToken: token);
}
```

- [x] 在 PlayerService 和玩家推送入口保留当前 Session 及账号检查。断开前发出的 RPC 即使迟到，也不能将快照写入恢复后的玩家模型。用断点停在收到认证响应、应用快照之前，验证此时仍为 Reconnecting。恢复执行后再检查头像、昵称、背包及令牌。

## 任务 4 · 独立的重连浮层

- [x] 按项目 unity-ui-prefab 规范创建 ReconnectGUI。根铺满屏幕并接收射线，中心用现有 `Assets/GameRes/Art/Prefabs/UI/Common/UI_Etc/Loading_Circle.prefab`，下方 TMP 文本设为精确的「正在连接...」。保留现有启动 LoadingGUI 的进度条行为。GUI 绑定按项目流程生成。
- [x] 在 UIModuleName 新增 RECONNECT_MODULE，值为 ReconnectGUI；在 UIModuleRegistry 将 ReconnectUIModule 注册到 Loading 层。使用 UIManager 的自由浮层入口，以保留玩家当前打开的设置窗口与 UI 栈。
- [x] GameLoadCtrl 在整个 GameCenter 生命周期订阅 LoginStateChangedEvent。首次登录页展示的一次性订阅当前会按 owner 注销全部事件，将其改成只解除该事件，或使用不同 owner。GameLoadCtrl.Release 成对注销整个生命周期订阅。状态处理如下。

```csharp
if (change.State == LoginState.Reconnecting)
    UIManager.Instance.OpenFree(UIModuleName.RECONNECT_MODULE, UILayerType.Loading);
else if (UIManager.Instance.IsFreeShowing(UIModuleName.RECONNECT_MODULE))
    UIManager.Instance.CloseFree(UIModuleName.RECONNECT_MODULE);
```

- [x] 在设置窗口可见时断开网关。图标应旋转且只有一份，文本完整可见。分别点击原退出按钮位置和直接调用 LogoutController.LogoutAsync，均应保持原 Lobby、原 GameCenter 和恢复任务。重连成功后遮罩消失，原设置窗口可以正常退出。

## 任务 5 · 回归与交付

- [x] 在 client 目录等待 Unity 导入新增资源、刷新工程后运行 `dotnet build Assembly-CSharp.csproj --no-restore`。应为 0 个错误。运行 `git diff --check`，预期无输出。
- [x] 使用测试账号 A、B 和独立的本地调试服务。仓库根目录执行 `bash Server/StartServer.sh` 启动 Debug Gate；断线测试只停止本次启动的 Gate，再恢复它。保持断网跨过至少四次尝试，确认不会达到次数上限、跳转登录或叠加遮罩。
- [x] 重连过程中暂停、恢复应用，确认后台暂停请求、回到前台只有一个恢复循环。再将认证响应暂停在快照应用前，确认图标仍显示；完成后验证活动场景、玩家 ID 及资源数量。
- [x] 在线登出后以 B 登录，再换回 A。查看真实运行时账号及背包，确认每轮只有一个已加载业务场景、一组 Manager、一套 UI，并且没有旧会话的响应修改新玩家数据。
- [x] 更新任务表中列出的场景和网络文档。交付时分别记录编译结果、Play Mode 实跑场景、失败注入结果及未验证项。

**验收映射**　设计验收 1 对应任务 1；验收 2 对应任务 2、5；验收 3 对应任务 3、4；验收 4、5 对应任务 3–5。场景加载失败与返回失败分别在任务 1、2 验证。


## 实施验证

Unity 编辑器 6000.4.2f1以批处理 Play Mode 连接本地 Debug Gate，测试专用连接可独立断开、恢复和延迟认证响应。改动前登录成功后的已加载场景数为 2。改动后两个账号依次通过登录按钮进入 Lobby，再通过设置中的退出按钮返回 GameApp；每次切换后只有一个已加载业务场景，旧 Manager 均已释放，新实例已创建。

断线时验证了图标确实换帧、文案为「正在连接...」、旧玩家 RPC 作废、退出按钮和统一退出入口均无效。连续四次以上重试后仍可恢复。后台暂停期间无新请求，前台已连通但快照未返回时浮层继续显示。恢复后原设置窗口可用，玩家 ID 和背包与断线前一致。另在测试副本中注入两个场景资源缺失的情况，验证了首次进入大厅失败及登出返回失败均可重试。

实际实现将首次认证和恢复认证共用为 LoginService.AuthenticateAsync，使用模型状态区分首次入场与原地恢复。测试运行于无图形界面的编辑器，验证了 UI 实例、文本和动画帧，未进行屏幕画面验收。
