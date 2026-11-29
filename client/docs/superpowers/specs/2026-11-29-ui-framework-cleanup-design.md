# UI 框架整洁与精简重构设计规格

> 日期：2026-11-29  
> 状态：已实现  
> 关联计划：`docs/superpowers/plans/2026-11-29-ui-framework-cleanup.md`

---

## 1. 设计原因

### 1.1 背景与目标

本项目 UI 框架位于 `Assets/Scripts/HotPatch/Core/UI/`，经多轮迭代裁剪（移除 SceneUI、MainHud、UIModuleProxy、Query 等）后，当前仍遗留三类结构性冗余：

1. **双层转发 + 静态状态割裂**：`UIManager`（L3 `GameSingleObject<UIManager>` 实例）几乎全量透传给静态 5-partial 的 `UIModuleManager`，目录与命名重叠且静态字典需在 `Setup` / `Dispose` 中手动复位；`UILayers` 另起一套手写单例与 `ResetInstance()`。
2. **绕路的关闭通知闭环**：模块自关闭先广播 `UIModuleHideEvent`，`UIModuleManager` 订阅事件处理退栈/进池；管理器主动 `Close`/`CloseAll`/`CloseFree` 时又不得不维护 `_suppressedHideCallbacks` 抑制表来防止重入。
3. **碎片文件、死代码与重复逻辑**：存在多个空壳/单接口微文件（`BasicResPath`、`UIModulePoolItem`、`IModuleEventSource`、`ISubEventHandler`）、一批全项目 0 调用的 API/事件/钩子、`Hide` 与 `HideImmediately` 重复逻辑、`LoadSprite` 与 `LoadAtlas` 重复实现、`SubUIModule` 冗余 `bool?` 状态与空钩子，以及 13 个无子类访问的 `protected` 字段。

本次目标是在**保持 27 个现有业务 `UIModule` 写法兼容**的前提下，对核心 UI 框架做中等力度整理：收口冗余层次、消除死代码与绕路回调，让架构清晰、代码简洁易读，且天然契合登出重建 `GameCenter` 的生命周期。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 管理层收口 | 将静态 `UIModuleManager` 合并进 `UIManager` 的 3 个精简 partial（`UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`），删除 `UIModuleManager` 类及 `Module/UIManager/` 目录 | 消除双层薄壳与同名目录；模块栈、自由层、对象池状态随 `UIManager` 实例创建/释放自动重置，贴合登出重建 `GameCenter` 流程，并防止业务绕过 `UIManager` 直调底层 |
| 层级容器归属 | 保留 `Core/UI/UI/` 与 `Core/UI/Module/` 目录；`UILayers` 去掉手写单例与 `ResetInstance()`，由 `UIManager` 实例持有 | 避免大面积文件移动和 `.meta` 抖动，同时让 `UILayers` 生命周期与 `UIManager` 的 UIRoot 严格一致，减少隐式全局状态 |
| 自关闭回流机制 | 模块自关闭（`Hide`/`HideImmediately`）直接调用 `UIManager.Instance?.OnModuleSelfHide(this)`；管理器主动关闭走 `IUIModule` 显式接口方法 `HideFromManager(bool playExitAnim)` | 框架内部强关联直接通信最清晰；彻底删除 `UIModuleHideEvent`、`_suppressedHideCallbacks` 及 3 处 `try/finally` 抑制模板代码；显式接口实现兼容 Unity Mono/IL2CPP/HybridCLR |
| 池延迟销毁实现 | 删除 `UIModulePoolItem.cs`，在 `UIManager.Pool.cs` 内用 `Dictionary<string, int> _poolTimerIds` 直接对接 `TimerManager.AddDelay` / `Remove` / `RemoveByOwner` | `TimerManager` 已原生提供 `int` 句柄与 `owner` 批量清理，无需额外包装类与每模块分配对象 |
| 死代码与微文件清理 | 删除 `BasicResPath.cs`、`IModuleEventSource.cs`、`ISubEventHandler.cs` 及全项目 0 调用 API/钩子；框架事件只留 `UIModuleShownEvent` 与 `UIModuleHiddenEvent` | 遵循项目 `minimal-code-changes` 规范，去掉无实际消费者的抽象和 0 订阅事件，降低阅读与维护成本 |
| 基类兼容性与可见性 | `BaseUIModule` / `SubUIModule` 生命周期回调改为 `virtual` 空实现（不批量改 27 个现有业务文件）；保留 `rootGUI` 命名与 `BaseUIModule.Anim.cs` 拆分；无子类访问的 `protected` 字段收口为 `private` | 兼顾整洁与低风险：新界面不再被迫写空 `OnHide`/`OnDispose`，老业务模块零破坏，且尊重已暂存的动画拆分 |
| 子模块动态加载 | 保留 `SubUIModule` 动态加载能力，删掉未使用的 `AddSubModule(ISubUIModule, string, Transform)` 重载及 0 使用钩子（保留业务在用的 `OnParentHide`） | 保留近期修过重试逻辑的能力，同时移除冗余重载与无用回调，将 `bool? _previousIsShow` 简化为 `bool _isActiveShown` |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| `Core/UI/UI/` 与 `Core/UI/Module/` 下核心框架类的收口、去重与精简 | 批量修改 27 个业务 `GamePlay/UI/UIModule/*.cs` 中的空生命周期方法或重命名 `rootGUI` |
| `Core/Event/Events/UIModuleFrameworkEvents.cs` 清理无订阅事件 | 改动 `Core/UI/Atlas/`、`Core/UI/SimpleListView/`、`ToastHelper.cs` |
| 同步 3 处受收口影响的调用点（`BaseMenuTabsSubUIModule`、`ResourceComponent`、`MatchScreen`）与 `UIModuleRegistry` | 改动 `MatchScreen` 安全区核心计算算法或 `ResourceComponent` 业务策略 |
| 同步更新 `DevRecord/UIManager.md` | 改动 `GuiScriptGenerator` 模板或任何 `.prefab` 资源 |

