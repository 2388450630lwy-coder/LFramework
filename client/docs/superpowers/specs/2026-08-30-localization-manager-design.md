# LocalizationManager 设计规格

> 日期：2026-08-30  
> 状态：已实现  
> 关联计划：`docs/superpowers/plans/2026-08-30-localization-manager.md`

---

## 1. 设计原因

### 1.1 背景与目标

`GameManagerName.LocalizationManager` 已在 L2（数据与平台层）预留，位于 `ConfigDataManager` 之后、`SDKManager` 之前，但 `GameContext.RegisterGameManagers()` 中尚未注册。项目当前无 Unity Localization Package、无 I2 等第三方本地化依赖；UI 使用 TextMeshPro；资源与配表分别走 YooAsset **Res / Table** 包，配表管线为 **Luban + ConfigDataManager**。

**Phase 1 目标：** 建立可热更的字符串查表、语言切换与 UI 自动刷新能力，首批支持 **简体中文（默认）/ 繁体中文 / English**，为后续 UIManager、AnnouncementManager 及 SDK 时区语言策略铺路。

**Phase 2 预留：** SDK 时区/区域语言、复数规则、RTL、图片/音频本地化、独立 Localization 包、服务端下发语言包。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 总体方案 | 自研 `LocalizationManager` + Luban 字符串表 | 对齐现有 GameCore / YooAsset / Luban 管线；热更字符串与配表同包；无额外第三方授权与 HybridCLR 兼容风险 |
| 数据来源 | Luban 新增 `TbLocalization`（**宽表**：key + zh_cn/zh_tw/en 列） | 与 Config 共用打表管线；翻译对照直观；Phase 1 单表，规模扩大后再评估分模块 |
| Key 常量 | 打表后按 **`export_code` 配置** 选择性生成 `L10nKeys` | 仅代码中需引用的 key 生成常量；纯 Prefab 绑定的 key 不污染 API |
| 资源包 | **Table 包** | 与配表热更策略一致；Patch 层 Table 包已初始化 |
| 与 Config 关系 | ConfigDataManager 统一 Load Tables；LocalizationManager 监听 `ConfigLoadedEvent` 构建缓存 | 避免 WorkQueue 重复 IO；Init 顺序自然满足依赖 |
| 默认语言 | **简体中文（zh-CN）** | 产品首发区域；Phase 1 不依赖 SDK |
| 语言持久化 | PlayerPrefs 存用户覆盖；无记录时用默认 zh-CN | 简单可靠；与 QualityManager 偏好存储惯例一致 |
| SDK 语言 | Phase 1 预留 `ISdkLanguageProvider` 接口，不实现 | 用户明确「后续接入 SDK 根据时区切换」 |
| UI 绑定 | `LocalizeText` 组件 + 代码 `Get(key)` API | 覆盖 Prefab 绑定与动态文本（Toast、格式化数字等） |
| 格式化 | Phase 1：`{0}` 序号 + `{name}` 命名占位符 | 满足 90% UI 文案；不引入 ICU 依赖 |
| 回退链 | 当前语言 → zh-CN → 返回 key 并 Development 下 Warn | 市面通用 fallback；简中作为产品默认锚点 |
| 切换通知 | `LanguageChangedEvent`（强类型）+ 可选 `GameEventId` | 对齐 EventManager 双通道；LocalizeText / 业务 UI 可订阅刷新 |
| 调试 | Editor 预览窗口 + GameDebugger 面板 | 对齐 ResourceManager / ObjectPoolManager 可观测性惯例 |
| 错误策略 | 缺 key LogWarning + 回退，不抛异常 | 与 ResourceManager / ConfigDataManager 运行时宽容策略一致 |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| 字符串 key 查表、语言切换、参数格式化 | 图片/Sprite 本地化（Phase 2） |
| `LocalizeText` 与 TMP/Text 自动刷新 | 按语言 Prefab 变体 / 场景 duplicate |
| PlayerPrefs 语言偏好读写 | SDK 时区/账号语言（Phase 2 接入点） |
| 监听 ConfigLoaded 构建内存字典 | YooAsset 包 Init / CDN 下载 |
| Editor 语言预览、缺失 key 扫描 | Luban 打表本身（复用现有工具链） |
| GameDebugger 当前语言 / 缺失 key 快照 | 机器翻译、Crowdin 等外部 CAT 集成（Phase 2） |

