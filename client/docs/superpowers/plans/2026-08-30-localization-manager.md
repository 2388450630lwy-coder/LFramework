# LocalizationManager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现 HotPatch 运行时 LocalizationManager（Luban 长表 + Table 包热更、三语切换、LocalizeText 自动刷新、可选 L10nKeys 常量导出），并配套 Editor + GameDebugger 调试工具。

**Architecture:** `LocalizationManager` 门面 + `Internal/LocalizationCache`（key+lang 字典）+ `LocalizationFormatter` + `LocalizationLanguageStore`；监听 `ConfigLoadedEvent` 从 `ConfigDataManager.TbLocalization` 构建缓存；打表后 `LubanLocalizationCodegen` 按 `export_code=true` 生成 `L10nKeys.g.cs`。

**Tech Stack:** Unity 2022.3, C#, Luban, YooAsset Table 包, TextMeshPro, GameCore (`GameSingleObject`), EventManager, Game.Editor.Common IMGUI 壳, GameDebugger

## Global Constraints

- 修改/新增 `.cs` 前读取并遵循 `.agents/skills/csharp-code-style/SKILL.md`
- Editor 窗口读取并遵循 `.agents/skills/unity-editor-layout/SKILL.md`
- DevRecord 文档遵循 `.agents/skills/dev-record/SKILL.md`
- Phase 1 不做：图片/音频本地化、ICU 复数、RTL、SDK 实现、独立 Localization 包、Inspector key 下拉
- 错误策略：LogWarning/LogError + 回退，不向业务抛异常
- 默认语言：`GameLanguage.ZhCN`；回退链：当前语言 → zh_cn → 返回 key
- `lang` 列字符串：`zh_cn` / `zh_tw` / `en`（Phase 1 固定）
- Internal 类命名空间 `Game.Core.Internal`
- 完成每任务后运行 `git diff --check`；不主动 git commit（除非用户要求）

**设计规格：** `docs/superpowers/specs/2026-08-30-localization-manager-design.md`

---

## File Map

| 文件 | 职责 |
|------|------|
| `Tables/Excel/Data/localization.xlsx` | Luban 长表源（key/lang/value/export_code） |
| `Tables/Excel/Data/__tables__.xlsx` | 注册 `TbLocalization` |
| `Assets/GameRes/Table/tblocalization.json` | Luban 导出 JSON |
| `Assets/Scripts/HotPatch/Tables/TbLocalization.cs` | Luban 生成（勿手改） |
| `Assets/Scripts/HotPatch/Tables/Localization.cs` | Luban 生成 row bean（勿手改） |
| `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.g.cs` | 自动增加 `TbLocalization` 属性 |
| `Assets/Scripts/HotPatch/Core/Localization/L10nKeys.g.cs` | export_code 常量（自动生成） |
| `Assets/Scripts/HotPatch/Core/Localization/GameLanguage.cs` | 语言枚举 + 扩展 |
| `Assets/Scripts/HotPatch/Core/Localization/LanguageChangedEvent.cs` | 强类型事件 |
| `Assets/Scripts/HotPatch/Core/Localization/ISdkLanguageProvider.cs` | Phase 2 接口占位 |
| `Assets/Scripts/HotPatch/Core/Localization/LocalizationDebugSnapshot.cs` | 调试 DTO |
| `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationCache.cs` | 查表缓存 |
| `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationFormatter.cs` | 占位符格式化 |
| `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationLanguageStore.cs` | 语言偏好 |
| `Assets/Scripts/HotPatch/Core/Localization/LocalizationManager.cs` | 对外 API |
| `Assets/Scripts/HotPatch/Core/Localization/LocalizeText.cs` | TMP/Text 绑定 |
| `Assets/Scripts/HotPatch/Core/Common/GameContext.cs` | 注册 Manager |
| `Assets/Scripts/HotPatch/Core/Event/GameEventId.cs` | 可选 `LanguageChanged` |
| `Assets/Scripts/Editor/Localization/LubanLocalizationCodegen.cs` | L10nKeys 生成 |
| `Assets/Scripts/Editor/Localization/LocalizationExportCodeValidator.cs` | export_code 一致性校验 |
| `Assets/Scripts/Editor/Luban/LubanGenerateRunner.cs` | 挂接 codegen |
| `Assets/Scripts/Editor/Localization/LocalizationDebugWindow.cs` | Editor 调试窗 |
| `Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/LocalizationInformationWindow.cs` | 运行时面板 |
| `Assets/Scripts/ThirdParty/GameDebugger/Framework/DebuggerManager.Register.cs` | 注册面板 |
| `DevRecord/LocalizationManager.md` | 模块文档 |

---

### Task 1: Luban 本地化长表与打表