### 1.4 参考

- 本项目核心代码：`Assets/Scripts/HotPatch/Core/UI/UI/`、`Assets/Scripts/HotPatch/Core/UI/Module/`、`Assets/Scripts/HotPatch/Core/Event/Events/UIModuleFrameworkEvents.cs`
- 关联管理器：`Assets/Scripts/HotPatch/Core/Common/GameContext.cs`、`Assets/Scripts/HotPatch/Core/Common/GameCenter.cs`、`Assets/Scripts/HotPatch/Core/Common/GameLoadCtrl.cs`、`Assets/Scripts/HotPatch/Core/Timer/TimerManager.cs`
- 关联业务集成：`Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceComponent.cs`、`Assets/Scripts/HotPatch/GamePlay/UI/UIModule/BaseMenuTabsSubUIModule.cs`
- 模块文档：`DevRecord/UIManager.md`
- 项目规范：`.agents/skills/minimal-code-changes/SKILL.md`、`.agents/skills/csharp-code-style/SKILL.md`、`.agents/skills/mvsc-ecs/SKILL.md`

---

## 2. 问答记录

> 记录前置确认、阶段 1 方向确认与阶段 2 全部 AskQuestion 的选择结果。

### 2.1 工作流、力度与设计方向确认

| 步骤 | 问题/摘要 | 选项（节选） | 用户选择 |
|------|-----------|--------------|----------|
| 前置 1 | 是否启用 Superpowers 工作流？ | 启用 Superpowers 工作流 / 直接按确认范围重构实施 | 启用 Superpowers 工作流（先确认设计理由与问答、出设计文档，再实施） |
| 前置 2 | 希望本次 UI 框架的整理力度到哪一层？ | 中等重构 / 轻量清理 / 深度重构 | 中等重构（收口重复结构/微型文件/死代码/绕路回调，保持 27 个业务 UIModule 外部用法兼容） |
| 阶段 1 确认 | 是否认可「单层收口 + 精简基类 + 直接回调」设计方向与原因？ | 认可，进入阶段 2 细节澄清 / 需要调整 | 认可，进入阶段 2 细节澄清 |