**Init 顺序：** L2，`ConfigDataManager` 之后。`OnInit` 注册 `ConfigLoadedEvent`；实际就绪于 Config Load 完成后的回调中。

**WorkQueue：** 不新增独立 Load 任务；依赖现有 `LoadConfig` 任务加载 `TbLocalization`。

### 1.4 参考

**本项目：**

- `Assets/Scripts/HotPatch/Core/Common/GameEnum.cs` — `LocalizationManager` 枚举位
- `Assets/Scripts/HotPatch/Core/Common/GameContext.cs` — Manager 注册
- `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.cs` — Table 包加载模式
- `Assets/Scripts/HotPatch/Core/Quality/QualityManager.cs` — ConfigLoadedEvent 订阅 + PlayerPrefs 惯例
- `DevRecord/GameCore.md`、`DevRecord/ConfigDataManager.md`、`DevRecord/ResourceManager.md`

**市面框架对照：**

| 框架 | 核心模式 | 本方案借鉴点 |
|------|----------|--------------|
| Unity Localization Package | StringTable + Locale + Smart Format | 事件驱动刷新、Locale 概念 → `GameLanguage` |
| Game Framework Localization | Dictionary + Language 切换事件 | Manager 单例 + 切换广播 |
| I2 Localization | Term + 自动扫描 UI | `LocalizeText` 组件自动刷新 |
| QFramework LocaleKit | 分层 API + 绑定器 | 代码 API 与组件分离 |
| Unreal LOCTEXT | Namespace + Key | Luban `key` 命名规范 `模块.功能.描述` |

---

## 2. 问答记录

### 2.1 流程启用

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| 启用 superpowers | `/using-superpowers` + 阶段 1 方向确认 | 认可，进入细节澄清 |

### 2.2 设计方向确认

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| 方向确认 | 自研 Manager + YooAsset 热更字符串表 + TMP 绑定 | 认可，进入细节澄清 |

### 2.3 细节澄清（AskQuestion）

| # | 问题 | 用户选择 |
|---|------|----------|
| 1 | 字符串表格式 | **Luban 配表**，新增 `TbLocalization` |
| 2 | YooAsset 包 | **Table 包** |
| 3 | Phase 1 语言 | **简中 + 繁中 + English** |
| 4 | UI 绑定 | **LocalizeText 组件 + 代码 API** |
| 5 | 语言初始化 | **先默认简体中文**；后续接入 SDK 根据时区切换（Phase 2） |
| 6a | 格式化 | **基础占位符 `{0}` / `{name}`** |
| 6b | 调试工具 | **Editor 预览窗口 + GameDebugger 面板** |

### 2.4 方案汇总确认

| 项目 | 确定值 |
|------|--------|
| 架构 | LocalizationManager + Internal 解析/格式化 + LocalizeText |
| 数据 | Luban **宽表** → Table 包 JSON → ConfigDataManager.Tables |
| Key 常量 | 打表后按 `export_code=true` 生成 `L10nKeys` 子集 |
| 默认语言 | zh-CN |
| 回退 | 当前语言 → zh-CN → key |
| SDK | Phase 2：`ISdkLanguageProvider` |

### 2.5 设计文档修订（用户反馈）

| # | 修订项 | 用户要求 |
|---|--------|----------|
| 1 | 表结构 | **宽表**（id, key, desc, zh_cn, zh_tw, en, export_code）；单表 Phase 1 |
| 2 | Key 常量 | **Phase 1 生成 `L10nKeys`，但仅 `export_code=true` 的 key** |
| 3 | 常量范围 | **可配置**；代码中处理的才导出，Prefab 绑定用 string 即可 |

## 3. 设计规格

### 3.1 架构