**Files:**
- Create: `Tables/Excel/Data/localization.xlsx`
- Modify: `Tables/Excel/Data/__tables__.xlsx`（注册 TbLocalization）
- Create（打表后）: `Assets/GameRes/Table/tblocalization.json`
- Create（打表后）: `Assets/Scripts/HotPatch/Tables/TbLocalization.cs`
- Create（打表后）: `Assets/Scripts/HotPatch/Tables/Localization.cs`
- Modify（打表后）: `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.g.cs`

**Interfaces:**
- Produces: `cfg.TbLocalization` with rows `{ Id, Key, Lang, Value, ExportCode, Desc }`（字段名以 Luban 实际生成为准，见 Step 4 校验）

- [ ] **Step 1: 创建 localization.xlsx**

在 Unity 菜单 **游戏框架/Luban/配表编辑器** 中新建 `localization.xlsx`（或复制 `item.xlsx` 改结构），写入元数据行与 9 行样例数据（与设计 spec §3.2.1 一致）：

| id | key | lang | value | export_code | desc |
|----|-----|------|-------|-------------|------|
| 1 | ui.common.confirm | zh_cn | 确认 | false | 仅 LocalizeText |
| 2 | ui.common.confirm | zh_tw | 確認 | false | |
| 3 | ui.common.confirm | en | Confirm | false | |
| 4 | ui.login.title | zh_cn | 登录 | false | |
| 5 | ui.login.title | zh_tw | 登入 | false | |
| 6 | ui.login.title | en | Login | false | |
| 7 | ui.bag.item_count | zh_cn | 拥有 {0} 个 | true | 代码动态 |
| 8 | ui.bag.item_count | zh_tw | 擁有 {0} 個 | true | |
| 9 | ui.bag.item_count | en | You have {0} | true | |

- [ ] **Step 2: 在 __tables__.xlsx 注册 TbLocalization**

新增一行（参考现有 `TbItem` 行格式）：

- 表名：`TbLocalization` / `tblocalization`
- 输入文件：`localization.xlsx`
- 主键：`id`（int）
- 分组：`c`
- value 类型：bean `Localization`（Luban 自动从 sheet 推断；若需手动则在 `__beans__.xlsx` 定义）

若 Luban 要求 index：为 `(key, lang)` 添加 **unique** index（打表报错重复行）。

- [ ] **Step 3: 一键打表**

Unity：**游戏框架/Luban/一键打表**（或配表编辑器内打表）。

Expected:
- 生成 `Assets/Scripts/HotPatch/Tables/TbLocalization.cs`、`Localization.cs`
- 生成 `Assets/GameRes/Table/tblocalization.json`
- `ConfigDataManager.g.cs` 出现 `TbLocalization TbLocalization => _tables?.TbLocalization;`
- Console 无 Luban 错误

- [ ] **Step 4: 确认生成字段名**

打开 `Assets/Scripts/HotPatch/Tables/Localization.cs`，记录实际属性名（通常为 `Key`、`Lang`、`Value`、`ExportCode`、`Desc`）。**后续 Task 代码必须使用实际生成名**；若 Luban 生成 `Export_code` 等变体，在 Cache/Codegen 中对齐。

- [ ] **Step 5: 验证 JSON**

打开 `tblocalization.json`，确认含 9 条记录且 `export_code` 字段正确。

- [ ] **Step 6: 检查 diff**

Run: `git diff --check`

---

### Task 2: LubanLocalizationCodegen + export_code 校验

**Files:**
- Create: `Assets/Scripts/Editor/Localization/LubanLocalizationCodegen.cs`
- Create: `Assets/Scripts/Editor/Localization/LocalizationExportCodeValidator.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/L10nKeys.g.cs`（首次生成）
- Modify: `Assets/Scripts/Editor/Luban/LubanGenerateRunner.cs`

**Interfaces:**
- Consumes: `tblocalization.json` 路径 `LubanPathSettings.OutputDataDir/tblocalization.json`
- Produces: `L10nKeys.g.cs`；`LubanLocalizationCodegen.Generate() -> bool`

- [ ] **Step 1: 创建 LocalizationExportCodeValidator.cs**

```csharp
using System.Collections.Generic;
using Luban.SimpleJSON;
using UnityEngine;

namespace Game.Editor.Localization
{
    internal static class LocalizationExportCodeValidator
    {
        public static bool Validate(JSONNode root, out string error)
        {
            error = null;
            if (root == null || !root.IsArray)
            {
                error = "tblocalization.json 根节点不是数组。";
                return false;
            }

            var exportCodeByKey = new Dictionary<string, bool>();
            var keyLangSet = new HashSet<string>();

            foreach (JSONNode row in root.Children)
            {
                string key = row["key"];
                string lang = row["lang"];
                bool exportCode = row["export_code"].AsBool;

                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(lang))
                {
                    error = "存在 key 或 lang 为空的行。";
                    return false;
                }

                string pair = key + "\0" + lang;
                if (!keyLangSet.Add(pair))
                {
                    error = $"重复的 (key, lang): {key}, {lang}";
                    return false;
                }

                if (exportCodeByKey.TryGetValue(key, out bool existing) && existing != exportCode)
                {
                    error = $"key '{key}' 的 export_code 不一致。";
                    return false;
                }

                exportCodeByKey[key] = exportCode;
            }

            return true;
        }
    }
}
```