### 2.2 阶段 2 细节澄清

| # | 问题 | 选项（节选） | 用户选择 |
|---|------|--------------|----------|
| 1 | 收口 `UIModuleManager` 后，管理层的代码组织方式倾向哪种？ | 合并为 `UIManager` 少量 partial（2–3 个文件）/ 单文件 `UIManager.cs` / 内部持有一个非静态协作者 | 合并为 `UIManager` 的少量 partial（2–3 个文件），删除 `UIModuleManager` 类与重复目录 |
| 2 | 目录布局与 `UILayers` 单例如何处理？ | 保留两大目录 + `UILayers` 由 `UIManager` 实例持有 / 保留 `UILayers.Instance` 单例 / 扁平合并目录 | 保留 `Core/UI/UI` 与 `Core/UI/Module` 两大目录，仅移除 `Module/UIManager/` 子目录与空壳文件；`UILayers` 改为由 `UIManager` 实例持有（去掉独立单例与 `ResetInstance`） |
| 3 | `SubUIModule` 的动态加载能力与未使用钩子如何处理？ | 保留动态加载 + 删多余重载与 0 使用钩子（保留 `OnParentHide`）/ 移除动态加载 / 保留全部钩子 | 保留动态加载能力（精简多余重载），删除 0 使用的 `ISubEventHandler`/`NotifyEvent` 与多余钩子（保留业务在用的 `OnParentHide`） |
| 4 | 基类生命周期签名与无订阅框架事件如何处理？ | 改 `virtual` 空实现（不动 27 业务文件）+ 仅保留 `Shown`/`Hidden` 2 事件 / 同步清 27 业务文件 / 保持 `abstract` | 生命周期回调改为 `virtual` 空实现（不批量改动 27 个现有业务文件）；仅保留在用的 `UIModuleShownEvent` / `UIModuleHiddenEvent`，移除其余 3 个无订阅事件 |
| 5 | 暂存的 `BaseUIModule.Anim.cs` 与模块自关闭回流方式如何处理？ | 保留拆分并理顺边界 + 内部直接回调通知 `UIManager` / 保持 `Anim.cs` 原样不动 | 保留 `BaseUIModule.Anim.cs` 拆分并顺手理顺其与 Hide 流程边界；模块自关闭改由内部直接回调通知 `UIManager` |

### 2.3 阶段 2 最终方案确认

| 问题 | 用户选择 |
|------|----------|
| 是否确认以上完整重构方案？ | 确认方案，进入阶段 3 编写设计文档 |

---

## 3. 设计规格

### 3.1 架构

```text
业务 / Core 调用方
        │
        ▼
┌────────────────────────────────────────────────────────────────┐
│                  UIManager (Game.Core, L3 单例)                 │
│  UIManager.cs        : UIRoot 生命周期、UILayers、模块注册、门面 │
│  UIManager.Stack.cs  : 栈界面 / 自由浮层 / 覆盖恢复 / 自关闭回流 │
│  UIManager.Pool.cs   : TimerManager 延迟回收销毁                │
└───────────┬──────────────────────────┬─────────────────────────┘
            │ 持有                     │ 管理 IUIModule（Open/Close/HideFromManager）
            ▼                          ▼
     UILayers (实例)          BaseUIModule<T> (+ .Anim.cs)
     RootUiLayer / Layer         ▲  │  自关闭直调 OnModuleSelfHide(this)
                                 │  │  对外广播 UIModuleShownEvent / HiddenEvent
                           BaseGUILogic<T> ◄──── SubUIModule<T>
                                 │                     │
                                 ▼                     ▼
                              BaseGUI           UIAssetLoader (Prefab/Asset)
```