```
┌─────────────────────────────────────────────────────────────┐
│  UI 层：LocalizeText (TMP) / 业务代码 Get("key")             │
└───────────────────────────┬─────────────────────────────────┘
                            │
                            ▼
              LocalizationManager (GameSingleObject)
                            │
        ┌───────────────────┼───────────────────┐
        ▼                   ▼                   ▼
 LocalizationCache    LocalizationFormatter   LanguageStore
 (key+lang→value)      ({0}/{name})           (CurrentLang + Prefs)
        │                   │                   │
        └───────────────────┴───────────────────┘
                            │
              ConfigLoadedEvent ← ConfigDataManager
                            │
                            ▼
                   cfg.TbLocalization (Luban)
                            │
                            ▼
                   YooAsset Table 包 (.json)
```

**语言切换数据流：**

```
SetLanguage(lang)
  → LanguageStore 写入 + PlayerPrefs
  → LocalizationCache 按当前 lang 查表
  → EventManager.Broadcast(LanguageChangedEvent)
  → LocalizeText.OnLanguageChanged → Refresh()
  → 业务可选订阅刷新动态 UI
```

### 3.2 Luban 配表设计

#### 3.2.1 表结构（宽表，Phase 1）

**Excel：`Tables/Excel/Data/localization.xlsx`**

| ##var | id | key | desc | zh_cn | zh_tw | en | export_code |
|-------|-----|-----|------|-------|-------|-----|-------------|
| ##type | int | string | string | string | string | string | bool |
| | 1 | ui.common.confirm | 仅 LocalizeText | 确认 | 確認 | Confirm | false |
| | 2 | ui.login.title | 仅 Prefab | 登录 | 登入 | Login | false |
| | 3 | ui.bag.item_count | 代码动态 | 拥有 {0} 个 | 擁有 {0} 個 | You have {0} | true |

**`lang` 列 → 宽表语言列（Phase 1 固定）：**

| 列名 | 对应 `GameLanguage` |
|------|---------------------|
| `zh_cn` | `ZhCN` |
| `zh_tw` | `ZhTW` |
| `en` | `En` |

Phase 2 新增语言时增加列并在 `LocalizationCache.Build` 映射。

- 主键：`id`（int）；`key` 唯一（Editor 校验）
- 分组：`c`（客户端）
- 输入：`localization.xlsx`

**宽表 vs 分模块（决策）：**

- Phase 1：**单表 `TbLocalization`**，不按模块拆文件。
- 当 key 数量或协作冲突明显（经验阈值 > 3000 key 或多人频繁 merge 冲突）时，再评估拆为 `TbLocalizationUi` / `TbLocalizationBattle` 等；`LocalizationCache.Build` 届时合并多表即可，对外 API 不变。

#### 3.2.2 Key 命名规范

```
{模块}.{界面/功能}.{语义}

示例：
  ui.settings.language.title
  battle.damage.critical
  mail.system.reward_body
```

- 全小写，`.` 分段，禁止空格
- 每个 `key` 一行，三语列均填写（空字符串允许但 Editor Warn）
- **`export_code` 按 key 配置**，默认 `false`
- Editor 校验：`key` 重复报错

**`export_code` 使用约定：**

| export_code | 场景 | 示例 |
|-------------|------|------|
| `false`（默认） | 仅 Prefab / Scene 中 `LocalizeText` 绑定 | 按钮文案、静态标题 |
| `true` | 业务代码中 `Get(key)` / 动态 UI / 逻辑分支 | 带参数 Toast、邮件模板、条件文案 |

#### 3.2.3 生成物

| 产物 | 路径 | 说明 |
|------|------|------|
| C# 表结构 | `HotPatch/Tables/TbLocalization.cs`、`Localization.cs` | Luban 导出 |
| JSON | `Assets/GameRes/Table/tblocalization.json` | Table 包 |
| Config 聚合 | `ConfigDataManager.g.cs` | LubanConfigCodegen 自动 |
| **Key 常量** | `HotPatch/Core/Localization/L10nKeys.g.cs` | **LubanLocalizationCodegen**，仅 `export_code=true` 的 key |

#### 3.2.4 L10nKeys 编译期常量生成（可选导出）

打表成功后，由 Editor 脚本 `LubanLocalizationCodegen`（挂接 `LubanGenerateRunner`，与 `LubanConfigCodegen` 同步）从 `tblocalization.json` 提取 **去重 key 列表**，**仅保留 `export_code == true` 的 key** 生成常量类：