> 若 JSON 字段名为 camelCase（如 `exportCode`），按实际 JSON 键名调整索引器。

- [ ] **Step 2: 创建 LubanLocalizationCodegen.cs**

```csharp
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Game.Editor.Luban;
using Luban.SimpleJSON;
using UnityEngine;

namespace Game.Editor.Localization
{
    public static class LubanLocalizationCodegen
    {
        const string JsonFileName = "tblocalization.json";
        const string OutputRelativePath = "Assets/Scripts/HotPatch/Core/Localization/L10nKeys.g.cs";
        static readonly Regex ValidIdentifierRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

        public static bool Generate()
        {
            string jsonPath = Path.Combine(LubanPathSettings.OutputDataDir, JsonFileName);
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning($"[LubanLocalizationCodegen] 未找到 {jsonPath}，生成空壳 L10nKeys。");
                WriteEmptyShell();
                return false;
            }

            JSONNode root = JSON.Parse(File.ReadAllText(jsonPath));
            if (!LocalizationExportCodeValidator.Validate(root, out string validationError))
            {
                Debug.LogError($"[LubanLocalizationCodegen] 校验失败: {validationError}");
                return false;
            }

            var exportKeys = new SortedSet<string>();
            foreach (JSONNode row in root.AsArray.Children)
            {
                if (!row["export_code"].AsBool)
                    continue;
                exportKeys.Add(row["key"]);
            }

            var pathToKey = new Dictionary<string, string>();
            foreach (string key in exportKeys)
            {
                string constPath = KeyToConstPath(key);
                if (pathToKey.TryGetValue(constPath, out string existingKey))
                {
                    Debug.LogError($"[LubanLocalizationCodegen] 常量路径冲突: {constPath} ← '{existingKey}' 与 '{key}'");
                    return false;
                }
                pathToKey[constPath] = key;
            }

            WriteKeysFile(exportKeys);
            Debug.Log($"[LubanLocalizationCodegen] 已生成 {OutputRelativePath}，export_code 条目: {exportKeys.Count}");
            return true;
        }

        static void WriteEmptyShell()
        {
            var builder = new StringBuilder();
            AppendHeader(builder);
            builder.AppendLine("    public static class L10nKeys { }");
            builder.AppendLine("}");
            WriteFile(builder.ToString());
        }

        static void WriteKeysFile(IEnumerable<string> keys)
        {
            var builder = new StringBuilder();
            AppendHeader(builder);
            builder.AppendLine("    public static class L10nKeys");
            builder.AppendLine("    {");

            foreach (string key in keys)
            {
                string[] segments = key.Split('.');
                int indent = 2;
                for (int i = 0; i < segments.Length; i++)
                {
                    string className = ToPascalCase(segments[i]);
                    builder.Append(' ', indent * 4).AppendLine($"public static class {className}");
                    builder.Append(' ', indent * 4).AppendLine("{");
                    indent++;
                }

                string constName = ToPascalCase(segments[^1]);
                builder.Append(' ', indent * 4).AppendLine($"/// <summary>{key}</summary>");
                builder.Append(' ', indent * 4).AppendLine($"public const string {constName} = \"{key}\";");

                for (int i = segments.Length - 1; i >= 0; i--)
                {
                    indent--;
                    builder.Append(' ', indent * 4).AppendLine("}");
                }
            }

            builder.AppendLine("    }");
            builder.AppendLine("}");
            WriteFile(builder.ToString());
        }

        static void AppendHeader(StringBuilder builder)
        {
            builder.AppendLine("//------------------------------------------------------------------------------");
            builder.AppendLine("// <auto-generated>");
            builder.AppendLine("//     由 LubanLocalizationCodegen 根据 tblocalization.json 自动生成，请勿手动编辑。");
            builder.AppendLine("//     仅包含 export_code=true 的 key。");
            builder.AppendLine("// </auto-generated>");
            builder.AppendLine("//------------------------------------------------------------------------------");
            builder.AppendLine();
            builder.AppendLine("namespace Game.Core");
            builder.AppendLine("{");
        }

        static string KeyToConstPath(string key) => key.Replace('.', '/');

        static string ToPascalCase(string segment)
        {
            if (string.IsNullOrEmpty(segment))
                return "_";

            var parts = segment.Split('_');
            var sb = new StringBuilder();
            foreach (string part in parts)
            {
                if (part.Length == 0)
                    continue;
                sb.Append(char.ToUpperInvariant(part[0]));
                if (part.Length > 1)
                    sb.Append(part.Substring(1));
            }

            string result = sb.Length > 0 ? sb.ToString() : "_";
            if (!ValidIdentifierRegex.IsMatch(result))
                result = "_" + result;
            return result;
        }

        static void WriteFile(string content)
        {
            string outputPath = Path.Combine(LubanPathSettings.ProjectRoot, OutputRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            File.WriteAllText(outputPath, content, Encoding.UTF8);
        }
    }
}
```