核心数据流变更：
- **打开（栈/浮层）**：`UIManager.Open / OpenAbove / OpenFree` → `TryGetOrCreateModule` → `SetParent` → 取消池定时器 → `module.Show(...)` → 内部按需异步加载 Prefab → 绑定 `BaseGUI` + `MatchScreen` + 动画触发器 → `OnInit` → `OnShow` → 广播 `UIModuleShownEvent`。
- **管理器关闭**：`UIManager.Close / CloseFree / CloseAll` → `module.HideFromManager(playExitAnim)` → 不回流 `OnModuleSelfHide` → 管理器直接完成退栈、进池、恢复下层界面（`RestoreShow()`）。
- **模块自关闭**（如 `BtnClose`、`BtnPopupBack`、Toast 播完、加载失败自恢复）：`module.Hide()` / `HideImmediately()` → 执行隐藏生命周期与广播 `UIModuleHiddenEvent` → 直调 `UIManager.Instance?.OnModuleSelfHide(this)` → 管理器退栈、进池并恢复下层界面。

### 3.2 文件布局

保留 `Core/UI/UI/` 与 `Core/UI/Module/` 两大目录，变更清单如下：

```text
Assets/Scripts/HotPatch/Core/UI/
├── UI/
│   ├── UIManager.cs                [修改] 核心生命周期、UIRoot、UILayers 持有、注册与对外门面
│   ├── UIManager.Stack.cs          [新增] 栈界面与自由浮层管理、覆盖恢复、自关闭回流
│   ├── UIManager.Pool.cs           [新增] 基于 TimerManager 的延迟销毁池
│   ├── UILayers.cs                 [修改] 移除静态单例/ResetInstance/ResetEventSystem
│   ├── UILayerType.cs              [保留]
│   ├── BaseGUI.cs                  [微调] 保持与 GuiScriptGenerator 兼容
│   ├── BaseGUILogic.cs             [修改] 移除死接口/SetPosition/LoadMatchScreen/冗余重载
│   ├── MatchScreen.cs              [修改] 改从 UIManager.Instance?.RootUiLayer 读取根 RectTransform
│   ├── ToastHelper.cs              [保留]
│   └── BasicResPath.cs             [删除]（连同 .meta）
├── Module/
│   ├── IUIModule.cs                [修改] 精简成员，增加 HideFromManager(bool)
│   ├── ISubUIModule.cs             [修改] 移除 ISubEventHandler 参数
│   ├── IShowHandler.cs             [新增] 从 SubUIModule.cs 独立迁出
│   ├── BaseUIModule.cs             [修改] 收口字段/合并隐藏路径/virtual 钩子/内收 LoadMatchScreen 与 DeactivateView
│   ├── BaseUIModule.Anim.cs        [修改] 保留拆分，专注进出场动画触发器状态与控制
│   ├── SubUIModule.cs              [修改] 移除 0 使用钩子与 ISubEventHandler，bool? 简化为 bool
│   ├── UIAssetLoader.cs            [修改] 合并 LoadSprite / LoadAtlas 为泛型 LoadAssetAsync<TAsset>
│   ├── UIModuleName.cs             [保留]
│   ├── UIModuleRegistry.cs         [修改] RegisterAll(UIManager) 注入实例，移除多余非泛型重载
│   ├── IModuleEventSource.cs       [删除]（连同 .meta）
│   ├── ISubEventHandler.cs         [删除]（连同 .meta）
│   ├── UIModulePoolItem.cs         [删除]（连同 .meta）
│   └── UIManager/                  [删除整个目录及 5 个 UIModuleManager.*.cs 与 .meta]
├── Atlas/                          [不动]
└── SimpleListView/                 [不动]

外围同步（最小集合）：
- Assets/Scripts/HotPatch/Core/Event/Events/UIModuleFrameworkEvents.cs [修改] 仅留 UIModuleShownEvent / UIModuleHiddenEvent
- Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceComponent.cs   [修改] 改调 UIManager.Instance.EnumerateModules() / GetLayer(...)
- Assets/Scripts/HotPatch/GamePlay/UI/UIModule/BaseMenuTabsSubUIModule.cs [修改] UIModuleManager.IsOpen → UIManager.Instance.IsShowing
- DevRecord/UIManager.md                                                [修改] 同步文档
```