```csharp
//------------------------------------------------------------------------------
// <auto-generated>
//     由 LubanLocalizationCodegen 根据 tblocalization.json 自动生成，请勿手动编辑。
//     仅包含 export_code=true 的 key。
// </auto-generated>
//------------------------------------------------------------------------------

namespace Game.Core
{
    public static class LocalizationKey
    {
        /// <summary>ui.bag.item_count</summary>
        public const string UiBagItemCount = "ui.bag.item_count";
    }
}
```

**命名映射规则：**

| key | 生成结果 |
|-----|----------|
| `ui.bag.item_count` | `LocalizationKey.UiBagItemCount` |
| `battle.damage.critical` | `LocalizationKey.BattleDamageCritical` |

- 单个全局静态类 **`LocalizationKey`**，不做模块拆分
- 常量名 = key 各段统一 PascalCase 拼接（无 `UI` 等特殊前缀规则）
- 重复映射 → 打表 **LogError**，阻断生成
- 输出路径：`Assets/Scripts/HotPatch/Core/Localization/LocalizationKey.g.cs`
- 无 `export_code=true` 条目时生成空壳 `LocalizationKey` 类

**代码 vs Prefab 分工：**

| 消费方 | key 来源 | 是否需要 export_code |
|--------|----------|----------------------|
| `LocalizeText`（Inspector 填 string） | 任意表内 key | **否** |
| C# `LocalizationManager.Get(...)` | 优先 `L10nUi.Xxx` 等模块类 | **是**（需导出） |
| 热更新增、临时代码 | 字面量 string | **否**（可选后续改 true 再导出） |

**LocalizeText Inspector：** Phase 1 填任意 string key；下拉数据源为 **全表 key**（不只 `L10nKeys`），与常量导出解耦。

### 3.3 文件布局

```
Assets/Scripts/HotPatch/Core/Localization/
├── LocalizationManager.cs              // 对外入口
├── L10nKeys.g.cs                       // 自动生成 key 常量（勿手改）
├── GameLanguage.cs                     // 语言枚举 + 扩展（Code、DisplayName）
├── LanguageChangedEvent.cs             // 强类型事件
├── LocalizeText.cs                     // TMP 绑定组件（运行时）
├── ISdkLanguageProvider.cs             // Phase 2 SDK 接入接口（空实现占位）
├── Internal/
│   ├── LocalizationCache.cs          // 从 TbLocalization 构建 Dictionary
│   ├── LocalizationFormatter.cs      // 占位符替换
│   └── LocalizationLanguageStore.cs    // 当前语言 + PlayerPrefs
│
Assets/Scripts/Editor/Localization/
├── LocalizationDebugWindow.cs          // Editor 语言预览 / 缺失 key 列表
├── LubanLocalizationCodegen.cs         // 打表后生成 L10nKeys.g.cs
│
Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/
├── LocalizationInformationWindow.cs    // 运行时调试面板
│
Tables/Excel/Data/
├── localization.xlsx                   // 字符串源表
```

### 3.4 核心类型

#### 3.4.1 GameLanguage

```csharp
public enum GameLanguage
{
    ZhCN = 0,   // 默认
    ZhTW = 1,
    En = 2,
}

public static class GameLanguageExtensions
{
    public static string ToLanguageCode(this GameLanguage lang);   // "zh-CN" / "zh-TW" / "en"
    public static bool TryParseLanguageCode(string code, out GameLanguage lang);
    public static string GetDisplayName(this GameLanguage lang);   // 本地化语言名
}
```

#### 3.4.2 LanguageChangedEvent

```csharp
public readonly struct LanguageChangedEvent
{
    public GameLanguage PreviousLanguage { get; }
    public GameLanguage CurrentLanguage { get; }
}
```

可选：`GameEventId.LanguageChanged`（整型，L2 段，具体 ID 实现时分配）。

### 3.5 LocalizationManager 对外 API

