# UI 框架单例与多例界面支持设计规格

> 日期：2026-12-01
>
> 状态：已实现
> 关联计划：`docs/superpowers/plans/2026-12-01-ui-singleton-multi-instance.md`

---

## 1. 设计原因

### 1.1 背景与目标

当前 UI 框架经过 [2026-11-29 UI 框架整理](2026-11-29-ui-framework-cleanup-design.md) 后，已收口为单层 `UIManager`（3 个 partial：`UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`）。但在实例模型上仍存在四处硬编码的「1 Key = 1 实例」假设：

1. **单实例缓存字典**：`_stackModules` 与 `_freeModules` 均为 `Dictionary<string, IUIModule>`，同一 `moduleKey` 无法共存多个活跃实例。
2. **字符串驱动覆盖恢复**：`_openCoverVisibleByModule` 为 `Dictionary<string, List<string>>`，`RememberOpenCoverVisible` / `TryRestoreOpenCoverVisible` / `IsInActiveStack` 按 `module.Name` 匹配，多例共存时会发生同名覆盖冲突。
3. **活跃态与对象池态耦合**：模块关闭进池后仍滞留在 `_stackModules` / `_freeModules` 中占位，无法同时表达同一 `moduleKey` 下「N 个活跃实例 + M 个闲置待复用实例」。
4. **缺少实例级关闭能力**：外部关闭仅支持按 `moduleKey`（`Close(string)` / `CloseFree(string)`），多例打开后无法精确关闭指定实例或批量关闭同 Key 全部活跃实例。

本次目标是在**保留 `OpenFree` / `CloseFree` / `IsFreeShowing`、不破坏现有 27 个业务 `UIModule` 写法**的前提下，为 UI 框架建立统一的单例与多例实例模型，补齐实例级与按 Key 关闭语义，并保持对象池、栈覆盖恢复与共享资源栏行为一致。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 模式声明位置 | 新增 `UIInstanceMode`（`Singleton` / `Multiple`）枚举，在 `UIManager.RegisterModule` 与 `UIModuleRegistry` 中声明，默认 `Singleton` | 界面是单例还是多例属于界面固有属性，集中在注册表声明无需实例化即可知晓策略，避免不同调用点混用，且现有已注册模块零改动兼容 |
| 保留 `OpenFree` 系接口 | 保留 `OpenFree` / `CloseFree` / `IsFreeShowing`，本次仅扩展单例与多例支持 | 满足用户确认后的明确范围，保护 Toast 与断线重连遮罩脱离导航栈调度的既有行为，控制改动聚焦 |
| 实例存储与池化模型 | 移除 `_stackModules` / `_freeModules` 单例字典，改为「活跃容器（`_activeStack` + `_activeFreeModules`）+ 按 Key 分组的闲置池（`_pooledModules`）」两态分离 | 单例与多例共用一套生命周期与 `TimerManager` 延迟销毁池：单例同通道最多 1 个活跃实例，多例允许 N 个活跃实例；打开时优先复用闲置池中实例，池空再新建，避免高频多例弹窗反复异步加载与销毁 |
| 栈与覆盖恢复标识 | `_openCoverVisibleByModule` 改为 `Dictionary<IUIModule, List<IUIModule>>`，`OnModuleSelfHide`、覆盖记录、恢复显示和实例关闭全部基于 `IUIModule` 引用 | 彻底消除按 `string moduleKey` 查找导致的同名多例冲突，天然支持同名多例嵌套覆盖（`Open`）与叠加（`OpenAbove`）后的精准恢复 |
| 打开通道覆盖范围 | `Open` / `OpenAbove` / `OpenFree` 全通道均遵循注册的 `UIInstanceMode` | 底层两态分离 + 实例引用追踪后，全通道语义统一且无额外特殊分支，同时覆盖「多层同类型弹窗叠加（`OpenAbove`）」「同类型详情页套娃覆盖（`Open`）」「多条独立浮层（`OpenFree`）」全部场景 |
| 关闭 API 与语义 | 新增 `Close(IUIModule)`（自动识别栈/Free 通道）；保留 `Close(string)` / `CloseFree(string)` 对多例关闭对应通道下最顶层（最新打开）的 1 个实例；新增 `CloseAll(string)` 关闭该 Key 全部活跃实例 | `Open*` 已返回 `IUIModule` 句柄，补充 `Close(IUIModule)` 可精准关闭指定实例；按 Key 关闭沿用栈顶 LIFO 直觉；`CloseAll(string)` 解决一次清空同类型多例弹窗的需求并在栈内合并为单次覆盖恢复，避免中间态闪烁 |
| 查询与事件边界 | `IsShowing(string)` / `IsFreeShowing(string)` 扩展为“存在至少 1 个显示中实例”；`UIModuleShownEvent` / `UIModuleHiddenEvent` 与现有业务模块注册模式保持不变 | 遵循 `minimal-code-changes` 原则：现有监听者（`GameLoadCtrl`、`ResourceComponent`）无需修改即可兼容多例；`ResourceManager` 引用计数与 `EventManager` 实例级 owner 已天然支持同类型多实例 |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| 新增 `UIInstanceMode` 枚举并扩展 `UIManager.RegisterModule` 与 `UIModuleRegistry` 辅助注册签名 | 删除或改造 `OpenFree` / `CloseFree` / `IsFreeShowing` 调用点（`ToastHelper`、`GameLoadCtrl`） |
| 重构 `UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs` 为活跃态 + 闲置池两态模型与实例引用栈 | 修改现有 27 个业务 `UIModule` 代码或将其注册模式切换为 `Multiple` |
| 补齐 `Close(IUIModule)`、`CloseAll(string)`，适配 `Close(string)` / `CloseFree(string)` / `IsShowing` / `IsFreeShowing` / `EnumerateModules` | 修改 `UIModuleShownEvent` / `UIModuleHiddenEvent` 结构、新增多例统计查询或池容量上限配置 |
| 同步更新 `DevRecord/UIManager.md` | 修改 `BaseUIModule` 生命周期约定、`ResourceComponent` 算法、`SubUIModule` 或 `.prefab` 资源 |

