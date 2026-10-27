# UI 框架移植（ProjectM → Game.Core + MVSC-ECS）设计规格

> 日期：2026-09-26  
> 状态：已审阅 / 实现中  
> 关联计划：`docs/superpowers/plans/2026-09-26-ui-framework-port.md`（writing-plans 完成后填写）

---

## 1. 设计原因

### 1.1 背景与目标

客户端已有 GameCore（`GameContext` / `ResourceManager` / YooAsset）与 **MVSC + ECS** 业务分层设计（见 `DevRecord/MVSC-ECS.md`），但 L3 **UIManager** 尚未实现。外部导出包 `UIFrameworkExport` 来自 qt 项目，包含成熟的 **UIModule + BaseGUI + 图集** 管线，其资源加载依赖 qt 的 `AssetManager` / Patch，无法原样并入本仓库。

**Phase 1 目标：** 将导出包中的 UI **核心运行时**、**UIComponents Runtime**、**图集运行时 + Editor** 适配迁入 HotPatch，用 `ResourceManager` 替代 `AssetManager`；以 `Resources/UIRoot.prefab` 作为唯一 Canvas 分层来源；注册 L3 `UIManager`，使后续 MVS 业务可按 `UIModule + GUI` 落地，且职责边界符合 MVSC-ECS（View 只展示与转发 Event，UIModule 管面板生命周期与 Model/Service 编排，System 不引用 UI）。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 移植策略 | **适配移植**，非整包合并 | 避免双资源系统（ResourceManagement vs YooAsset）；对齐 `FrameWork.md` 已有 Manager |
| MVSC 映射 | UIManager(L3) → 模块调度；BaseGUI=View；BaseUIModule=UIModule | 与 `MVSC-ECS.md` 系统界面（MVS）一致；Controller 仍只管玩法 HUD 开关 |
| UIRoot | `Assets/Resources/UIRoot.prefab`，Resources 实例化 | 用户指定「采用现在的 UIRoot」；启动链不依赖 YooAsset 加载根节点 |
| Canvas 层 | **精简 UILayerType**，映射现有 6 个子层 | Prefab 节点名为 Base/Middle/Popup/Top/Guide/Loading，不改为 qt 命名 |
| UI Prefab 地址 | YooAsset Res 包 `Prefabs/UI/{moduleRelativePath}` | 与 Resources 下历史路径习惯一致；由 `BasicResPath`（或等价常量类）统一 |
| 图集 | 保留 qt 运行时流程 + Editor 工具；常量可配置 | Phase 1 范围包含 atlas runtime/editor；与 UIComponents 解耦除 BaseUIModule 动画 |
| 第三方 | **UIComponents**（`UI/` + `UIAnim/`，原 FpUI 导出包） | `BaseUIModule` 依赖 `UIAnimationCommonTrigger` |
| qt 依赖剥离 | 去掉 CrashSight、TOD、Stage、ECS、旧 Event 命名空间 | 编译通过且边界清晰；追踪改为 GameLogger 或空操作 |
| 模块注册 | 保留 UIModuleManager 注册表模式；类型扫描或显式 Register Phase 1 二选一 | 实现计划内采用**显式 Register**（YAGNI），避免反射扫描 Editor 差异 |
| Init 顺序 | L3 `UIManager` 在 `ResourceManager` 之后注册 | Prefab 异步/同步加载依赖 Res 包；UIRoot 用 Resources |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| UIManager 生命周期、UIRoot 实例化、UILayers 绑定 | 具体业务面板（Bag/Shop 等） |
| UIModuleManager Open/Close/Hide、模块池与销毁策略（沿用 qt 逻辑适配） | ControllerManager / ECS World |
| BaseGUI / BaseGUILogic / BaseUIModule 适配 ResourceManager | qt `ThirdParty/ResourceManagement` |
| SpriteAtlasLoader + SpriteAtlasUtils + AtlasInfo 运行时 | 业务配表驱动 UI |
| BuildAtlas + CheckUIPrefabAtlas Editor | PopupManager、UIComponent 全集（Phase 1 不做） |
| 与 EventManager 对接（View BroadcastEvent 约定文档化） | NetworkManager、Service 实现 |