```csharp
public sealed class LocalizationManager : GameSingleObject<LocalizationManager>
{
    // ── 状态 ──
    public bool IsReady { get; }                    // TbLocalization 已缓存
    public GameLanguage CurrentLanguage { get; }
    public string CurrentLanguageCode { get; }      // "zh-CN" 等
    public IReadOnlyList<GameLanguage> SupportedLanguages { get; }

    // ── 查表 ──
    public string Get(string key);
    public string Get(string key, params object[] args);
    public string Get(string key, IReadOnlyDictionary<string, object> namedArgs);
    public bool TryGet(string key, out string value);
    public bool ContainsKey(string key);   // 是否存在任意语言条目

    // ── 语言切换 ──
    public void SetLanguage(GameLanguage language);
    public void SetLanguage(string languageCode);

    // ── Phase 2 ──
    public void SetSdkLanguageProvider(ISdkLanguageProvider provider);

    // ── 调试 ──
    public LocalizationDebugSnapshot GetDebugSnapshot();
}
```

**语义说明：**

| API | 行为 |
|-----|------|
| `Get(key)` | 查 `(key, CurrentLanguage)` → 空则 `(key, ZhCN)` → 仍空则返回 key 并 Warn |
| `Get(key, args)` | 先 Get 再 `{0}`/`{1}` 替换 |
| `Get(key, dict)` | 先 Get 再 `{name}` 替换 |
| `SetLanguage` | 相同语言 no-op；否则存 Prefs + 广播事件 |
| `IsReady == false` 时 Get | 返回 key；Development Warn |

### 3.6 Internal 模块职责

#### LocalizationCache

- `Build(cfg.TbLocalization data)`：遍历 `DataList`，每行读取 `Key` + `ZhCn`/`ZhTw`/`En` 写入缓存
- `Resolve(key, GameLanguage lang)`：先 `(key, lang)`，再 `(key, ZhCN)`，再 null
- `ContainsKey(key)`：外层 Dictionary 是否含 key（不要求三语齐全）
- `GetMissingKeysSnapshot()`：调试用途，扫描已注册 LocalizeText 的 key 与表内 key 差异（与 `L10nKeys` 无关）

#### LocalizationFormatter

```csharp
// "拥有 {0} 个" + args(5) → "拥有 5 个"
// "Hello {name}" + {name:"World"} → "Hello World"
```

- 序号：复用 `string.Format` 或手动 `{(\d+)}` 替换
- 命名：`Regex.Replace` 匹配 `{(\w+)}`
- 格式化失败：LogWarning，返回未替换原文

#### LocalizationLanguageStore

```csharp
private const string PrefKeyLanguage = "Game.Localization.Language";

// Phase 1 初始化顺序：
// 1. 读 PlayerPrefs → 有效则使用
// 2. 否则默认 GameLanguage.ZhCN（不读 Application.systemLanguage，等产品/SDK 策略）
```

Phase 2：`ISdkLanguageProvider.TryGetRecommendedLanguage(out GameLanguage)` 在首次无 Prefs 时调用，优先级：**PlayerPrefs > SDK > 默认 zh-CN**。

### 3.7 LocalizeText 组件

```csharp
[DisallowMultipleComponent]
public sealed class LocalizeText : MonoBehaviour
{
    [SerializeField] private string _key;
    [SerializeField] private bool _useLegacyText;  // false=TMP_Text, true=UnityEngine.UI.Text

    public string Key { get; set; }   // 运行时动态改 key 后需调 Refresh()

    public void Refresh();
    public void SetKey(string key, bool refresh = true);
    public void SetFormatArgs(params object[] args);
}
```

**生命周期：**

| 阶段 | 行为 |
|------|------|
| `OnEnable` | 向 LocalizationManager 注册（弱引用列表）；若 IsReady 则 Refresh |
| `OnDisable` | 注销 |
| `LanguageChangedEvent` | 全部注册实例 Refresh |
| Editor `OnValidate` | 非 Play 模式下可选预览（DebugWindow 驱动） |

**注意：** 使用 `TryGetInstance` 避免 Init 前访问报错；Manager 未就绪时显示 `_key` 或空。

### 3.8 生命周期与 GameContext 集成

#### 注册