### 1.4 参考

- 本项目核心代码：`Assets/Scripts/HotPatch/Core/UI/UI/UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`、`UILayerType.cs`、`Assets/Scripts/HotPatch/Core/UI/Module/UIModuleRegistry.cs`、`BaseUIModule.cs`、`IUIModule.cs`
- 关联集成点：`Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceComponent.cs`、`Assets/Scripts/HotPatch/Core/Resource/ResourceManager.cs`、`Assets/Scripts/HotPatch/Core/Event/EventManager.cs`
- 前序设计与文档：`docs/superpowers/specs/2026-11-29-ui-framework-cleanup-design.md`、`DevRecord/UIManager.md`
- 项目规范：`.agents/skills/minimal-code-changes/SKILL.md`、`.agents/skills/csharp-code-style/SKILL.md`、`.agents/skills/mvsc-ecs/SKILL.md`

---

## 2. 问答记录

> 按时间顺序记录前置工作流确认、阶段 1 方向与范围确认、阶段 2 全部 AskQuestion 及最终确认结果。

### 2.1 工作流、方向与范围确认

| 步骤 | 问题摘要 | 选项（节选） | 用户选择 |
|------|----------|--------------|----------|
| 前置确认 | 是否启用 superpowers 工作流推进本次任务？ | 启用 superpowers 工作流 / 直接实现 / 仅做分析 | 启用 superpowers 工作流（框架分析与设计原因确认 → 关键设计多选题 → 落盘设计文档与实施计划 → 实现验证） |
| 阶段 1 方向 | 是否认可「活跃/闲置池两态分离 + 实例引用驱动栈 + 注册期声明策略」的设计方向？ | 认可，进入阶段 2 / 方向需要调整 | 不去掉 `OpenFree` 接口（认可单例/多例架构方向，范围调整为保留 `OpenFree`） |
| 阶段 1 范围 | 关于 `OpenFree` 接口，本次需求确认采用哪种处理方式？ | 去掉 `OpenFree` 并按注册策略隔离 / 去掉 `OpenFree` 全部入栈 / 保留 `OpenFree` 仅实现单例与多例支持 | 保留 `OpenFree` 接口，本次仅实现单例与多例支持 |

