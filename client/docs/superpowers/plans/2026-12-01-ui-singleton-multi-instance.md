# UI 框架单例与多例界面支持 Implementation Plan

> 执行者按复选框跟踪进度。项目要求用户明确授权后才提交 Git。

**目标**　在保留 `OpenFree` / `CloseFree` / `IsFreeShowing`、不破坏现有 27 个业务 `UIModule` 写法的前提下，为 UI 框架建立统一的单例与多例实例模型，补齐实例级与按 Key 批量关闭能力，并保持对象池、栈覆盖恢复与共享资源栏行为一致。

**架构**　新增 `UIInstanceMode`（`Singleton` / `Multiple`）并在 `UIManager.RegisterModule` 与 `UIModuleRegistry` 声明（默认 `Singleton`）；移除 `_stackModules` / `_freeModules` 单例字典，改为活跃容器（`_activeStack` + `_activeFreeModules`）与按 Key 分组闲置池（`_pooledModules`）两态分离；覆盖恢复表 `_openCoverVisibleByModule`、自关闭回调 `OnModuleSelfHide` 及关闭路径全面基于 `IUIModule` 实例引用驱动。

**设计基线**　[2026-12-01-ui-singleton-multi-instance-design.md](../specs/2026-12-01-ui-singleton-multi-instance-design.md)

---

## 任务 1 · 实例模式枚举与注册表扩展

- [x] 新增 `Assets/Scripts/HotPatch/Core/UI/UI/UIInstanceMode.cs`（`Game.Core` 命名空间，包含 `Singleton` 与 `Multiple`）及对应 `.meta`。
- [x] 更新 `Assets/Scripts/HotPatch/Core/UI/Module/UIModuleRegistry.cs`：内部 `Register<TModule>` 辅助方法新增默认参数 `UIInstanceMode instanceMode = UIInstanceMode.Singleton`，并透传给 `manager.RegisterModule(...)`；现有已注册条目保持默认 `Singleton` 不变。

## 任务 2 · `UIManager` 门面与注册元数据适配

- [x] 更新 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.cs`：
  - `ModuleRegistration` 增加 `UIInstanceMode InstanceMode`。
  - `RegisterModule` 增加可选参数 `UIInstanceMode instanceMode = UIInstanceMode.Singleton`。
  - `IsShowing(string moduleKey)` 改为检查 `_activeStack` 中是否存在同名、未销毁且 `IsShow` 为 `true` 的活跃实例。
  - `IsFreeShowing(string moduleKey)` 改为检查 `_activeFreeModules` 中是否存在同名、未销毁且 `IsShow` 为 `true` 的活跃实例。
  - `EnumerateModules()` 改为依次遍历 `_activeStack` 与 `_activeFreeModules`。

## 任务 3 · 闲置对象池重构（`UIManager.Pool.cs`）

- [x] 更新 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.Pool.cs`：
  - 新增 `Dictionary<string, List<IUIModule>> _pooledModules` 按 `moduleKey` 分组保存闲置实例。
  - 提供池检索/取出辅助：`PeekValidPooledModule(string moduleKey)`（FIFO 取最久闲置有效实例，顺手清理已销毁脏项）、`RemoveFromPool(IUIModule module)`、`DisposePooledModules()`。
  - 更新 `TryAddToPool(IUIModule module)`：
    - `AutoDestroyTime == 0f`：确保移出池并立即 `DisposeModule`。
    - `AutoDestroyTime < 0f`：加入 `_pooledModules[module.Name]`（去重）并 `SetParent(UIPool)`，不启动定时器（常驻缓存）。
    - `AutoDestroyTime > 0f`：加入 `_pooledModules[module.Name]`（去重）、`SetParent(UIPool)` 并登记 `TimerManager` 延迟销毁定时器。
  - 更新 `OnPoolExpired(IUIModule module)`：检查 `module.IsShow || _activeStack.Contains(module) || _activeFreeModules.Contains(module)` 守卫后再销毁。
  - 更新 `DestroyPooledModule(IUIModule module)`：从 `_pooledModules` 移除并 `DisposeModule`。

## 任务 4 · 栈/自由通道调度、实例引用覆盖恢复与关闭 API（`UIManager.Stack.cs`）

- [x] 重构 `Assets/Scripts/HotPatch/Core/UI/UI/UIManager.Stack.cs`：
  - 移除 `_stackModules` 与 `_freeModules` 字典；新增 `_activeFreeModules`（`List<IUIModule>`）。
  - 将 `_openCoverVisibleByModule` 改为 `Dictionary<IUIModule, List<IUIModule>>`，`_openCoverScratch` 改为 `List<IUIModule>`。
  - 新增统一获取逻辑 `PrepareModuleForOpen(List<IUIModule> activeList, string moduleKey, string operation, out ModuleRegistration registration)`：
    - `Singleton` 优先复用目标通道活跃实例并校验 `TryEnter()`。
    - `Multiple`（或单例无活跃实例）先查闲置池并先校验 `TryEnter()`，通过后再出池并取消池定时器；池空则实例化并在 `TryEnter()` 失败时及时 `DisposeModule`。
  - 适配 `OpenStack`、`OpenAboveStack`、`OpenFreeModule` 使用 `PrepareModuleForOpen` 与实例引用覆盖记录。
  - 新增 `Close(IUIModule module)`：自动识别位于 `_activeStack` 或 `_activeFreeModules` 并精确关闭。
  - 更新 `Close(string moduleKey)` 与 `CloseFree(string moduleKey)`：从对应活跃列表尾部反向查找同名有效实例并关闭（多例默认关闭最新/最顶层 1 个）。
  - 新增 `CloseAll(string moduleKey)`：关闭 `_activeStack` 与 `_activeFreeModules` 中该 Key 全部活跃实例；栈通道批量移除后统一做一次覆盖恢复，避免中间态闪烁与覆盖表泄漏。
  - 更新 `CloseStackModule` / `CloseFreeModule` / `OnModuleSelfHide(IUIModule)` / `RestoreStackAfterClose(IUIModule)` / `TryRestoreOpenCoverVisible(IUIModule)` / `DisposeAllModules()` 全面基于实例引用与三集合（`_activeStack`、`_activeFreeModules`、`_pooledModules`）清理。

## 任务 5 · 文档同步与编译/代码规范验证

- [x] 同步更新 `DevRecord/UIManager.md`（补充 `UIInstanceMode`、`Close(IUIModule)`、`CloseAll(string)` 及活跃/闲置池两态约定）。
- [x] 更新设计文档状态为 `已实现` 并填写关联计划路径；勾选本计划全部复选框。
- [x] 编译验证：校验 `Assembly-CSharp`（包含新增的 `UIInstanceMode.cs`）0 Error，以及 `Assembly-CSharp-Editor` 无受影响错误。
- [x] 执行 `git diff --check` 确认无空白/格式问题，并按 `csharp-code-style` 与 `minimal-code-changes` 逐文件自检。