```csharp
// GameContext.RegisterGameManagers() L2
AddGameManager<ConfigDataManager>(GameManagerName.ConfigDataManager);
AddGameManager<LocalizationManager>(GameManagerName.LocalizationManager);
```

#### LocalizationManager 生命周期

| 方法 | 逻辑 |
|------|------|
| `OnInit` | `LanguageStore.Load()`；注册 `ConfigLoadedEvent`；注册 `LanguageChangedEvent` 自转发（可选） |
| `OnConfigLoaded` | `Cache.Build(ConfigDataManager.Instance.TbLocalization)`；`IsReady = true`；对已存在 LocalizeText 触发刷新 |
| `OnUpdate` | 空（Phase 1） |
| `OnRelease` | `UnregisterEvent(this)`；`Cache.Clear()` |

#### 与 QualityManager 并行模式

QualityManager 在 `OnInit` 订阅 `ConfigLoadedEvent`，Config 未到时使用内置默认值。LocalizationManager 同理：Config 未到前 `IsReady=false`，UI 显示 key 或占位。

### 3.9 错误处理与日志

| 场景 | 处理 |
|------|------|
| key 不存在 | LogWarning `[L10n] Missing key: {key}`，回退链后仍无则返回 key |
| 当前语言 value 为空 | 回退同 key 的 zh_cn 行 |
| Config 加载失败 | IsReady 保持 false；Get 返回 key |
| 格式化参数不足 | LogWarning，保留未替换占位符 |
| SetLanguage 无效 code | LogError，忽略 |
| LocalizeText 无 Text 组件 | LogError，Disable 或跳过 |

Development 构建：可选 `LOCALIZATION_STRICT` 宏，缺失 key 升级为 LogError（Editor 打表 CI 用）。

### 3.10 Editor 工具

#### LocalizationDebugWindow（`游戏框架/Localization/本地化调试`）

| 功能 | 说明 |
|------|------|
| 语言切换 | Play Mode 下调用 `SetLanguage`，即时看 Scene UI |
| 缺失 key 扫描 | 收集场景 + Prefab 中所有 `LocalizeText._key`，对比 TbLocalization |
| 预览 | 选中 key 显示三语 value（长表按 lang 聚合展示） |
| 跳转 | 打开 `localization.xlsx` / `tblocalization.json` |

#### GameDebugger — LocalizationInformationWindow

| 显示项 | 说明 |
|--------|------|
| CurrentLanguage | 枚举 + Code |
| IsReady | 是否已 Build Cache |
| EntryCount | 表行数 |
| MissingKeyCount | 运行时 Warn 计数（可选） |
| 快捷切换 | 下拉切换语言（仅 Development） |

### 3.11 SDK 接入预留（Phase 2）

```csharp
public interface ISdkLanguageProvider
{
    bool TryGetRecommendedLanguage(out GameLanguage language);
    // 例：根据 SDK 时区 / 商店区域 / 账号设置推荐语言
}
```

接入后修改 `LocalizationLanguageStore.ResolveInitialLanguage()`：

```
if (PlayerPrefs 有效) → 使用
else if (SDK Provider 有效) → SDK 推荐（映射到 SupportedLanguages，不支持则 fallback）
else → ZhCN
```

### 3.12 业务使用示例

```csharp
// Prefab 静态文案：LocalizeText Inspector 填 "ui.common.confirm"（无需 L10nKeys）

// 代码动态文案：export_code=true 的 key，用 L10nKeys
label.text = LocalizationManager.Instance.Get(LocalizationKey.UiBagItemCount, itemCount);

// 切换语言（设置界面）
LocalizationManager.Instance.SetLanguage(GameLanguage.ZhTW);

// 订阅刷新
EventManager.Instance.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);
```

### 3.13 性能考量

| 点 | 策略 |
|----|------|
| 查表 | 内存 `Dictionary<key, Dictionary<lang, value>>`，O(1) |
| 语言切换 | O(注册 LocalizeText 数量)，通常 < 数百 |
| 内存 | 长表三语分行存储，与宽表等价；万级 key 约数 MB |
| 热更 | 随 Table 包更新；需 Rebuild Cache + 重新生成 `L10nKeys.g.cs`（Editor 打表） |