### 2.2 阶段 2 细节澄清

| # | 问题 | 选项（节选） | 用户选择 |
|---|------|--------------|----------|
| 1 | 单例与多例模式希望在何处声明？ | 在 `UIModuleRegistry` / `RegisterModule` 通过枚举参数声明（默认 `Singleton`）/ 在 `BaseUIModule` 通过 `virtual` 属性声明 / 新增 `OpenMulti` 按次决定 | 在 `UIModuleRegistry` / `RegisterModule` 中通过枚举参数声明（如 `UIInstanceMode.Singleton` / `Multiple`，默认 `Singleton`） |
| 2 | 多例界面的打开通道范围与对象池复用策略选哪种？ | 全通道支持（`Open`/`OpenAbove`/`OpenFree`）且与单例共用按 Key 分组的闲置对象池 / 全通道支持但多例关闭直销毁 / 仅 `OpenAbove`/`OpenFree` 支持多例 | 全通道支持（`Open` / `OpenAbove` / `OpenFree` 均按注册模式生效），且多例与单例共用按 Key 分组的闲置对象池（复用 `AutoDestroyTime` 延迟销毁；打开时优先从池复用，池空才新建） |
| 3 | 多例界面打开多个实例后，关闭 API 与按 Key 关闭的语义选哪种？ | 新增 `Close(IUIModule)` + `Close(string)`/`CloseFree(string)` 关最顶层 1 个 + 新增 `CloseAll(string)` / 按 Key 直接关全部 / 不加 `CloseAll(string)` | 新增 `Close(IUIModule module)` 精确关闭指定实例（自动识别栈/Free）；保留 `Close(string)` / `CloseFree(string)` 对多例关闭该 Key 最顶层（最新打开）的 1 个实例；并补充 `CloseAll(string moduleKey)` 关闭该 Key 全部活跃实例 |
| 4 | 查询接口、框架事件与现有业务模块的改动范围选哪种？ | 最小改动（扩展 `IsShowing`/`IsFreeShowing` 语义、不改事件与现有业务注册、更新文档）/ 事件增 `Module` 字段并加统计查询 / 同时切换部分现有模块为 `Multiple` | 最小改动：`IsShowing` / `IsFreeShowing` 扩展为“存在至少 1 个显示中实例”；`UIModuleShownEvent` / `UIModuleHiddenEvent` 保持现结构不变；现有已注册模块全部保持默认 `Singleton`，同步更新 `DevRecord/UIManager.md` |

### 2.3 阶段 2 最终方案确认

| 问题 | 用户选择 |
|------|----------|
| 是否确认以上完整方案？ | 确认方案，进入阶段 3 编写设计文档 |

---

## 3. 设计规格

### 3.1 架构

```text
业务 / Core 调用方
        │  Open / OpenAbove / OpenFree / Close(key|module) / CloseFree / CloseAll(key?)
        ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                    UIManager (Game.Core, L3 单例)                        │
│  UIManager.cs       : UIRoot、UILayers、ModuleRegistration(Type,Layer,  │
│                       UIInstanceMode)、门面 API、EnumerateModules       │
│  UIManager.Stack.cs : _activeStack (List<IUIModule>)                    │
│                       _activeFreeModules (List<IUIModule>)              │
│                       _openCoverVisibleByModule (Dict<IUIModule, List>) │
│                       PrepareModuleForOpen / 栈与 Free 调度 / 覆盖恢复   │
│  UIManager.Pool.cs  : _pooledModules (Dict<string, List<IUIModule>>)    │
│                       _poolTimerIds (Dict<IUIModule, int>)              │
│                       TryAddToPool / 池取出复用 / TimerManager 延迟销毁  │
└───────────────┬─────────────────────────────────────────┬───────────────┘
                │ 管理活跃与池中实例                        │ 回调 OnModuleSelfHide(this)
                ▼                                         │
          IUIModule / BaseUIModule<T> ────────────────────┘
                │
                ├─ UIAssetLoader → ResourceManager (每次 InstantiateAsync 独立克隆 + 独立引用计数)
                └─ EventManager (owner = 实例引用 this，同类型多实例互不干扰)
```

