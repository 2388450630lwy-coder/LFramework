# LocalizationManager

L2 本地化运行时：Luban 宽表查表、三语切换、LocalizeText 自动刷新、可选 L10nKeys 常量导出。源码位于 `Assets/Scripts/HotPatch/Core/Localization`。

## 职责概览

- **数据**：`TbLocalization` 宽表（key + 三语列 + export_code），Table 包热更。
- **运行时**：`LocalizationManager` 监听 `ConfigLoadedEvent` 构建缓存，提供 `Get` / `SetLanguage`。
- **UI**：`LocalizeText` 挂 TMP/Text，语言切换自动刷新。
- **常量**：`export_code=true` 的 key 打表后生成 `LocalizationKey.g.cs`。
- **调试**：Editor `LocalizationDebugWindow` + GameDebugger `Profiler/Localization`。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Localization/LocalizationManager.cs` | 对外入口 |
| `Core/Localization/LocalizeText.cs` | UI 绑定组件 |
| `Core/Localization/LocalizationKey.g.cs` | 自动生成常量 |
| `Core/Localization/GameLanguage.cs` | 语言枚举 |
| `Core/Localization/Internal/LocalizationTableReader.cs` | 直读 TbLocalization |
| `Editor/Localization/LubanLocalizationCodegen.cs` | L10nKeys 生成 |
| `Editor/Localization/LocalizationDebugWindow.cs` | Editor 调试 |
| `Tables/Excel/Data/localization.xlsx` | 字符串源表 |

## Luban 表约定

宽表字段：`id`, `key`, `desc`, `zh_cn`, `zh_tw`, `en`, `export_code`（每 key 一行）

| lang | GameLanguage |
|------|--------------|
| zh_cn | ZhCN（默认） |
| zh_tw | ZhTW |
| en | En |

| export_code | 用途 |
|-------------|------|
| false | 仅 LocalizeText / Prefab 绑定 |
| true | 导出到 `LocalizationKey`，供 C# 引用 |

## 与 GameContext 集成

```csharp
AddGameManager<ConfigDataManager>(GameManagerName.ConfigDataManager);
AddGameManager<LocalizationManager>(GameManagerName.LocalizationManager);
```

- Init：`LanguageStore.Load()`；订阅 `ConfigLoadedEvent`。
- 就绪：`ConfigDataManager.Load` 完成后直接读 `TbLocalization`（无内存缓存）

## 对外 API

```csharp
LocalizationManager.Instance.Get("ui.common.confirm");
LocalizationManager.Instance.Get(LocalizationKey.UiBagItemCount, 3);
LocalizationManager.Instance.SetLanguage(GameLanguage.ZhTW);
LocalizationManager.Instance.ContainsKey("ui.login.title");
```

## 回退与错误

- 查表：当前语言 → zh_cn → 返回 key + LogWarning
- `IsReady == false`：`Get` 返回 key + LogWarning
- 格式化失败：LogWarning，保留模板

## 参考

- 设计规格：`docs/superpowers/specs/2026-08-30-localization-manager-design.md`
- 配表：`DevRecord/ConfigDataManager.md`
- 启动：`DevRecord/GameCore.md`
