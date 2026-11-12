# QualityManager

客户端画质分级管理器：硬件/GPU 自动分档、Luban 配表驱动、六档 URP Asset 切换、PlayerPrefs 持久化。源码位于 `Assets/Scripts/HotPatch/Core/Quality/`。

## 职责概览

- 六档逻辑画质（`QualityTier` 0~5）与 Unity `QualitySettings` / 独立 URP Asset 一一对应。
- **Phase A**（`OnInit`）：PlayerPrefs + 代码内置硬件/GPU 规则，保证启动即有可用画质。
- **Phase B**（`ConfigLoadedEvent`）：读取 Luban 全局/档位/GPU 白名单配表，Auto 模式重新分档。
- 广播 `QualityChangedEvent`；GameDebugger **Information/Other/Quality** 面板可调试切档。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Quality/QualityManager.cs` | 对外唯一入口 |
| `Core/Quality/QualityTier.cs` | 档位枚举 + `QualityTierProfile` / `QualityTierInfo` |
| `Core/Quality/Internal/QualityDetectionPipeline.cs` | 硬件分档 + GPU 白名单编排 + 移动端封顶 |
| `Core/Quality/Internal/QualityGpuMatcher.cs` | GPU pattern 匹配（配表优先，代码 fallback） |
| `Core/Quality/Internal/QualityProfileResolver.cs` | 档位参数（`TbQualityTier` 优先，内置 fallback） |
| `Core/Quality/Internal/QualityEngineApplier.cs` | `SetQualityLevel` + QualitySettings 写入 + URP 状态读取 |
| `Core/Event/Events/QualityChangedEvent.cs` | 画质变更事件 |
| `Settings/URP/URP_Asset_Tier0~5` | 六档预置 URP Pipeline Asset |
| `Settings/URP/URP_Renderer_Mobile / PC` | Tier0~2 / Tier3~5 使用的 Renderer |
| `Tables/Excel/Data/GlobalData.xlsx`、`QualityTier.xlsx`、`GpuProfile.xlsx` | Luban 配表源（Tables 与 client 同级） |
| `ThirdParty/GameDebugger/.../QualityInformationWindow.cs` | 调试面板 |

## 架构简图

```
PlayerPrefs / SystemInfo / Luban Tables
        │
        ▼
QualityDetectionPipeline ──▶ QualityTier
        │
        ▼
QualityProfileResolver ──▶ QualityTierProfile
        │
        ▼
QualityEngineApplier
        │
        ▼
QualitySettings.SetQualityLevel → URP_Asset_Tier*
        │
        ▼
QualityChangedEvent
```

## 与 GameContext 集成

- 注册：`GameContext.RegisterGameManagers()` L1，`ResourceManager` 之后、`ConfigDataManager` 之前。
- Init 顺序约束：Phase A 不依赖配表；Phase B 在 `ConfigDataManager.Load` 完成后的 `ConfigLoadedEvent` 触发。
- `GameInit` 不再硬编码 `Application.targetFrameRate`，由 QualityManager 设置。

## Luban 配表

| 表 | 模式 | 用途 |
|---|---|---|
| `TbGlobalData` → `Game.Core.GlobalData` | Key-map / 静态字段 | 首启 Auto、默认 FPS、移动端最高档、GPU 白名单开关、applyExpensive |
| `TbQualityTier` | map | 各档 name / FPS / renderScale / shadow / MSAA / LOD 等 |
| `TbGpuProfile` | map | GPU pattern 匹配（Contains/StartsWith/Regex）+ tier 偏移/上下限 |

打表：编辑器一键打表同时生成 Luban 表和 `GlobalData.g.cs`，JSON 进入 `Assets/GameRes/Table/`，需重打 YooAsset **Table** 包。仅改值可走 `Tables/Excel/gen.bat`；新增或修改静态字段定义需执行编辑器后处理并重编代码。

画质全局配置通过以下静态字段读取：`IsQualityAutoEnabledByDefault`、`QualityDefaultTargetFps`、`QualityMobileMaxTier`、`IsQualityGpuWhitelistEnabled`、`ShouldApplyExpensiveQualityChanges`。玩家已有的自动分档、目标帧率偏好仍按原规则优先，不改 PlayerPrefs 键或保存值。

## 对外 API

```csharp
QualityTier CurrentTier { get; }
int UnityQualityIndex { get; }
bool IsAutoQuality { get; }
bool IsConfigReady { get; }
int TargetFrameRate { get; }
float RenderScale { get; }
float ShadowDistance { get; }

QualityTier DetectRecommendedTier();
string GetTierDisplayName(QualityTier tier);
QualityTierInfo GetCurrentTierInfo();

void SetAutoQuality(bool enabled, bool applyExpensiveChanges = true);
void ApplyAutoQuality(bool applyExpensiveChanges = true);
void SetQuality(QualityTier tier, bool applyExpensiveChanges = true);
void SetTargetFrameRate(int frameRate);
void SetRenderScale(float scale);  // 当前忽略，renderScale 由 URP Asset 档位绑定
```

## URP 策略

- 六档各自绑定独立 `URP_Asset_Tier*`，运行时**不 Clone、不直接改 ScriptableObject**。
- 切档仅调用 `QualitySettings.SetQualityLevel(index, applyExpensiveChanges)`。
- Tier0~2 使用 `URP_Renderer_Mobile`；Tier3~5 使用 `URP_Renderer_PC`。
- `Phase 1` 过渡产物 `URP_Asset_Mobile/PC` 已删除，不再使用。

## 调试

- 运行时：`` ` `` 打开 GameDebugger → **Information / Other / Quality**
- 显示 `GetCurrentTierInfo()`：档位、Auto、URP Asset、RenderScale、GPU 匹配等
- 支持 Auto 开关、手动切档、推荐档应用、目标 FPS 切换

## 已知注意点

- 移动端 Auto 分档受 `GlobalData.QualityMobileMaxTier` 封顶（默认 VeryHigh = 4）。
- `SetRenderScale` 仅 LogWarning；改渲染比例需换档或改 URP Asset / 配表。
- HotPatch 引用 URP AOT 程序集；新增 URP API 后可能需 HybridCLR Generate/All。

## 实施阶段

| 阶段 | 内容 | 状态 |
|---|---|---|
| Phase 1 | 六档 URP Asset + QualityManager 运行时 + GameContext 接入 | 已完成 |
| Phase 2 | Luban 三表 + ConfigLoadedEvent Phase B | 已完成 |
| Phase 3 | GameDebugger 对接 + DevRecord 文档 | 已完成 |