> 实现时注意：嵌套 class 生成应对**共享前缀**合并（如上 naive 版对每个 key 独立嵌套会重复 `Ui` 类 — **实现时必须改为 trie/树合并**，避免 `public static class Ui` 重复定义）。推荐用 `Dictionary` 建树，Task 2 Step 3 修正为树形生成器。

- [ ] **Step 3: 修正 LubanLocalizationCodegen 为 trie 树合并生成**

在 `WriteKeysFile` 中使用 trie 节点：

```csharp
sealed class ConstNode
{
    public readonly Dictionary<string, ConstNode> Children = new();
    public string Key; // 叶子：L10n key 字符串
}

// 对每个 export key 插入 trie，最后递归 Emit(node, indent)
// 叶子节点：若 Key != null → 生成 const string {SegmentPascal} = "{Key}";
// 非叶子：public static class {SegmentPascal} { ... }
```

Expected 生成结果含：

```csharp
public static class L10nKeys
{
    public static class Ui
    {
        public static class Bag
        {
            public const string ItemCount = "ui.bag.item_count";
        }
    }
}
```

且**不含** `ui.common.confirm`、`ui.login.title`。

- [ ] **Step 4: 挂接 LubanGenerateRunner**

在 `LubanGenerateRunner.RunAsync` 中，`LubanConfigCodegen.Generate()` 之后添加：

```csharp
LubanLocalizationCodegen.Generate();
```

- [ ] **Step 5: 运行打表验证**

重新打表。

Expected:
- `L10nKeys.g.cs` 仅含 `Ui.Bag.ItemCount`
- Console 无 codegen 错误

- [ ] **Step 6: 检查 diff**

Run: `git diff --check`

---

### Task 3: GameLanguage、事件、SDK 占位、DebugSnapshot

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Localization/GameLanguage.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/LanguageChangedEvent.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/ISdkLanguageProvider.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/LocalizationDebugSnapshot.cs`
- Modify: `Assets/Scripts/HotPatch/Core/Event/GameEventId.cs`

**Interfaces:**
- Produces: `GameLanguage`, `GameLanguageExtensions`, `LanguageChangedEvent`, `ISdkLanguageProvider`, `LocalizationDebugSnapshot`

- [ ] **Step 1: 创建 GameLanguage.cs**

```csharp
using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum GameLanguage
    {
        ZhCN = 0,
        ZhTW = 1,
        En = 2,
    }

    public static class GameLanguageExtensions
    {
        static readonly IReadOnlyList<GameLanguage> Supported = new[]
        {
            GameLanguage.ZhCN,
            GameLanguage.ZhTW,
            GameLanguage.En,
        };

        public static IReadOnlyList<GameLanguage> GetSupportedLanguages() => Supported;

        public static string ToLanguageCode(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "zh-CN",
                GameLanguage.ZhTW => "zh-TW",
                GameLanguage.En => "en",
                _ => "zh-CN",
            };
        }

        public static string ToLangColumn(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "zh_cn",
                GameLanguage.ZhTW => "zh_tw",
                GameLanguage.En => "en",
                _ => "zh_cn",
            };
        }

        public static bool TryParseLanguageCode(string code, out GameLanguage language)
        {
            language = GameLanguage.ZhCN;
            if (string.IsNullOrEmpty(code))
                return false;

            switch (code.Trim().ToLowerInvariant())
            {
                case "zh-cn":
                case "zh_cn":
                case "zh-hans":
                    language = GameLanguage.ZhCN;
                    return true;
                case "zh-tw":
                case "zh_tw":
                case "zh-hant":
                    language = GameLanguage.ZhTW;
                    return true;
                case "en":
                case "en-us":
                    language = GameLanguage.En;
                    return true;
                default:
                    return false;
            }
        }

        public static bool TryParseLangColumn(string langColumn, out GameLanguage language)
        {
            language = GameLanguage.ZhCN;
            if (string.IsNullOrEmpty(langColumn))
                return false;

            switch (langColumn.Trim().ToLowerInvariant())
            {
                case "zh_cn":
                    language = GameLanguage.ZhCN;
                    return true;
                case "zh_tw":
                    language = GameLanguage.ZhTW;
                    return true;
                case "en":
                    language = GameLanguage.En;
                    return true;
                default:
                    return false;
            }
        }

        public static string GetDisplayName(this GameLanguage language)
        {
            return language switch
            {
                GameLanguage.ZhCN => "简体中文",
                GameLanguage.ZhTW => "繁體中文",
                GameLanguage.En => "English",
                _ => language.ToString(),
            };
        }
    }
}
```

- [ ] **Step 2: 创建 LanguageChangedEvent.cs**

```csharp
namespace Game.Core
{
    public readonly struct LanguageChangedEvent
    {
        public GameLanguage PreviousLanguage { get; }
        public GameLanguage CurrentLanguage { get; }

        public LanguageChangedEvent(GameLanguage previousLanguage, GameLanguage currentLanguage)
        {
            PreviousLanguage = previousLanguage;
            CurrentLanguage = currentLanguage;
        }
    }
}
```

- [ ] **Step 3: 创建 ISdkLanguageProvider.cs**

```csharp
namespace Game.Core
{
    public interface ISdkLanguageProvider
    {
        bool TryGetRecommendedLanguage(out GameLanguage language);
    }
}
```

- [ ] **Step 4: 创建 LocalizationDebugSnapshot.cs**

```csharp
namespace Game.Core
{
    public sealed class LocalizationDebugSnapshot
    {
        public bool IsReady;
        public GameLanguage CurrentLanguage;
        public string CurrentLanguageCode;
        public int UniqueKeyCount;
        public int RowCount;
        public int RegisteredLocalizeTextCount;
        public int MissingKeyWarningCount;
    }
}
```

- [ ] **Step 5: 添加 GameEventId.LanguageChanged**

```csharp
// GameEventId.cs 追加（L0 系统段）
LanguageChanged = 1003,
```

- [ ] **Step 6: Unity 编译验证**

Expected: 无编译错误。

---

### Task 4: Internal — LocalizationCache、Formatter、LanguageStore

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationCache.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationFormatter.cs`
- Create: `Assets/Scripts/HotPatch/Core/Localization/Internal/LocalizationLanguageStore.cs`