实例状态流转：

```text
              [未创建]
                 │ CreateInstance (且 TryEnter 通过)
                 ▼
   ┌───────► [活跃态] ◄─────────── 优先取出复用 + 取消定时器 (TryEnter 通过)
   │     (_activeStack 或                      │
   │      _activeFreeModules)                  │
   │             │                             │
   │  单例再开    │ Close / CloseAll /          │
   │  复用置顶    │ OnModuleSelfHide            │
   └─────────────┤                             │
                 ├── AutoDestroyTime == 0 ──► [Dispose 销毁]
                 ├── AutoDestroyTime < 0  ──► [闲置池 _pooledModules，常驻无定时器]
                 └── AutoDestroyTime > 0  ──► [闲置池 _pooledModules + Timer] ──到期──► [Dispose 销毁]
```

### 3.2 文件布局

```text
Assets/Scripts/HotPatch/Core/UI/
├── UI/
│   ├── UIInstanceMode.cs          [新增] UIInstanceMode 枚举（Singleton / Multiple）及 .meta
│   ├── UIManager.cs               [修改] ModuleRegistration 增加 UIInstanceMode、RegisterModule 可选参数、
│   │                                     IsShowing/IsFreeShowing/EnumerateModules 适配活跃列表
│   ├── UIManager.Stack.cs         [修改] 移除 _stackModules/_freeModules 字典，改为 _activeStack +
│   │                                     _activeFreeModules + 实例引用覆盖表；新增 PrepareModuleForOpen、
│   │                                     Close(IUIModule)、CloseAll(string)
│   └── UIManager.Pool.cs          [修改] 新增 _pooledModules 按 Key 分组闲置池；支持常驻缓存(<0)、
│                                         立即销毁(==0)、延迟销毁(>0) 与池中检索/取出/清理
└── Module/
    └── UIModuleRegistry.cs        [修改] 内部 Register<TModule> 辅助函数增加可选 instanceMode 参数
                                          （默认 UIInstanceMode.Singleton），现有注册条目保持默认不变

文档同步：
└── DevRecord/UIManager.md         [修改] 补充单例/多例注册方式、实例关闭/批量关闭 API 与闲置池模型说明
```

### 3.3 对外与内部 API

#### `UIInstanceMode`（`namespace Game.Core`）

```csharp
namespace Game.Core
{
    public enum UIInstanceMode
    {
        Singleton,
        Multiple,
    }
}
```

#### `UIManager`（`namespace Game.Core`）

