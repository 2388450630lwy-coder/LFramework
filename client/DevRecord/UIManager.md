# UIManager（L3 UI 框架）

## 职责

- **L3 统一管理（单实例）**：`Game.Core.UIManager`（`UIManager.cs` / `UIManager.Stack.cs` / `UIManager.Pool.cs`）— UIRoot 生命周期、`UILayers` 分层、模块注册、栈界面 / 自由浮层调度与 `TimerManager` 延迟销毁池。
- **View / UIModule**：`BaseGUI` / `BaseGUILogic<T>` / `BaseUIModule<T>`（含 `BaseUIModule.Anim.cs`） / `SubUIModule<T>`；模块名即 YooAsset Prefab 地址（`Prefabs/UI/`）。

## 关键路径

| 区域 | 路径 |
|------|------|
| L3 管理与分层 | `Assets/Scripts/HotPatch/Core/UI/UI/`（`UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`、`UILayers.cs`、`UILayerType.cs`） |
| View 基类与适配 | `Assets/Scripts/HotPatch/Core/UI/UI/`（`BaseGUI.cs`、`BaseGUILogic.cs`、`MatchScreen.cs`、`ToastHelper.cs`） |
| 模块框架 | `Assets/Scripts/HotPatch/Core/UI/Module/`（`IUIModule.cs`、`ISubUIModule.cs`、`IShowHandler.cs`、`BaseUIModule.cs`、`BaseUIModule.Anim.cs`、`SubUIModule.cs`、`UIAssetLoader.cs`） |
| 注册与模块名 | `Assets/Scripts/HotPatch/Core/UI/Module/`（`UIModuleRegistry.cs`、`UIModuleName.cs`） |
| 图集运行时 | `Assets/Scripts/HotPatch/Core/UI/Atlas/` |
| 跨模块事件 | `Assets/Scripts/HotPatch/Core/Event/Events/UIModuleFrameworkEvents.cs`（`UIModuleShownEvent`、`UIModuleHiddenEvent`） |
| 第三方 UI 控件/动画 | `Assets/Scripts/ThirdParty/UIComponents/`（`UI/`、`UIAnim/`、`UIExtensions/`） |

## 命名空间

| 用途 | 命名空间 |
|------|----------|
| 管理与 Canvas 层 | `Game.Core`（`UIManager`、`UILayers`、`UILayerType`、`ToastHelper`） |
| 模块与注册 | `Game.Core.UI.Module` |
| View 基类 | `Game.Core.UI.View` |
| 图集 | `Game.Core.UI.Atlas` |
| 加载内部 | `Game.Core.UI.Internal` |
| 跨模块生命周期广播 | `Game.Core` + `EventManager`（`UIModuleFrameworkEvents`） |

## 对外 API（业务统一走 `UIManager.Instance`）

- `Open` / `OpenAbove` / `OpenFree` / `Close` / `CloseAll` / `CloseFree`
- `IsShowing` / `IsFreeShowing` / `GetLayer` / `RootUiLayer`
- `RegisterModule` / `IsModuleRegistered` / `UIModuleRegistry.RegisterAll(UIManager)`
- `IsReady` — UIRoot 加载失败时为 `false`，Open / Close 等会拒绝并打日志

## Canvas 分层（UIRoot）

| `UILayerType` | Prefab 节点 |
|---------------|-------------|
| Base … Loading | BaseLayer … LoadingLayer |
| UIPool | UIPoolLayer（进池模块挂载，不参与射线） |

## 约定

- `UILayers` 与全部模块注册/栈/浮层/对象池状态均归 `UIManager` 实例持有，登出重建 `GameCenter` 时随 `OnRelease()` 自动清理。
- 关闭并进池时 `UIManager` 将模块挂到 `UILayerType.UIPool` 并由 `TimerManager` 定时销毁；再次 Open 时取消定时器并按层 `SetParent`。
- 模块自关闭（`Hide` / `HideImmediately`）直接回调 `UIManager.Instance?.OnModuleSelfHide(this)`，管理器主动关闭时通过 `_closingModule` 守卫跳过重复回调；对外跨系统通知通过 `EventManager` 广播 `UIModuleShownEvent` / `UIModuleHiddenEvent`。
- `BaseUIModule<T>` 与 `SubUIModule<T>` 生命周期钩子均为 `virtual` 空实现，业务按需覆写即可。
- 日志通道：`Game.Logger.Channel.UI`。
- MVSC：View 不直接 Open 其它模块；System 不引用 `UIManager`。

## 已知限制（Phase 2）

- `PopupManager`、业务 MVS 竖切面板待建。
- 异步加载无 cancel token；快速 Close 依赖模块内 `_isShow` / `_isLoading` 分支。