### 3.3 对外与内部 API

#### `UIManager`（`namespace Game.Core`）

```csharp
public sealed partial class UIManager : GameSingleObject<UIManager>
{
#if UNITY_EDITOR || UNITY_STANDALONE
    public const float DefaultAutoDestroyTime = 15f;
#else
    public const float DefaultAutoDestroyTime = 20f;
#endif

    public bool IsReady { get; }
    public RectTransform RootUiLayer { get; }

    public void Load(Action onComplete);
    public void RegisterModule(string moduleKey, Type moduleType, UILayerType layer = UILayerType.Middle);
    public bool IsModuleRegistered(string moduleKey);

    public IUIModule Open(string moduleKey, bool isClearActivates = false);
    public IUIModule Open<TData>(string moduleKey, TData data, bool isClearActivates = false);
    public IUIModule OpenAbove(string moduleKey, UILayerType? layer = null);
    public IUIModule OpenAbove<TData>(string moduleKey, TData data, UILayerType? layer = null);
    public IUIModule OpenFree(string moduleKey, UILayerType layer = UILayerType.Popup);
    public IUIModule OpenFree<TData>(string moduleKey, TData data, UILayerType layer = UILayerType.Popup);

    public void Close(string moduleKey);
    public void CloseAll();
    public void CloseFree(string moduleKey);

    public bool IsShowing(string moduleKey);
    public bool IsFreeShowing(string moduleKey);
    public RectTransform GetLayer(UILayerType layer);

    internal IEnumerable<IUIModule> EnumerateModules();
    internal void OnModuleSelfHide(IUIModule module);
}
```

#### `IUIModule` / `ISubUIModule` / `IShowHandler<TData>`（`namespace Game.Core.UI.Module`）

```csharp
public interface IShowHandler<TData>
{
    void OnShowData(TData data);
}

public interface IUIModule
{
    string Name { get; }
    bool IsLoaded { get; }
    bool IsShow { get; }
    bool IsDestroy { get; }
    float AutoDestroyTime { get; }

    void SetParent(Transform parent);
    void Show();
    void Show<TData>(TData data);
    void RestoreShow();
    void Hide();
    void HideImmediately();
    void HideFromManager(bool playExitAnim);
    void Dispose();
}

public interface ISubUIModule
{
    void Setup(Transform root, bool isParentShow, bool isSelfShow = true);
    void Setup(string prefabName, Transform parent, bool isParentShow, bool isAutoLoad = true);
    void OnParentActive(bool active);
    void Show();
    void Show<TData>(TData data);
    void Hide();
    void Dispose();
}
```

#### `BaseGUILogic<T>`（`namespace Game.Core.UI.View`）

- 保留 `public T rootGUI => _rootGUI;`、`IsShow`、`IsDestroy`、`RegisterEvent<T>`、`UnregisterEvent<T>`、`UnregisterAllEvents`、`BroadcastEvent<T>`、`Show`、`Hide`、`Dispose`。
- `protected void SetGUI(Transform guiTransform)`、`protected void ClearGUI()`。
- 保留 2 个 `AddSubModule` 重载：
  - `protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShow = true) where TSub : class, ISubUIModule, new()`
  - `protected TSub AddSubModule<TSub>(string prefabName, Transform parent, bool isAutoLoad = true) where TSub : class, ISubUIModule, new()`
- `protected void DisposeSubModules()`、`protected void RefreshSubModuleActive()`。

#### `BaseUIModule<T>` + `BaseUIModule.Anim.cs`（`namespace Game.Core.UI.Module`）