```csharp
public sealed partial class UIManager : GameSingleObject<UIManager>
{
    public void RegisterModule(string moduleKey, Type moduleType, UILayerType layer = UILayerType.Middle,
        UIInstanceMode instanceMode = UIInstanceMode.Singleton);

    // 打开接口全通道按注册的 UILayerType 与 UIInstanceMode 生效
    public IUIModule Open(string moduleKey, OpenOption option = OpenOption.Cover);
    public IUIModule Open<TData>(string moduleKey, TData data, OpenOption option = OpenOption.Cover);
    public IUIModule OpenAbove(string moduleKey);
    public IUIModule OpenAbove<TData>(string moduleKey, TData data);
    public IUIModule OpenFree(string moduleKey);
    public IUIModule OpenFree<TData>(string moduleKey, TData data);

    // 关闭接口
    public void Close(string moduleKey);        // 关闭 _activeStack 中该 Key 最顶层（最新）的 1 个实例
    public void Close(IUIModule module);        // 精确关闭指定实例（自动识别位于 _activeStack 或 _activeFreeModules）
    public void CloseFree(string moduleKey);    // 关闭 _activeFreeModules 中该 Key 最顶层（最新）的 1 个实例
    public void CloseAll();                     // 关闭并清空 _activeStack 全部界面（不触碰 Free 通道）
    public void CloseAll(string moduleKey);     // 关闭 _activeStack 与 _activeFreeModules 中该 Key 的全部活跃实例

    // 查询接口（对多例：只要对应通道存在至少 1 个未销毁且 IsShow 为 true 的实例即返回 true）
    public bool IsShowing(string moduleKey);
    public bool IsFreeShowing(string moduleKey);

    internal IEnumerable<IUIModule> EnumerateModules(); // 遍历 _activeStack + _activeFreeModules
    internal void OnModuleSelfHide(IUIModule module);   // 按实例引用从所属活跃列表移除、进池并在栈通道恢复下层
}
```

### 3.4 生命周期、对象池与错误处理

1. **打开与实例获取（`PrepareModuleForOpen`）**：
   - 未注册 `moduleKey`：记录 `GameLogger.LogError`（`Channel.UI`）并返回 `null`。
   - `Singleton` 模式：优先在目标通道活跃列表（`_activeStack` 或 `_activeFreeModules`）中反向查找同名且未销毁的活跃实例；若找到则检查 `existing.TryEnter()`，通过后直接复用并移至该列表末尾（置顶），不通过则返回 `null` 且保持原状态不变。
   - `Multiple` 模式（或 `Singleton` 当前无活跃实例）：
     1. 先从 `_pooledModules[moduleKey]` 头部（FIFO，优先复用闲置最久、退场动画最可能已结束的实例）检视有效未销毁实例（顺手清理无效/已销毁脏项）。
     2. 若命中闲置实例，**先调用 `pooled.TryEnter()`**；若返回 `false` 直接返回 `null`（不移出池、不取消定时器）；通过后再移出 `_pooledModules` 并取消其池定时器。
     3. 若池空，则 `Activator.CreateInstance(registration.ModuleType, moduleKey) as IUIModule` 创建新实例；创建失败打错误日志返回 `null`；若 `created.TryEnter()` 返回 `false`，立即调用 `DisposeModule(moduleKey, created)` 避免泄漏并返回 `null`。
   - 打开流程保持不变：
     - `OpenStack`：先从 `_activeStack` 移除目标自身（仅对复用的活跃单例有效）→ `isClearActivates` 为 `true` 时清空栈并进池，否则以目标实例引用 `module` 为 key 记录当前仍 `IsShow` 的栈内实例集合并隐藏栈（不进池）→ `SetParent(registration.Layer)` → 压入 `_activeStack` 顶部 → 由外层调用 `Show()` / `Show(data)`。
     - `OpenAboveStack`：`SetParent(layer ?? registration.Layer)` → 移除旧位置（若有）并压入 `_activeStack` 顶部 → 外层调用 `Show(...)`。
     - `OpenFreeModule`：`SetParent(layer)` → 移除旧位置（若有）并压入 `_activeFreeModules` 顶部 → 外层调用 `Show(...)`。

