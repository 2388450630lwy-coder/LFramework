# UI 框架整洁与精简重构 Implementation Plan

> 执行者按复选框跟踪进度。项目要求用户明确授权后才提交 Git。

**目标**　将分散的双层 UI 管理结构、绕路关闭回调、死代码和重复实现收口为清晰简洁的单层框架，保持 27 个现有业务 `UIModule` 写法兼容。

**架构**　`UIManager`（3 个精简 partial：`UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`）统一持有 `UILayers`、模块注册、栈/自由浮层与延迟回收池；模块自关闭直调 `UIManager.Instance?.OnModuleSelfHide(this)`，管理器主动关闭调用 `IUIModule.HideFromManager(bool)`；基类（`BaseGUILogic`、`BaseUIModule` + `.Anim`、`SubUIModule`）收口内部状态与重复路径，生命周期钩子改为 `virtual` 空实现。

**设计基线**　[2026-11-29-ui-framework-cleanup-design.md](../specs/2026-11-29-ui-framework-cleanup-design.md)

---

## 任务 1 · 事件与接口精简及微文件清理

- [x] 精简 `Assets/Scripts/HotPatch/Core/Event/Events/UIModuleFrameworkEvents.cs`，仅保留 `UIModuleShownEvent` 与 `UIModuleHiddenEvent`，删除无订阅的 `UIGuiLoadedEvent`、`UIModuleDeactiveEvent` 及待替换的 `UIModuleHideEvent`。
- [x] 新增 `Assets/Scripts/HotPatch/Core/UI/Module/IShowHandler.cs`（`Game.Core.UI.Module` 命名空间）及 `.meta`。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/Module/IUIModule.cs`：移除 `IModuleEventSource` 继承、`CanShow`、`DoLoad`、`Init`、`SetAutoDestroyTime`，增加 `HideFromManager(bool playExitAnim)`。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/Module/ISubUIModule.cs`：移除两个 `Setup` 重载中的 `ISubEventHandler` 参数。
- [x] 删除无用微文件及其 `.meta`：
  - `Assets/Scripts/HotPatch/Core/UI/UI/BasicResPath.cs`
  - `Assets/Scripts/HotPatch/Core/UI/Module/IModuleEventSource.cs`
  - `Assets/Scripts/HotPatch/Core/UI/Module/ISubEventHandler.cs`
  - `Assets/Scripts/HotPatch/Core/UI/Module/UIModulePoolItem.cs`

## 任务 2 · `UILayers` 与 `UIManager` 单层收口

- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/UI/UILayers.cs`：移除 `_instance`/`Instance`/`ResetInstance()` 与未使用的 `ResetEventSystem()`，作为普通实例类由 `UIManager` 持有。
- [x] 重写 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.cs`：改为 `sealed partial class UIManager`，声明 `DefaultAutoDestroyTime` 与 `UiRootAddress`，持有 `UILayers` 实例并提供 `RootUiLayer`/`GetLayer`，负责 UIRoot 生命周期、`RegisterModule`/`IsModuleRegistered`、`EnumerateModules` 及全部对外门面 API。
- [x] 新增 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.Stack.cs`（含 `.meta`）：实现栈/自由模块字典、单一 `_activeStack` 列表、覆盖可见记录 `_openCoverVisibleByModule`、统一 `TryGetOrCreateModule`、打开/关闭/恢复与 `OnModuleSelfHide(IUIModule)` 直连回流。
- [x] 新增 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.Pool.cs`（含 `.meta`）：用 `Dictionary<string, int> _poolTimerIds` 直接对接 `TimerManager.AddDelay` / `Remove` / `RemoveByOwner` 实现延迟销毁。
- [x] 删除整个 `Assets/Scripts/HotPatch/Core/UI/Module/UIManager/` 目录及其 5 个 `UIModuleManager.*.cs` 文件与 `.meta`。
- [x] 更新 `Assets/Scripts/HotPatch/Core/UI/Module/UIModuleRegistry.cs`：`RegisterAll(UIManager manager)` 接收 `UIManager` 实例并移除未使用的非泛型 `Register` 重载。

## 任务 3 · 基类、子模块与资源加载精简