**MVSC 硬规则（移植后代码审查项）：**

- `BaseGUI` / GUI 子类：禁止 HTTP、禁止直接 Open 其他模块（应 Event）；禁止写 ECS。
- `BaseUIModule`：可读 Model、调 Service、刷新 View；不 Enqueue 改世界 Command（玩法 HUD 由 Controller 编排）。
- 后续 System：不得引用 UIManager（已有架构约束，UI 框架不破坏）。

### 1.4 参考

- 本项目：`DevRecord/MVSC-ECS.md`、`DevRecord/GameCore.md`、`DevRecord/ResourceManager.md`、`DevRecord/FrameWork.md`
- 导出包：`C:\Users\Administrator\Desktop\111\UIFrameworkExport\README.md`
- 现有 Prefab：`Assets/Resources/UIRoot.prefab`

---

## 2. 问答记录

### 2.1 设计方向确认

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| 方向确认 | 适配移植 vs 整包合并 vs 骨架 | **认可适配移植**，进入阶段 2 |

### 2.2 细节澄清

| # | 问题 | 用户选择 |
|---|------|----------|
| 1 | Phase 1 范围（多选） | 核心模块栈、图集运行时、图集 Editor |
| 2 | UIAnim 依赖 | **UIComponents Runtime**（`UIAnim/`） |
| 3 | 资源路径 | UIRoot Resources；业务 UI YooAsset `Prefabs/UI/` |
| 4 | GameContext | **注册并启用 UIManager** |
| 5 | Canvas 层 | **采用现有 `Resources/UIRoot.prefab`** |
| 6 | 层级映射 | **精简枚举映射 6 层**（不改 Prefab 节点名） |
| 7 | 指定 UIRoot 文件 | `Assets/Resources/UIRoot.prefab` |

### 2.3 方案最终确认

| 步骤 | 用户选择 |
|------|----------|
| 更新 UIRoot 约束后 | **确认，继续阶段 3** |

---

## 3. 设计规格

### 3.1 架构

```mermaid
flowchart TB
    subgraph GameCore_L3["L3 Game.Core"]
        UIM[UIManager GameSingleObject]
    end

    subgraph UI_Runtime["Game.Core.UI 运行时"]
        UL[UILayers 绑定 UIRoot]
        UMM[UIModuleManager]
        BUM[BaseUIModule]
        BG[BaseGUI View]
        BGL[BaseGUILogic]
    end

    subgraph Res["L0 ResourceManager"]
        YS[YooAsset Res 包]
    end

    subgraph Atlas["图集"]
        SAL[SpriteAtlasLoader]
        SAU[SpriteAtlasUtils]
    end

    UIM --> UL
    UIM --> UMM
    UIM --> SAL
    UMM --> BUM
    BUM --> BGL
    BGL --> BG
    BUM -->|InstantiateAsync| YS
    SAL --> YS
    BG -->|BroadcastEvent| EM[EventManager]
```

**MVS 数据流（系统界面，Phase 1 只铺轨）：**

用户点击 → `BaseGUI` 发 Event →（后续）UIModule 调 Service → Helper 更新 Model → Event 刷新 UIModule → GUI 显示。

### 3.2 UILayerType 与 UIRoot 节点映射

现有 Prefab 子节点（均在根 `UIRoot` RectTransform 下）：

| Prefab 节点 | 精简 UILayerType | 典型用途 |
|-------------|------------------|----------|
| BaseLayer | Base | 常驻 HUD / 底栏 |
| MiddleLayer | Middle | 常规全屏/半屏界面（**默认层**） |
| PopupLayer | Popup | 弹窗 |
| TopLayer | Top | 顶层提示 / 阻塞 UI |
| GuideLayer | Guide | 引导遮罩 |
| LoadingLayer | Loading | 加载遮罩 |