**Interfaces:**
- Consumes: `cfg.TbLocalization`, `cfg.Localization` row type
- Produces:
  - `LocalizationCache.Build(TbLocalization)`, `Resolve(key, lang)`, `ContainsKey(key)`, `Clear()`, `UniqueKeyCount`, `RowCount`
  - `LocalizationFormatter.Format(template, args)`, `FormatNamed(template, dict)`
  - `LocalizationLanguageStore.Load()`, `CurrentLanguage`, `Save(language)`, `SetSdkLanguageProvider`

- [ ] **Step 1: 创建 LocalizationCache.cs**

```csharp
using System.Collections.Generic;
using cfg;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class LocalizationCache
    {
        readonly Dictionary<string, Dictionary<GameLanguage, string>> _entries = new();

        public int UniqueKeyCount => _entries.Count;
        public int RowCount { get; private set; }

        public void Build(TbLocalization table)
        {
            Clear();
            if (table?.DataList == null)
                return;

            RowCount = table.DataList.Count;
            foreach (Localization row in table.DataList)
            {
                if (string.IsNullOrEmpty(row.Key) || string.IsNullOrEmpty(row.Lang))
                    continue;

                if (!GameLanguageExtensions.TryParseLangColumn(row.Lang, out GameLanguage language))
                {
                    GameLogger.LogWarning($"[L10n] Unknown lang column: {row.Lang}, key={row.Key}");
                    continue;
                }

                if (!_entries.TryGetValue(row.Key, out Dictionary<GameLanguage, string> langMap))
                {
                    langMap = new Dictionary<GameLanguage, string>();
                    _entries[row.Key] = langMap;
                }

                langMap[language] = row.Value ?? string.Empty;
            }
        }

        public bool ContainsKey(string key) => !string.IsNullOrEmpty(key) && _entries.ContainsKey(key);

        public bool TryResolve(string key, GameLanguage language, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(key) || !_entries.TryGetValue(key, out Dictionary<GameLanguage, string> langMap))
                return false;

            if (langMap.TryGetValue(language, out string direct) && !string.IsNullOrEmpty(direct))
            {
                value = direct;
                return true;
            }

            if (language != GameLanguage.ZhCN
                && langMap.TryGetValue(GameLanguage.ZhCN, out string fallback)
                && !string.IsNullOrEmpty(fallback))
            {
                value = fallback;
                return true;
            }

            return false;
        }

        public void Clear()
        {
            _entries.Clear();
            RowCount = 0;
        }
    }
}
```

> **字段名对齐：** 若 Luban 生成 `ExportCode` 而非 `Export_code`，Cache 不读 export_code（仅 Codegen 用 JSON）。`row.Key/Lang/Value` 按实际 bean 属性改名。