Phase 2 若单表 key 量 > 3000 或协作冲突频繁：按模块拆 Luban 表（`TbLocalizationUi` 等），`Build` 合并多表；或按语言拆文件懒加载。

### 3.14 Phase 1 范围外 & Phase 2 预留

| Phase 1 不做 | Phase 2 预留 |
|--------------|--------------|
| 图片/Sprite/AudioClip 本地化 | `LocalizationAssetProvider` + Res 包语言目录 |
| ICU / 复数 / 性别 | Smart Format 或自研 plural rules |
| RTL（阿拉伯语等） | TMP RTL 支持 + 布局镜像 |
| 系统语言自动检测 | SDK `ISdkLanguageProvider` |
| 独立 Localization YooAsset 包 | 大语言包拆分下载 |
| 运行时下载语言包 | DownloadManager 联动 |
| Google Sheets / Crowdin 同步 | Editor 导入插件 |
| Config 热更后无刷新的 Reload API | `ReloadFromTables()` |
| LocalizeText Inspector 下拉选 key | 下拉数据源为**全表 key**（非仅 L10nKeys） |

### 3.15 验收标准

- [ ] Luban 打表成功：`TbLocalization`（长表）+ `tblocalization.json` + `ConfigDataManager.g.cs` 更新
- [ ] `LubanLocalizationCodegen` 仅对 `export_code=true` 的 key 生成 `L10nKeys.g.cs`；false 的 key 不出现
- [ ] 同 key 多语言行 `export_code` 不一致时 Editor 打表报错
- [ ] `GameContext` 注册 `LocalizationManager`，Init/Release 无异常
- [ ] Config Load 完成后 `IsReady == true`，三语查表正确
- [ ] 默认语言为 zh-CN；PlayerPrefs 切换后重启仍生效
- [ ] `SetLanguage` 广播后场景内 `LocalizeText` 全部刷新
- [ ] `Get(key, args)` / `{name}` 格式化正确；缺参数 Warn 不崩
- [ ] 缺 key 回退链正确，LogWarning 可追踪
- [ ] Editor DebugWindow 可切换语言、扫描缺失 key
- [ ] GameDebugger 面板显示当前语言与表统计
- [ ] `DevRecord/LocalizationManager.md` 模块文档补齐

### 3.16 实现顺序建议（供 writing-plans）

1. Luban `localization.xlsx`（长表）+ 打表验证 + `LubanLocalizationCodegen`
2. `GameLanguage` + Internal 三件套 + `LocalizationManager` 核心 API
3. `GameContext` 注册 + ConfigLoaded 集成
4. `LocalizeText` + `LanguageChangedEvent`
5. Editor DebugWindow + GameDebugger 面板
6. 示例 UI Prefab + Play Mode 冒烟
7. `DevRecord/LocalizationManager.md`

---

## 附录 A：与市面方案对比（为何不自研以上选型）

| 方案 | 优点 | 不选原因（本项目） |
|------|------|-------------------|
| Unity Localization Package | 官方、StringTable 可视化、Smart Strings | 未安装；与 YooAsset 双轨；HybridCLR 热更表需额外适配 |
| I2 Localization | 成熟、Google 翻译、自动收集 | 商业授权；与 Luban 双源；增加依赖 |
| 纯 JSON 手工 | 简单 | 失去 Luban 校验、Editor 配表编辑器、与 Config 统一打表 |
| 每语言独立 JSON 文件 | 可按语言热更下载 | Phase 1 三语规模小；长表单表维护足够 |
| Luban 宽表（key + 多语言列） | 翻译对照直观 | 用户选型长表；新增语言需加列改 schema |

## 附录 B：GameLanguage 与系统/SDK 映射（Phase 2 参考）

| 来源 | 映射 |
|------|------|
| `"zh-CN"` / `"zh-Hans"` | ZhCN |
| `"zh-TW"` / `"zh-Hant"` | ZhTW |
| `"en"` / `"en-US"` | En |
| SDK 时区 UTC+8 港澳台 | 待产品定；默认 ZhTW |
| 不支持的语言 | fallback ZhCN |