- 所有内部字段均为 `private`；`_path` 移除（直接使用 `_moduleName` 作为 Prefab 地址）。
- `public virtual float AutoDestroyTime => UIManager.DefaultAutoDestroyTime;`。
- 生命周期钩子全部改为 `protected virtual` 空实现：`OnInit`、`AddInitEventListener`、`RemoveInitEventListener`、`OnShow`、`AddShowEventListener`、`RemoveShowEventListener`、`OnHide`、`OnDispose`、`OnReShow`、`ShowGUI`。
- `Hide()` → `HideInternal(playExitAnim: true, notifyManager: true)`；`HideImmediately()` → `HideInternal(playExitAnim: false, notifyManager: true)`；显式接口实现 `void IUIModule.HideFromManager(bool playExitAnim)` → `HideInternal(playExitAnim, notifyManager: false)`。
- `LoadMatchScreen()` 为 `BaseUIModule` 私有方法，直接读取 `rootGUI.Main` 挂载 `MatchScreen(StretchMode.FullScreen)`。
- `BaseUIModule.Anim.cs` 负责 `CacheAnimationTriggers`、`TryPlayExitAnim`、`StopExitAnim`、`PlayEnterAnim`、`ResetAnimState`，退场动画全部结束时回调 `BaseUIModule.cs` 中的 `DeactivateView()`。

#### `SubUIModule<T>`（`namespace Game.Core.UI.Module`）

- 所有内部字段收口为 `private`；`bool? _previousIsShow` 改为 `bool _isActiveShown`。
- 保留 `protected virtual` 钩子：`OnInit`、`OnDispose`、`AddInitEventListener`、`RemoveInitEventListener`、`AddShowEventListener`、`RemoveShowEventListener`、`OnShow`、`OnHide`、`OnParentHide`。
- 保留静态绑定与动态异步加载（含加载失败复位 `_isSelfShow = false` 以支持重试）。
- `Dispose()` 在 `_isInited` 为 `true` 时再调用 `RemoveInitEventListener` / `RemoveShowEventListener` / `OnDispose`，防止动态加载未完成即销毁引发空引用。

#### `UIAssetLoader`（`namespace Game.Core.UI.Internal`）

- 保留对外签名 `LoadPrefab` / `LoadPrefabAsync`、`LoadSprite` / `LoadSpriteAsync`、`LoadAtlas` / `LoadAtlasAsync`、`Release`、`ReleaseInstance`（兼容 `Atlas/` 与 `ResourceComponent`）。
- 内部将 `LoadSpriteAsync` 与 `LoadAtlasAsync` 合并委托给统一的私有 `LoadAssetAsync<TAsset>(string location, string operationName, Action<TAsset, ResHandle> onComplete)`。

### 3.4 生命周期、对象池与错误处理

1. **初始化与登出重建**：
   - `UIManager.OnInit()` 调用 `Load(null)`；`GameCenter` 的 `WorkQueue` 再次调用 `UIManager.Instance.Load` 时因 `_isReady == true` 直接回调完成。
   - `OnRelease()` 依次：释放 `_resourceComponent` → 取消全部池定时器（`TimerManager.Instance?.RemoveByOwner(this)` + 清空 `_poolTimerIds`）→ 释放 `_stackModules` 与 `_freeModules` 中全部模块 → 清空栈与覆盖记录 → `Unbind()` 层级 → 释放 `_uiRootInstance` → `_isReady = false`。
2. **栈覆盖与恢复**：
   - `Open(name, isClearActivates: true)` 直接关闭并清空当前栈、进池、清空 `_openCoverVisibleByModule`。
   - `Open(name, isClearActivates: false)` 先记录当前栈中处于 `IsShow` 的模块列表，再以不进池模式隐藏当前栈，随后将目标模块压顶并显示；当该目标模块关闭时按记录调用 `RestoreShow()` 恢复被盖住的界面并重放打开入参；若无覆盖记录则恢复当前栈顶模块。
   - 去掉 `Open`/`OpenAbove` 中先于 `Show()` 的多余 `DoLoad()` 调用，统一由 `Show()` 触发加载。