- [ ] **Step 2: 创建 LocalizationFormatter.cs**

```csharp
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Logger;

namespace Game.Core.Internal
{
    internal static class LocalizationFormatter
    {
        static readonly Regex NamedPlaceholderRegex = new(@"\{(\w+)\}", RegexOptions.Compiled);

        public static string Format(string template, object[] args)
        {
            if (string.IsNullOrEmpty(template) || args == null || args.Length == 0)
                return template;

            try
            {
                return string.Format(template, args);
            }
            catch (System.FormatException ex)
            {
                GameLogger.LogWarning($"[L10n] Format failed: {ex.Message}, template={template}");
                return template;
            }
        }

        public static string FormatNamed(string template, IReadOnlyDictionary<string, object> namedArgs)
        {
            if (string.IsNullOrEmpty(template) || namedArgs == null || namedArgs.Count == 0)
                return template;

            return NamedPlaceholderRegex.Replace(template, match =>
            {
                string name = match.Groups[1].Value;
                if (!namedArgs.TryGetValue(name, out object value) || value == null)
                {
                    GameLogger.LogWarning($"[L10n] Missing named arg: {name}, template={template}");
                    return match.Value;
                }
                return value.ToString();
            });
        }
    }
}
```

- [ ] **Step 3: 创建 LocalizationLanguageStore.cs**

```csharp
using Game.Logger;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class LocalizationLanguageStore
    {
        const string PrefKeyLanguage = "Game.Localization.Language";

        ISdkLanguageProvider _sdkLanguageProvider;
        GameLanguage _currentLanguage = GameLanguage.ZhCN;

        public GameLanguage CurrentLanguage => _currentLanguage;

        public void SetSdkLanguageProvider(ISdkLanguageProvider provider) => _sdkLanguageProvider = provider;

        public void Load()
        {
            if (PlayerPrefs.HasKey(PrefKeyLanguage))
            {
                int stored = PlayerPrefs.GetInt(PrefKeyLanguage, (int)GameLanguage.ZhCN);
                if (System.Enum.IsDefined(typeof(GameLanguage), stored))
                {
                    _currentLanguage = (GameLanguage)stored;
                    return;
                }
            }

            if (_sdkLanguageProvider != null && _sdkLanguageProvider.TryGetRecommendedLanguage(out GameLanguage sdkLanguage))
            {
                _currentLanguage = sdkLanguage;
                return;
            }

            _currentLanguage = GameLanguage.ZhCN;
        }

        public void Save(GameLanguage language)
        {
            _currentLanguage = language;
            PlayerPrefs.SetInt(PrefKeyLanguage, (int)language);
            PlayerPrefs.Save();
        }
    }
}
```

- [ ] **Step 4: Unity 编译验证**

Expected: 无编译错误。

---

### Task 5: LocalizationManager 核心

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Localization/LocalizationManager.cs`

**Interfaces:**
- Consumes: Task 3 + Task 4 全部类型；`ConfigDataManager.Instance.TbLocalization`；`ConfigLoadedEvent`；`EventManager`
- Produces: 设计 spec §3.5 全部 public API；`RegisterLocalizeText` / `UnregisterLocalizeText`（internal，供 LocalizeText）

- [ ] **Step 1: 实现 LocalizationManager.cs**

要点：

```csharp
public sealed class LocalizationManager : GameSingleObject<LocalizationManager>
{
    readonly LocalizationCache _cache = new();
    readonly LocalizationLanguageStore _languageStore = new();
    readonly List<WeakReference<LocalizeText>> _localizeTexts = new();
    int _missingKeyWarningCount;
    bool _isReady;

    public bool IsReady => _isReady;
    public GameLanguage CurrentLanguage => _languageStore.CurrentLanguage;
    public string CurrentLanguageCode => _languageStore.CurrentLanguage.ToLanguageCode();
    public IReadOnlyList<GameLanguage> SupportedLanguages => GameLanguageExtensions.GetSupportedLanguages();

    protected override void OnInit()
    {
        _languageStore.Load();
        if (EventManager.TryGetInstance(out EventManager eventManager))
            eventManager.RegisterEvent<ConfigLoadedEvent>(this, OnConfigLoaded);
    }

    protected override void OnRelease()
    {
        if (EventManager.TryGetInstance(out EventManager eventManager))
            eventManager.UnregisterEvent(this);
        _cache.Clear();
        _localizeTexts.Clear();
        _isReady = false;
    }

    void OnConfigLoaded(ConfigLoadedEvent _)
    {
        if (!ConfigDataManager.TryGetInstance(out ConfigDataManager config) || !config.IsLoaded)
            return;
        _cache.Build(config.TbLocalization);
        _isReady = true;
        RefreshAllLocalizeTexts();
    }