**实现约定：**

- `UILayers.SetupFromInstance(GameObject uiRootInstance)`：根对象为 Prefab 实例；`_rootUILayer` 即带 CanvasScaler 的根 RectTransform。
- 各层为子物体 RectTransform（各自带 Canvas 时，`UILayers.GetLayerCanvas` 沿用 qt 逻辑：按层 Canvas sortingOrder 管理）。
- qt 原枚举中未使用的值（Hud/Lower/Upper/Timeline/Debug 等）在 Phase 1 **删除或 Obsolete 映射到 Middle**，避免误导。

**UIRoot 加载：**

- `UIManager.OnInit`：`Resources.Load<GameObject>("UIRoot")` → `Object.Instantiate` → `DontDestroyOnLoad`（若尚未存在）。
- 禁止 Phase 1 从 YooAsset 加载 UIRoot（与用户路径决策一致）。
- 若实例已存在（重复 Init），复用并 LogWarning。

### 3.3 文件布局

```text
Assets/Scripts/HotPatch/
  Core/UI/                          # L3 门面 + UI 框架（统一目录）
    UI/                             # UIManager、UILayers、View 基类
    Module/                         # UIModuleManager、BaseUIModule、注册
    Atlas/                          # SpriteAtlas* 运行时
    System/                         # 预留：业务 UIModule + GUI
    Gameplay/                       # 预留：玩法 HUD View
Assets/Scripts/ThirdParty/UIComponents/  # UI 控件 + UIAnim + 图集相关（原 FpUI 导出包，已去品牌）
Assets/Scripts/ThirdParty/SharedUtility/ # 通用 Editor/Runtime 工具（原 FPUtility）
Assets/Editor/BuildAtlas/             # 图集 Editor（自导出包）
Assets/Tools/ToolsForArt/Editor/CheckUIPrefabAtlas/
```

**程序集：**

- 新增或扩展 HotPatch 主程序集引用：`UniTask`、`YooAsset`（经 ResourceManager）、`UIComponents.Runtime` 等 asmdef。
- **不**引入 `ProjectM.Core`、`Asset`（ResourceManagement）程序集。

**命名空间约定：**

- L3 门面与 Canvas 层：`Game.Core`（`UIManager`、`UILayers`、`UILayerType`、`BasicResPath`）
- UI 框架：`Game.Core.UI.Module` / `Game.Core.UI.View` / `Game.Core.UI.Atlas` / `Game.Core.UI.Internal` / `Game.Core.UI.Events`

### 3.4 资源加载适配

**UIResourceLoader（内部）：**

- 异步：`ResourceManager.Instance.InstantiateAsync(location, parent)`，返回可 Release 的句柄（封装 `ResHandle` + GameObject）。
- 同步路径：仅 Editor 或明确标注的 fallback；运行时默认异步。
- 释放：模块 Close/Dispose 时 `ResourceManager.Release` + 销毁实例；与 qt `LoaderProxy` 生命周期对齐。

**路径：**

- `BasicResPath.GetUIPath(moduleName)` → `"Prefabs/UI/" + moduleName`（moduleName 含相对子路径，如 `Bag/BagPanel`）。
- 图集：`SpriteAtlasUtils` 保留 `AtlasRootPath` / `SpriteRootPath` / `atlas/atlasinfo` 小写路径；Editor 常量可在 `BuildAltasHelper` 中改为本项目美术目录（实现计划中列出待改常量表）。

### 3.5 对外 API（Phase 1）

