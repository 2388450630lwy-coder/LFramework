# UIManager（L3 UI 框架）

## 职责

- **L3 门面**：`Game.Core.UIManager` — UIRoot（Resources）、`UILayers`、模块 Open/Close。
- **模块栈**：`Game.Core.UI.Module.UIModuleManager` — 栈/场景/自由 UI、对象池延迟销毁。
- **View / UIModule**：`BaseGUI` / `BaseUIModule<T>`；资源路径 `BasicResPath.GetUIPath` → YooAsset `Prefabs/UI/`。

## 关键路径

| 区域 | 路径 |
|------|------|
| L3 门面与分层 | `Assets/Scripts/HotPatch/Core/UI/UI/`（`UIManager`、`UILayers`、`UILayerType`） |
| 模块框架 | `Assets/Scripts/HotPatch/Core/UI/Module/` |
| View 基类 | `Assets/Scripts/HotPatch/Core/UI/UI/`（`BaseGUI`、`BaseGUILogic`、`MatchScreen`） |
| 图集运行时 | `Assets/Scripts/HotPatch/Core/UI/Atlas/` |
| 注册 | `Assets/Scripts/HotPatch/Core/UI/Module/UIModuleRegistry.cs` |
| 跨模块事件 | `Assets/Scripts/HotPatch/Core/Event/Events/UIModuleFrameworkEvents.cs` |
| 第三方 UI 控件/动画 | `Assets/Scripts/ThirdParty/UIComponents/`（`UI/`、`UIAnim/`、`UIExtensions/`） |

## 命名空间

| 用途 | 命名空间 |
|------|----------|
| 门面 / Canvas 层 | `Game.Core`（`UIManager`、`UILayers`、`UILayerType`、`BasicResPath`） |
| 模块 | `Game.Core.UI.Module` |
| View | `Game.Core.UI.View` |
| 图集 | `Game.Core.UI.Atlas` |
| 加载内部 | `Game.Core.UI.Internal` |
| 实例事件接口 | `Game.Core.UI.Events` |
| 框架级广播 | `Game.Core` + `EventManager`（`UIModuleFrameworkEvents`） |

## 对外 API（业务优先走 UIManager）

- `Open` / `OpenAbove` / `OpenScene` / `OpenFree` / `Close` / `CloseAll`
- `RegisterModule` / `UIModuleRegistry.RegisterAll`
- `IsReady` — UIRoot 加载失败时为 false，Open 等会拒绝并打日志

## Canvas 分层（UIRoot）

| `UILayerType` | Prefab 节点 |
|---------------|-------------|
| Base … Loading | BaseLayer … LoadingLayer |
| UIPool | UIPoolLayer（进池模块挂载，不参与射线） |

## 约定

- `IUIModule` 直接暴露 `HideMainHud`；模块注册元数据由 `UIModuleManager` 统一维护。
- 关闭并进池时 `UIModuleManager` 会将模块挂到 `UILayerType.UIPool`；再次 Open 时按注册层 `SetParent`。
- UI 生命周期与框架事件统一经 `EventManager` 收发（见 `UIModuleFrameworkEvents`）。
- 日志通道：`Game.Logger.Channel.UI`。
- MVSC：View 不直接 Open 其它模块；System 不引用 UIManager。

## 已知限制（Phase 2）

- `PopupManager`、业务 MVS 竖切面板待建。
- 异步加载无 cancel token；快速 Close 依赖模块内 `_isShow` / `_isLoading` 分支。