2. **关闭、自关闭与覆盖恢复**：
   - `Close(string moduleKey)`：从 `_activeStack` 尾部反向找到第一个同名有效实例，走 `CloseStackModule(module)`；若未找到打 `LogWarning`（与现有一致）。
   - `CloseFree(string moduleKey)`：从 `_activeFreeModules` 尾部反向找到第一个同名有效实例，走 `CloseFreeModule(module)`；未找到静默返回（与现有一致）。
   - `Close(IUIModule module)`：`module == null` 静默返回；依次检查是否位于 `_activeStack`（走 `CloseStackModule`）或 `_activeFreeModules`（走 `CloseFreeModule`）；均不在（如已被用户点击关闭按钮自关闭）则静默返回，不产生误报警告。
   - `CloseStackModule(IUIModule module)`：
     - 从 `_activeStack` 移除；若已 `IsDestroy` 则清理 `_openCoverVisibleByModule.Remove(module)` 后返回。
     - 记录 `wasShowing = module.IsShow` → `HideModule(module, playExitAnim: true)` → `TryAddToPool(module)`。
     - 若 `wasShowing` 为 `true`，执行 `RestoreStackAfterClose(module)`（先尝试按实例引用恢复 `_openCoverVisibleByModule.Remove(module, ...)` 中仍在 `_activeStack` 且未销毁的实例；若未恢复任何实例，则恢复当前有效栈顶模块）。
     - 若 `wasShowing` 为 `false`（关闭的是被上层 `Open` 盖住的隐藏实例），仅移除 `_openCoverVisibleByModule.Remove(module)`，避免把底层界面误恢复到当前顶层界面之上。
   - `CloseAll(string moduleKey)`：
     - **栈通道**：反向收集 `_activeStack` 中全部 `module.Name == moduleKey` 的实例（仅在存在匹配项时分配小列表），先全部从 `_activeStack` 移除，再逐个隐藏并进池；记录是否有任一关闭实例 `wasShowing == true`。从关闭前可见的匹配实例出发恢复覆盖记录。记录指向同批关闭的实例时，沿该实例的覆盖记录继续查找仍在栈内的页面。清理本批所有覆盖记录后，若关闭过可见实例且没有恢复任何页面，则尝试恢复当前有效栈顶。
     - **Free 通道**：反向收集 `_activeFreeModules` 中全部 `module.Name == moduleKey` 的实例，移除、逐个隐藏并进池。
   - `OnModuleSelfHide(IUIModule module)`：
     - `_closingModule` 守卫跳过管理器主动关闭的重入（保持现有机制）。
     - 若 `_activeStack.Remove(module)` 成功：进池并执行 `RestoreStackAfterClose(module)`。
     - 否则若 `_activeFreeModules.Remove(module)` 成功：进池。

3. **对象池策略（`UIManager.Pool.cs`）**：
   - `TryAddToPool(IUIModule module)`：
     - `module == null || module.IsDestroy` 直接返回。
     - 先 `CancelPoolTimer(module)`。
     - `module.AutoDestroyTime == 0f`：确保从 `_pooledModules` 移除并立即 `DisposeModule(module.Name, module)`。
     - `module.AutoDestroyTime < 0f`：加入 `_pooledModules[module.Name]`（去重）并 `SetParent(UIPool)`，**不启动销毁定时器**（常驻缓存，直到下次复用或 `UIManager.OnRelease` 统一释放）。
     - `module.AutoDestroyTime > 0f`：加入 `_pooledModules[module.Name]`（去重）并 `SetParent(UIPool)`；若 `TimerManager.Instance == null` 则打警告并立即 `DestroyPooledModule(module)`；否则启动延迟定时器并记录 `_poolTimerIds[module]`。
   - `OnPoolExpired(IUIModule module)`：移除定时器记录；若模块仍在显示或位于 `_activeStack` / `_activeFreeModules` 则打 `LogError` 并跳过；否则执行 `DestroyPooledModule(module)` 从 `_pooledModules` 移除并 `DisposeModule`。
   - `DisposeAllModules()`（`UIManager.OnRelease()` 调用）：依次释放 `_activeStack`、`_activeFreeModules` 与 `_pooledModules` 中全部模块实例，并清空全部集合与辅助缓存，确保登出重建 `GameCenter` 零泄漏。

