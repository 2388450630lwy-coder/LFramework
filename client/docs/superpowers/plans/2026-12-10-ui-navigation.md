# UIManager 与 UI 导航重构实施计划

> 使用 Superpowers `executing-plans` 按任务执行。设计依据见 [已审阅规格](../specs/2026-12-10-ui-navigation-design.md)。

**目标**　让现有界面通过路由表达跳转和返回，由导航栈推导显示状态，由 `UIManager` 执行实例和资源生命周期。

**架构**　普通导航串行生成和应用计划。浮层独立加载，两者提交状态后统一更新排序与交互。复用现有层容器、模块基类、资源加载和对象池。

**环境**　Unity 6000.4.2f1、C# 9、UniTask、YooAsset、UGUI。

## 约束

- 在当前 `dev` 工作区实施，使用现有 Unity 编辑器与编译配置。改动留在工作区供审阅。
- 保留已注册的 Prefab 地址、单例和多例配置、现有模块生命周期及 `OpenFree` 兼容入口。
- 路由失败时保留来源界面。独立模块栈、导航调试工具和新的第三方依赖留在本期范围之外。

## 任务 1　导航策略与显示投影

**文件**　`Assets/Scripts/HotPatch/Core/UI/Navigation/UINavigationMode.cs`、`UIRoute.cs`、`UINavigationPlan.cs` 及 Unity `.meta`。

- [x] 用临时行为检查构造 `Base → Popup₁ → Popup₂ → Middle` 和包含重复路由名的栈。断言当前可见 `Base, Middle`，返回时恢复两个 Popup，按节点 ID 回退时保留指定实例。
- [x] 用独立的访问节点记录标识、路由和返回目标。策略计算以当前栈为输入，返回目标栈、关闭集合和显示集合。`Push` 命中历史单例走同一个 `PopTo` 分支。`Reset`、`Switch` 共用基础页保留规则。
- [x] 跑行为检查，补验 `Replace`、无目标 `PopTo`、根页 Back、`CanBack` 和明确返回目标。

## 任务 2　实例准备、挂起恢复和输入

**文件**　`Core/UI/Module/IUIModule.cs`、`BaseUIModule.cs`、`BaseUIModule.Anim.cs`、`UIAssetLoader.cs`，`Core/UI/UI/UIManager.cs`、`UIManager.Pool.cs`、`UILayers.cs`、`UILayerType.cs`，新增 `Core/UI/Navigation/UIInputRouter.cs`。

- [x] 将资源准备拆为 `PrepareAsync(Transform parent, CancellationToken token)`，在池容器下绑定不可见实例。完成准备后 `UIManager` 才将实例挂到目标层。使生命周期分别支持打开、刷新、挂起、恢复和关闭。
- [x] 沿用按 Key 的池列表和 `AutoDestroyTime` 计时。明确持有正在加载或播放退场动画的实例，在会话释放时关闭定时器并销毁。
- [x] 按实际渲染优先级更新 `CanvasGroup` 和模态射线遮罩。覆盖 Popup 叠加、Toast 无输入焦点、重连高于加载三个用例。

## 任务 3　路由与事务集成

**文件**　新增 `Core/UI/Navigation/UIRouter.cs`、`UINavigation.cs`、`UIOverlay.cs`，迁出 `Core/UI/UI/UIManager.Stack.cs`、`OpenOption.cs` 及对应 `.meta`，更新 `Core/UI/Module/UIModuleRegistry.cs`。

- [x] `NavigateAsync` 从登记信息决定模式，调用 `UINavigation` 准备、应用并提交计划。执行异常时恢复上一份显示投影和输入，结束事务时释放剩余预备实例。独立浮层接口保留同步领取实例及异步等待显示两种调用方式。
- [x] 通过访问节点标识处理 Back、指定实例关闭和延迟关闭。Focus 主动恢复时检查模态浮层，模态禁止返回时保留原路径。普通与浮层共享单例占用及释放约定。
- [x] 以同一请求队列验证加载失败、取消、重复单例、按 Key 批量关闭、独立浮层以及会话释放。

## 任务 4　现有调用迁移与验收

**文件**　`Core/Common/GameLoadCtrl.cs`、`Core/Announcement/AnnouncementManager.cs`、`Core/UI/UI/ToastHelper.cs`、`GamePlay/Jump/Handlers/{Announcement,Lobby,Mission,Setting,StageSelect}JumpHandler.cs`、`GamePlay/UI/Component/{ItemDisplay,ResourceComponent}.cs`、`GamePlay/UI/UIModule/{Lobby,LobbyMenu,Login,PlayerAvatarSub,PlayerProfile,Setting}UIModule.cs`、`DevRecord/UIManager.md`。

- [x] 通过 `UIManager.Navigation.cs` 统一封装接口，业务只通过 `UIManager` 调用，`UIRouter` 负责内部路由。配置跳转等待打开结果，启动加载、重连和 Toast 走浮层，资源栏读取已提交的显示记录。
- [x] 在 Unity 6000.4.2f1 下通过 `Assembly-CSharp` 编译。编辑器已占用时，可从 `Library/Bee` 取得 Unity 的编译响应文件，在临时目录执行同版本 Roslyn 并输出测试程序集。
- [x] 执行导航策略与事务行为检查，并从运行时验证大厅、道具详情、任务、加载及重连流程。执行 `git diff --check` 并核对新增 Unity 脚本的 `.meta`。按证据记录通过项和实际未覆盖点。

## 验证结果

- Unity 6000.4.2f1 的运行时程序集编译通过。
- 本地行为检查共 15 项通过，使用正式导航策略计算。
- Unity 批处理 Play Mode 共 45 项通过，使用 GameApp 场景、编辑器模拟资源和项目 Prefab。覆盖 `UIManager` 接口封装、登录与公告、资源栏、跨层返回、失败回滚、快速跳转、对象池、系统浮层、Toast 和会话重建。
- `git diff --check` 与新增 Unity 脚本元数据检查通过。