```csharp
// Game.Core — L3 门面
public sealed class UIManager : GameSingleObject<UIManager>
{
    public void Open(string moduleKey, object data = null);
    public void Close(string moduleKey);
    public void CloseAll();
    public bool IsShowing(string moduleKey);
    public Transform GetLayer(UILayerType layer);
}

// Game.Core.UI.Module — 模块注册（Phase 1 显式）
public static class UIModuleRegistry
{
    public static void RegisterAll(); // 内部 Register<T>(key, defaultLayer, ...)
}

// 业务基类（示意）
public abstract class BaseUIModule<T> : ... where T : BaseGUI { }
public abstract class BaseGUI : ... // FindComponents + 无业务
```

`UIManager.Open` 委托 `UIModuleManager`；Init 时 `UIModuleManager.Setup()` + `UIModuleRegistry.RegisterAll()`。

### 3.6 生命周期 / 错误处理

| 阶段 | 行为 |
|------|------|
| UIManager.OnInit | Load UIRoot → UILayers 绑定 → UIModuleManager.Setup → Register → SpriteAtlasLoader 挂载到 UIRoot 或同级 DDOL 节点 |
| UIManager.OnUpdate | 可选：模块 autoDestroy 计时（若保留 qt 逻辑） |
| UIManager.OnRelease | CloseAll → UIModuleManager.Dispose → 销毁 UIRoot 实例（非 Resources 资产）→ 反注册图集回调 |
| Load 失败 | GameLogger.LogError；模块保持未加载；不抛异常 |
| 重复 Open | 沿用 qt：已显示则 Refresh；加载中则忽略或排队（实现时与 qt 行为一致并文档化） |

### 3.7 GameContext 集成

- 在 `GameContext.RegisterGameManagers` L3 段取消注释并添加：`AddGameManager<UIManager>(GameManagerName.UIManager)`。
- 顺序：`ResourceManager` 已注册在前；UIManager 不依赖 NetWorkManager。
- `GameInit` / 主场景：确保在 HotPatch 启动后 UIManager 可 Init（若 UIRoot 需在 Patch 阶段之前显示，Patch 仍用 `InitialCtrl.UICanvas`，二者分离——Patch UI 不进 UIModuleManager）。

### 3.8 Phase 1 范围外 & Phase 2 预留

| Phase 1 不做 | Phase 2 预留 |
|--------------|--------------|
| UIComponent 全集（Tab、TableView 封装等） | 按需迁入 `Core/UI/Widgets` |
| PopupManager | 弹窗栈与 PopupLayer 策略 |
| 示例 Bag 面板 + Model/Service | 第一个 MVS 竖切 |
| UIModule 反射自动注册 | 代码生成或程序集扫描 |
| qt TOD / 全屏关渲染 / CrashSight | QualityManager 或 Track SDK 挂钩 |
| YooAsset Collector 批量配置 | 文档 + CI 检查 UI 地址 |

### 3.9 验收标准

- [ ] 工程编译通过（HotPatch + Editor BuildAtlas），无 `ProjectM.*` / `Asset.AssetManager` 引用残留于 UI 核心路径。
- [ ] 运行进入 HotPatch 后：`UIManager` Init 成功，场景中存在 DDOL 的 `UIRoot` 实例，6 层 Transform 可被 `GetLayer` 取得。
- [ ] 注册一个**内部测试模块**（可在 Editor/Dev 专用程序集或 `#if UNITY_EDITOR`）Open/Close 成功，Prefab 从 `Prefabs/UI/...` 加载。
- [ ] `SpriteAtlasLoader` 订阅 `SpriteAtlasManager.atlasRequested` 无异常；Editor 可打开 BuildAtlas 窗口。
- [ ] `git diff` 符合 MVSC：BaseGUI 无 Service/Model 直接引用示例；DevRecord 补充 UIManager 模块索引（实现后按 dev-record skill）。
- [ ] `Assembly-CSharp-Editor` 或对应 Editor csproj 编译通过（图集工具）。

---

## Spec 自检（Agent）

- [x] 无 TBD：路径与 UIRoot 文件已定点
- [x] Scope 适合单次实现计划（核心+图集+UIComponents，不含业务 UI）
- [x] 与 MVSC-ECS、GameCore 无自相矛盾