- [x] 检查 `Assets/Scripts/HotPatch/Core/UI/UI/BaseGUI.cs` 保持整洁及与 `GuiScriptGenerator` 兼容。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/UI/BaseGUILogic.cs`：移除 `ISubEventHandler`/`IModuleEventSource`/`HasEventListener`/`SetPosition`/`LoadMatchScreen`/`SetActiveByScale` 及未使用的第 3 个 `AddSubModule` 重载；保留 `rootGUI` 与两个 `AddSubModule<TSub>` 重载并抽公共校验；新增 `ClearGUI()`。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/Module/BaseUIModule.cs` 与 `BaseUIModule.Anim.cs`：
  - 所有无子类访问的 `protected` 字段收口为 `private`；删除 `_path`/`_canShow`/`CanShow`/`IsLoading`/`SetAutoDestroyTime`/`_autoDestroyTime`。
  - `AutoDestroyTime` 改为 `public virtual float AutoDestroyTime => UIManager.DefaultAutoDestroyTime;`。
  - 生命周期钩子 `OnInit`/`OnShow`/`OnHide`/`OnDispose` 改为 `virtual` 空实现。
  - 合并 `Hide()`、`HideImmediately()`、`IUIModule.HideFromManager(bool)` 到 `HideInternal(bool playExitAnim, bool notifyManager)`。
  - 将 `LoadMatchScreen()` 内收至 `BaseUIModule.cs` 并直接复用 `rootGUI.Main`；将 `DeactivateView()` 归位至 `BaseUIModule.cs`；`BaseUIModule.Anim.cs` 专注动画触发器缓存、启停与状态复位。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/Module/SubUIModule.cs`：
  - 移除 `ISubEventHandler`/`NotifyEvent`、`OnPostInit`/`OnParentShow`/`OnSelfShow`/`OnSelfHide`/`IsSetActiveByScale` 及 `UIGuiLoadedEvent` 广播，保留 `OnParentHide()` 与动态加载。
  - `bool? _previousIsShow` 简化为 `bool _isActiveShown`；内部字段全部收口为 `private`；`OnInit`/`OnDispose` 改为 `virtual` 空实现；`Dispose()` 在 `_isInited` 守卫下注销监听与调用 `OnDispose()`。
- [x] 精简 `Assets/Scripts/HotPatch/Core/UI/Module/UIAssetLoader.cs`：将 `LoadSpriteAsync` 与 `LoadAtlasAsync` 的重复逻辑合并为统一私有泛型 `LoadAssetAsync<TAsset>`。

## 任务 4 · 外围最小同步

- [x] 更新 `Assets/Scripts/HotPatch/Core/UI/UI/MatchScreen.cs`：`UILayers.Instance.RootUiLayer` → `UIManager.Instance?.RootUiLayer`。
- [x] 更新 `Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceComponent.cs`：`UIModuleManager.EnumerateModules()` → `UIManager.Instance.EnumerateModules()`，`UILayers.Instance.GetLayer(...)` → `UIManager.Instance.GetLayer(...)`。
- [x] 更新 `Assets/Scripts/HotPatch/GamePlay/UI/UIModule/BaseMenuTabsSubUIModule.cs`：`UIModuleManager.IsOpen(moduleName)` → `UIManager.Instance.IsShowing(moduleName)`。

## 任务 5 · 验证与文档更新

- [x] 全库 `git grep` 确认无已删除符号（`UIModuleManager`、`UIModuleHideEvent`、`UIModuleDeactiveEvent`、`UIGuiLoadedEvent`、`ISubEventHandler`、`IModuleEventSource`、`BasicResPath`、`UIModulePoolItem`）残留引用。
- [x] 编译验证：使用同步当前文件集合的构建工程执行 `dotnet build` 验证 `Assembly-CSharp` 0 Error（并核对 `Assembly-CSharp-Editor` 无受影响错误）。
- [x] 执行 `git diff --check` 确认无空白或换行符问题，按 `csharp-code-style` 与 `minimal-code-changes` 逐文件复核。
- [x] 同步更新 `DevRecord/UIManager.md`，更新设计文档状态为 `已实现` 并勾选本计划复选框。