3. **对象池延迟销毁**：
   - `AutoDestroyTime < 0f`：常驻不进池销毁。
   - `AutoDestroyTime == 0f`：立即销毁并从 `_stackModules`/`_freeModules` 移除。
   - `AutoDestroyTime > 0f`：移动到 `UILayerType.UIPool`，取消旧定时器后通过 `TimerManager.Instance.AddDelay(delay, ..., this)` 登记新定时器；若 `TimerManager.Instance == null` 则打警告并立即销毁。
   - 重新打开模块时取消对应定时器；定时器到期时若模块仍在 `_activeStack` 中则打错并跳过销毁，否则移除并 `Dispose`。
4. **错误处理与异步加载竞态**：
   - 保留基类边界必要的 `try-catch`：`UIManager.DisposeModule`、`UIManager.CloseAllInternal`、`BaseUIModule.ApplyLoadedGUI`、`BaseUIModule.RunHideLifecycle`、`BaseUIModule.Dispose`（`try/finally` 确保状态复位与实例回收）、`UIAssetLoader.LoadPrefabAsync`。
   - 加载中关闭：`BaseUIModule` 通过 `_isLoading` + `_isShow` 守卫处理；加载完成若已销毁立即释放实例，若已关闭则挂到父节点并失活；加载失败触发 `HideImmediately()` 通知 `UIManager` 退栈并恢复下层界面。

### 3.5 GameContext 与集成点

- `GameContext` 注册顺序不变：L0（`EventManager` / `TimerManager` / `ResourceManager`）→ L3（`UIManager`）。
- `UIModuleRegistry.RegisterAll(this)` 由 `UIManager.Load` 传入当前 `UIManager` 实例，避免静态回调耦合。
- `ResourceComponent` 通过 `UIManager.Instance.EnumerateModules()` 遍历模块、通过 `UIManager.Instance.GetLayer(UILayerType.UIPool)` 获取隐藏挂载点。
- `MatchScreen.InitScreen()` 通过 `UIManager.Instance?.RootUiLayer` 获取 Canvas 根 `RectTransform`。
- `BaseMenuTabsSubUIModule` 统一改调 `UIManager.Instance.IsShowing(moduleName)`。

### 3.6 本次范围外 & 后续预留

| 本次不做 | 后续预留 |
|----------|----------|
| 批量删除 27 个业务 `UIModule` 里的空 `OnHide`/`OnDispose` 或重命名 `rootGUI` | 新建或改动业务界面时按需省略空覆写 |
| 重构 `Atlas/`、`SimpleListView/`、`MatchScreen` 算法、`ToastHelper` | 可独立按需优化 |
| `PopupManager` 弹窗队列、异步加载 `CancellationToken` | 后续 Phase 扩展时直接在 `UIManager` 与 `UIAssetLoader` 上扩展 |

### 3.7 验收标准

- [ ] `Core/UI/Module/UIManager/` 目录及 `BasicResPath.cs`、`UIModulePoolItem.cs`、`IModuleEventSource.cs`、`ISubEventHandler.cs`（含 `.meta`）全部移除，无孤立 `.meta` 或失效引用。
- [ ] `UIManager` 收口为 3 个精简 partial 文件（`UIManager.cs`、`UIManager.Stack.cs`、`UIManager.Pool.cs`），`UILayers` 由 `UIManager` 实例持有且无静态单例。
- [ ] 全项目无 `UIModuleManager`、`UIModuleHideEvent`、`UIModuleDeactiveEvent`、`UIGuiLoadedEvent`、`ISubEventHandler`、`IModuleEventSource`、`BasicResPath`、`UIModulePoolItem` 残留引用。
- [ ] 现有 27 个业务 `UIModule` 仅 `BaseMenuTabsSubUIModule.cs` 有 1 行门面调用修正，其余业务文件零改动且全部编译通过。
- [ ] `dotnet build Assembly-CSharp.csproj`（及编辑器工程如有需要）0 Error；`git diff --check` 无空白/格式错误。
- [ ] `DevRecord/UIManager.md` 已同步更新。