    public string Get(string key) { /* Resolve + Warn + fallback key */ }
    public string Get(string key, params object[] args) => LocalizationFormatter.Format(Get(key), args);
    public string Get(string key, IReadOnlyDictionary<string, object> namedArgs) =>
        LocalizationFormatter.FormatNamed(Get(key), namedArgs);

    public void SetLanguage(GameLanguage language) { /* no-op if same; Save; Broadcast LanguageChangedEvent + GameEventId */ }
    public void SetLanguage(string languageCode) { /* TryParse or LogError */ }

    public void SetSdkLanguageProvider(ISdkLanguageProvider provider) =>
        _languageStore.SetSdkLanguageProvider(provider);

    public LocalizationDebugSnapshot GetDebugSnapshot() { /* fill from _cache, _languageStore, _localizeTexts, _missingKeyWarningCount */ }

    internal void RegisterLocalizeText(LocalizeText text) { /* add WeakReference, prune dead */ }
    internal void UnregisterLocalizeText(LocalizeText text) { /* remove */ }
    internal void RefreshAllLocalizeTexts() { /* foreach alive LocalizeText → Refresh() */ }
}
```

`Get(string key)` 逻辑：

1. `!_isReady` → Development `LogWarning`，return key
2. `_cache.TryResolve(key, CurrentLanguage, out value)` → return value
3. `_missingKeyWarningCount++`；`LogWarning($"[L10n] Missing key: {key}")`；return key

- [ ] **Step 2: Unity 编译验证**

Expected: 无编译错误（LocalizeText 尚未创建时可将 Register 方法参数改为 `MonoBehaviour` 或先创建空壳 LocalizeText）。

- [ ] **Step 3: 检查 diff**

Run: `git diff --check`

---

### Task 6: GameContext 注册

**Files:**
- Modify: `Assets/Scripts/HotPatch/Core/Common/GameContext.cs`

- [ ] **Step 1: 取消注释并注册 LocalizationManager**

```csharp
// L2 数据与平台
AddGameManager<ConfigDataManager>(GameManagerName.ConfigDataManager);
AddGameManager<LocalizationManager>(GameManagerName.LocalizationManager);
```

- [ ] **Step 2: Play Mode 冒烟（Console）**

进入 Play Mode，确认：
- Init/Release 无异常 LogError
- Config Load 后 Console 可见 Localization 相关就绪（可在 Manager 内临时 Log 或在 Task 9 调试窗确认）

---

### Task 7: LocalizeText 组件

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Localization/LocalizeText.cs`

**Interfaces:**
- Consumes: `LocalizationManager.RegisterLocalizeText`, `UnregisterLocalizeText`, `Get`, `LanguageChangedEvent`

- [ ] **Step 1: 实现 LocalizeText.cs**

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    [DisallowMultipleComponent]
    public sealed class LocalizeText : MonoBehaviour
    {
        [SerializeField] string _key;
        [SerializeField] bool _useLegacyText;

        object[] _formatArgs;

        public string Key
        {
            get => _key;
            set => _key = value;
        }

        void OnEnable()
        {
            if (LocalizationManager.TryGetInstance(out LocalizationManager manager))
                manager.RegisterLocalizeText(this);
            Refresh();
        }

        void OnDisable()
        {
            if (LocalizationManager.TryGetInstance(out LocalizationManager manager))
                manager.UnregisterLocalizeText(this);
        }

        public void SetKey(string key, bool refresh = true)
        {
            _key = key;
            if (refresh)
                Refresh();
        }

        public void SetFormatArgs(params object[] args)
        {
            _formatArgs = args;
            Refresh();
        }

        public void Refresh()
        {
            if (string.IsNullOrEmpty(_key))
                return;

            string text = _key;
            if (LocalizationManager.TryGetInstance(out LocalizationManager manager))
            {
                text = _formatArgs != null && _formatArgs.Length > 0
                    ? manager.Get(_key, _formatArgs)
                    : manager.Get(_key);
            }

            if (_useLegacyText)
            {
                if (TryGetComponent(out Text legacyText))
                    legacyText.text = text;
                return;
            }

            if (TryGetComponent(out TMP_Text tmpText))
                tmpText.text = text;
        }
    }
}
```

- [ ] **Step 2: LocalizationManager 订阅 LanguageChangedEvent 刷新**

在 `LocalizationManager.OnInit` 额外注册：

```csharp
eventManager.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);

