# UIManager 与 UI 导航

## 职责

| 组件 | 职责 |
|---|---|
| `UIManager` / `UILayers` / `UIAssetLoader` | 提供统一的业务接口，加载 UIRoot，准备、挂载、关闭及回收模块，管理渲染容器与 UI 资源加载。 |
| `UIRouter` / `UIModuleRegistry` | 在框架内部登记和解析路由配置，将请求交给普通导航或浮层通道，并在提交后广播显示/隐藏事件。 |
| `UINavigation` / `UINavigationPlan` / `UINavigationTransition` | 记录全局访问顺序，计算返回路径、可见投影与状态过渡，串行处理普通导航事务与失败回滚。 |
| `UIOverlay` / `UIPresentationCoordinator` | 独立调度浮层，按渲染顺序排列可见节点、分配交互并维护模态遮罩。 |
| `BaseGUI` / `UIViewModule<T>` / `BaseUIModule<T>` / `SubUIModule<T>` | 负责 GUI 绑定、对称事件监听、业务生命周期、子模块与进出场动效。 |

核心文件位于 `Assets/Scripts/HotPatch/Core/UI/` 下的 `UI/`、`View/`、`Module/` 和 `Navigation/`。跨模块显示通知使用 `UIModuleShownEvent` / `UIModuleHiddenEvent`（携带 `RouteId`）。

## 业务入口

- 通过 `UIManager.Instance` 使用导航接口。`RegisterModule<TModule>()` 登记路由，无需等待结果时直接调用 `Navigate` / `Back` / `PopTo` / `Close` / `CloseOverlay` / `CloseAll`（由 `UIManager` 统一处理 fire-and-forget 异常日志）；需要等待结果或传 `CancellationToken` 时调用对应的 `*Async` 方法。`Navigate` / `NavigateAsync` 默认使用路由的 `defaultMode`，也支持通过 `mode` 指定 `Push`、`Replace`、`Reset`、`Switch` 或 `Overlay`。
- `BackAsync()` 优先处理模态浮层，再按普通导航节点的返回目标或历史返回。`CurrentEntryId` 可用于指定 `returnEntryId`。`PopToAsync` 支持路由 ID 或节点 ID，同路由多例用节点 ID 精确定位。
- `CloseAsync(module)` 精确关闭指定实例，`CloseAsync(routeId)` 关闭普通导航或浮层中最近匹配的一项，`CloseOverlayAsync(routeId)` 仅关闭浮层。`CloseAllAsync(includeOverlays)` 清空普通栈（按需包含浮层），`CloseAllAsync(routeId)` 关闭该路由全部实例。模块内部使用 `Hide()` 关闭当前实例。
- 延迟关闭使用 `CreateCloseCallback(module)`。回调绑定本次访问，模块入池再复用后旧回调失效。
- `IsShowing(routeId)` 统一查询普通导航与浮层中是否存在已显示的对应路由实例。浮层统一通过 `Overlay` 路由与 `CloseOverlayAsync(routeId)` 驱动。

## 显示和返回

- 不透明全屏页用 `HidePrevious` 挂起底层 UI，返回时恢复历史中的原实例。需要透出底层的页面使用 `BlockInput`。最近的 Middle 界定普通 Popup 的可见范围，从道具弹窗跳入任务再返回时会恢复同一个弹窗和原道具参数。
- `Push` 命中历史单例时复用原节点并移除上方页面。多例每次打开获得新的访问记录，实例优先从该路由的闲置池复用。
- `Replace` 替换当前节点。`Reset` 进入 Base 时清除旧路径，进入其他页面时保留最近的 Base。`Switch` 保留 Base 并切换到指定的一级 Middle 页面。
- Toast 使用 Top 层，启动加载和断线重连使用 Loading 层。模态浮层可阻止下层点击和返回。`UILayers` 绑定既有 UIRoot 层节点，并在缺少 UIPool 层时创建全屏容器。
- 普通导航先异步准备目标，再执行可见性和交互变化。准备失败或取消时保持原路径。取消过程中已经发出的 YooAsset 请求在底层完成后释放资源。
- 模块挂起时保留实例与原参数，按需覆写 `OnSuspend`、`OnResume`、`CaptureNavigationState` 和 `RestoreNavigationState`。显式传入新参数时，刷新走 `IShowHandler<TData>` 和 `OnReShow`。
- `AutoDestroyTime == 0` 关闭后销毁，`> 0` 由 `TimerManager` 延时销毁，`< 0` 每个路由保留一个常驻闲置实例。进池实例挂到 UIPool 层。游戏会话释放时取消导航和池定时器，释放实例与 UIRoot。

[已审阅设计](../docs/superpowers/specs/2026-12-10-ui-navigation-design.md)