4. **边界与错误处理**：
   - **加载中关闭**：模块在异步加载期间 `_isShow == true`；无论是管理器 `Close` 还是自关闭 `Hide`，都会按实例移入 `_pooledModules` 并设 `_parent = UIPool`；加载完成后 `BaseUIModule.ApplyLoadedGUI` 按 `_isShow == false` 自动挂载至 `UIPool` 并失活；加载期间若再次被复用，`_parent` 更新为目标层且 `_isShow` 恢复为 `true`。
   - **退场动画期间复用**：由于闲置池按 FIFO 取出最久未用的实例，同 Key 多例高频开关时优先复用已结束动画的实例；即使复用正在播放退场动画的实例，`BaseUIModule.ShowGUI` 已内置 `StopExitAnim()` 安全复位。
   - **异常隔离**：保留 `CloseAllInternal` 与 `DisposeModule` 中已有的 `try-catch`，单模块隐藏或销毁异常不阻断其余模块清理；不在普通查询/关闭路径新增冗余 `try-catch`。

### 3.5 GameContext 与集成点

- `GameContext` 初始化顺序不变：L0（`EventManager` / `TimerManager` / `ResourceManager`）→ L3（`UIManager`）。
- `UIModuleRegistry.RegisterAll(this)` 签名不变，内部 `Register<TModule>` 新增默认参数 `UIInstanceMode instanceMode = UIInstanceMode.Singleton`，现有 23 条注册语句零改动。
- `ResourceComponent` 通过 `UIManager.Instance.EnumerateModules()` 遍历 `_activeStack` + `_activeFreeModules`，天然支持同 Key 多例按 Transform 兄弟序计算资源栏归属。
- `ToastHelper` 与 `GameLoadCtrl` 调用 `OpenFree` / `CloseFree` / `IsFreeShowing` 保持完全兼容。

### 3.6 本次范围外 & 后续预留

| 本次不做 | 后续预留 |
|----------|----------|
| 移除 `OpenFree` / `CloseFree` / `IsFreeShowing` | 若后续决定彻底收口自由浮层，可在 `ModuleRegistration` 中增加栈策略字段平滑迁移 |
| 限制单个 `moduleKey` 的最大多例数或池容量上限 | 需要时可在 `ModuleRegistration` 中追加可选容量配置，无需改动整体两态结构 |
| `UIModuleShownEvent` / `UIModuleHiddenEvent` 携带实例引用或新增多例统计查询 | 现有事件均为 `readonly struct`，后续有业务需要时可向后兼容追加字段或查询方法 |
| 将现有 27 个业务模块中的具体面板切换为 `Multiple` | 业务需求明确后在 `UIModuleRegistry.cs` 对应行传 `UIInstanceMode.Multiple` 即可生效 |

### 3.7 验收标准

- [x] 新增 `Assets/Scripts/HotPatch/Core/UI/UI/UIInstanceMode.cs`（含 `.meta`），`UIManager.RegisterModule` 与 `UIModuleRegistry` 支持 `UIInstanceMode` 参数且默认为 `Singleton`。
- [x] `UIManager` 移除 `_stackModules` / `_freeModules` 单例字典，完整落地 `_activeStack` + `_activeFreeModules` + `_pooledModules` 两态分离及基于 `IUIModule` 实例引用的覆盖恢复表。
- [x] `Open` / `OpenAbove` / `OpenFree` 全通道按 `UIInstanceMode` 正确工作：单例同通道复用置顶，多例优先复用闲置池、池空新建；`TryEnter()` 失败时既不破坏池状态也不泄漏新实例。
- [x] `Close(IUIModule)`、`Close(string)`、`CloseFree(string)`、`CloseAll()`、`CloseAll(string)`、`OnModuleSelfHide(IUIModule)`、`IsShowing(string)`、`IsFreeShowing(string)`、`AutoDestroyTime`（`<0 / ==0 / >0`）与 `OnRelease()` 清理语义全部与规格一致。
- [x] `Assembly-CSharp` 编译 0 Error（并核对 `Assembly-CSharp-Editor` 无受影响错误），`git diff --check` 通过。
- [x] 按 `csharp-code-style` 与 `minimal-code-changes` 完成复核，并同步更新 `DevRecord/UIManager.md`。