void OnLanguageChanged(LanguageChangedEvent _) => RefreshAllLocalizeTexts();
```

在 `SetLanguage` 末尾广播：

```csharp
eventManager.BroadcastEvent(new LanguageChangedEvent(previous, language));
eventManager.BroadcastEvent(GameEventId.LanguageChanged);
```

- [ ] **Step 3: 创建测试 Prefab（可选最小验证）**

在现有 UI 测试场景或临时 Prefab 上挂 `LocalizeText`，key=`ui.common.confirm`，Play Mode 确认显示「确认」。

---

### Task 8: Editor LocalizationDebugWindow

**Files:**
- Create: `Assets/Scripts/Editor/Localization/LocalizationDebugWindow.cs`

**Interfaces:**
- Consumes: `LocalizationManager`, `LubanPathSettings`, `LocalizeText`（Editor 扫描）

- [ ] **Step 1: 创建 LocalizationDebugWindow.cs**

菜单：`游戏框架/Localization/本地化调试`

功能（对齐 ResourceDebugWindow 壳）：

| 区域 | 内容 |
|------|------|
| Toolbar | 刷新；Play Mode 语言下拉（ZhCN/ZhTW/En）→ `SetLanguage` |
| 左 pane | 从 `tblocalization.json` 或 `TbLocalization` 聚合的唯一 key 列表 |
| 右 pane | 选中 key 的三语 value；export_code 标记 |
| 底部 | 「扫描缺失 key」：遍历场景 + `Assets` 下 Prefab 的 `LocalizeText._key`，对比表内 key，列出缺失 |

- [ ] **Step 2: Editor 编译验证**

Expected: 菜单可打开，无编译错误。

---

### Task 9: GameDebugger LocalizationInformationWindow

**Files:**
- Create: `Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/LocalizationInformationWindow.cs`
- Modify: `Assets/Scripts/ThirdParty/GameDebugger/Framework/DebuggerManager.Register.cs`

- [ ] **Step 1: 创建 LocalizationInformationWindow.cs**

参考 `ResourceInformationWindow`：

- 未初始化 → 显示 Status
- 已初始化 → `GetDebugSnapshot()` 展示 CurrentLanguage、IsReady、UniqueKeyCount、RowCount、RegisteredLocalizeTextCount、MissingKeyWarningCount
- `#if DEVELOPMENT_BUILD || UNITY_EDITOR`：语言切换按钮

- [ ] **Step 2: 注册到 DebuggerManager**

```csharp
private LocalizationInformationWindow _localizationInformationWindow = new LocalizationInformationWindow();

RegisterDebuggerWindow("Profiler/Localization", _localizationInformationWindow);
```

- [ ] **Step 3: Play Mode 验证**

Ctrl+G 打开 Debugger → Profiler/Localization 页签可见数据。

---

### Task 10: DevRecord 与 spec 状态更新

**Files:**
- Create: `DevRecord/LocalizationManager.md`
- Modify: `docs/superpowers/specs/2026-08-30-localization-manager-design.md`

- [ ] **Step 1: 编写 DevRecord/LocalizationManager.md**

参照 `DevRecord/ResourceManager.md` 结构：职责、关键路径、API、Luban 表约定、export_code/L10nKeys、与 GameContext 集成、验收清单。

- [ ] **Step 2: 更新设计 spec 状态**

```markdown
> 状态：已审阅（计划已生成）
> 关联计划：`docs/superpowers/plans/2026-08-30-localization-manager.md`
```

- [ ] **Step 3: 最终验收（Play Mode）**

- [ ] 默认语言 zh-CN：`Get("ui.common.confirm")` → 「确认」
- [ ] `SetLanguage(ZhTW)` → 「確認」；LocalizeText 同步刷新
- [ ] `Get(L10nKeys.Ui.Bag.ItemCount, 3)` → 「拥有 3 个」
- [ ] 缺 key 返回 key 本身 + LogWarning
- [ ] 重启后 PlayerPrefs 语言保持
- [ ] `L10nKeys` 不含 export_code=false 的 key

- [ ] **Step 4: 检查 diff**

Run: `git diff --check`

---

## Spec Coverage Self-Review

| Spec 要求 | Task |
|-----------|------|
| Luban 长表 TbLocalization | Task 1 |
| export_code 校验 | Task 2 |
| L10nKeys 选择性生成 | Task 2 |
| Table 包 JSON | Task 1 |
| ConfigLoaded 构建缓存 | Task 5 |
| 三语 + 默认 zh-CN | Task 3, 4, 5 |
| PlayerPrefs | Task 4 |
| Get / 格式化 | Task 4, 5 |
| LocalizeText | Task 7 |
| LanguageChangedEvent | Task 3, 5, 7 |
| GameContext 注册 | Task 6 |
| Editor 调试窗 | Task 8 |
| GameDebugger 面板 | Task 9 |
| ISdkLanguageProvider 占位 | Task 3 |
| DevRecord | Task 10 |
| Phase 2 不做项 | 未纳入任务（符合 spec） |

**Placeholder scan:** 无 TBD/TODO/「implement later」。

**Type consistency:** `GameLanguage`、`LocalizationCache.TryResolve`、`L10nKeys` 命名与 spec 一致；Luban bean 字段名在 Task 1 Step 4 对齐。
