# Patch（热更新与资源启动）

Patch 层负责游戏启动后的资源包初始化、版本更新、资源下载与 HybridCLR 热更加载，最终进入 HotPatch 游戏场景。源码位于 `Assets/Scripts/Patch`，**AOT 程序集**，不随热更 DLL 替换。

## 职责概览

- **Procedure 状态机**：按顺序执行 Launch → Splash → InitPackage → 更新/下载 → LoadAssembly → StartGame。
- **YooAsset 多包管理**：默认初始化 **Res / Table / DLL** 三个 Package。
- **HybridCLR**：运行时加载热更程序集与 AOT 元数据（非 Editor 模式）。
- **InitialCtrl**：Patch 阶段加载进度 UI 与 MessageBox，与 HotPatch `GameInit` 共用同一套 UI。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Procedure/Framework/ProcedureProcess.cs` | Patch 入口 MonoBehaviour，Procedure 注册与切换 |
| `Procedure/Framework/ProcedureBase.cs` | Procedure 抽象基类（Init / Execute / Exit） |
| `Procedure/Framework/ProcedureSession.cs` | 跨 Procedure 共享状态（Package 版本、下载器等） |
| `Procedure/Framework/ProcedureName.cs` | Procedure 枚举 |
| `Procedure/ProcedureLaunch.cs` | 启动：帧率设置 → Splash |
| `Procedure/ProcedureSplash.cs` | Splash + `InitialCtrl.Initialize` → InitPackage |
| `Procedure/ProcedureInitPackage.cs` | YooAsset 初始化全部 Package |
| `Procedure/ProcedureUpdateVersion.cs` | 请求各 Package 远端版本号 |
| `Procedure/ProcedureUpdateManifest.cs` | 更新资源清单 |
| `Procedure/ProcedureCreateDownloader.cs` | 创建下载器 |
| `Procedure/ProcedureDownloadFile.cs` | 下载资源文件 |
| `Procedure/ProcedureDownloadOver.cs` | 下载完成 |
| `Procedure/ProcedureClearCache.cs` | 清理缓存 |
| `Procedure/ProcedureLoadAssembly.cs` | HybridCLR 加载热更 DLL |
| `Procedure/ProcedureStartGame.cs` | 加载 GameApp 场景，Dispose InitialCtrl |
| `Settings/PatchSettings.cs` | ScriptableObject 总配置 |
| `Settings/PatchResourcesConfig.cs` | Package 名、场景名、CDN 地址 |
| `Settings/PatchHybridConfig.cs` | HybridCLR 热更/AOT 程序集列表 |
| `Settings/PatchSettingsUtils.cs` | 配置读取、下载路径、平台名 |
| `InitialCtrl/InitialCtrl.cs` | Patch UI 静态入口 |
| `InitialCtrl/IntialLoadCtrl.cs` | 进度条与标题 |
| `InitialCtrl/IntialHotfixCtrl.cs` | MessageBox |

## 架构简图

```
ProcedureProcess (MonoBehaviour)
  └─ ProcedureSession（共享状态）
  └─ ProcedureBase[]（按 ProcedureName 索引）
       │
       ├─ Launch → Splash → InitPackage
       ├─ UpdateVersion → UpdateManifest
       ├─ CreateDownloader → DownloadFile → DownloadOver
       ├─ ClearCache → LoadAssembly
       └─ StartGame → 加载 GameApp 场景
            │
            └─ HotPatch GameInit → GameCore
```

## Procedure 流程

| 顺序 | Procedure | 说明 |
|------|-----------|------|
| 1 | ProcedureLaunch | `targetFrameRate = 60`，切 Splash |
| 2 | ProcedureSplash | `InitialCtrl.Initialize()`，切 InitPackage |
| 3 | ProcedureInitPackage | `YooAssets.Initialize()`，逐个 Init Package |
| 4 | ProcedureUpdateVersion | 请求各 Package 远端版本 |
| 5 | ProcedureUpdateManifest | 更新 Manifest |
| 6 | ProcedureCreateDownloader | 创建 ResourceDownloader |
| 7 | ProcedureDownloadFile | 执行下载 |
| 8 | ProcedureDownloadOver | 下载结束处理 |
| 9 | ProcedureClearCache | 清理无用缓存 |
| 10 | ProcedureLoadAssembly | HybridCLR 加载热更 DLL |
| 11 | ProcedureStartGame | 加载游戏场景，`InitialCtrl.Dispose()` |

Procedure 切换：`ProcedureProcess.ChangeProcedure<T>(ProcedureName)` — 先 `Exit` 当前，再 `Execute` 下一节点；切换时 `InitialCtrl.ResetLoading()`。

## 配置

### PatchSettings

- 资源路径：`Resources/PatchSettings/PatchSettings`（ScriptableObject）
- 创建菜单：**Patch → PatchSettings**
- 子配置：
  - `PatchResourcesConfig`：Package、场景、CDN
  - `PatchHybridConfig`：HybridCLR 程序集列表

### PatchResourcesConfig

| 字段 | 默认值 / 说明 |
|------|---------------|
| `ResPackageNames` | `Res`, `Table`, `DLL` |
| `GameSceneName` | `GameApp` |
| `ServerType` | `Intranet`（见 PatchServerTypeEnum） |
| CDN 地址 | Editor / Inner / Extra / Formal 四套 URL |

### Package 职责

| Package | 用途 |
|---------|------|
| **Res** | 游戏场景与常规资源；StartGame 加载 `GameSceneName` |
| **Table** | 配表 JSON；HotPatch `ConfigDataManager` 运行时读取 |
| **DLL** | HybridCLR 热更程序集（`.bytes`） |

### PatchServerTypeEnum

| 值 | 模式 | InitPackage 行为 |
|----|------|------------------|
| Editor | 编辑器模拟 | `EditorSimulateModeHelper.SimulateBuild` |
| Intranet / Extranet / Formal | 远端热更 | `HostPlayMode` + CDN 下载 |

下载路径：`{CDN}/{packageName}/{Platform}/{fileName}`（`PatchSettingsUtils.GetResDownLoadPath`）。

## YooAsset 初始化

`ProcedureInitPackage` 对每个 `ResPackageNames` 中的包：

1. `YooAssets.TryGetPackage` / `CreatePackage`
2. 按 `ServerType` 选择 EditorSimulate 或 HostPlayMode 参数
3. `package.InitializeAsync`，失败弹 MessageBox 可重试

全部成功后 → `ProcedureUpdateVersion`。

## HybridCLR（ProcedureLoadAssembly）

| 条件 | 行为 |
|------|------|
| Editor 或未启用 HybridCLR | 直接 `GetMainLogicAssembly()`（已加载程序集） |
| 真机 + HybridCLR | 先加载 AOT 元数据，再 `LoadHotUpdateAssembliesAsync` |

配置来源：`PatchHybridConfig`

- `HotUpdateAssemblies`：热更 DLL 列表
- `AOTMetaAssemblies`：AOT 元数据补充列表
- `LogicMainDllName`：主逻辑程序集名
- DLL 资源从 **DLL** Package 加载（`AssemblyTextAssetPath` + `.bytes` 后缀）

## InitialCtrl（Patch UI）

| API | 说明 |
|-----|------|
| `Initialize()` | 绑定 UICanvas 下 `UI_HotfixLoading` |
| `SetProgress(float)` | 更新进度条 |
| `SetLoadTitle(string)` | 更新标题文本 |
| `ShowMessageBox(...)` | 错误/确认弹窗 |
| `Dispose()` | StartGame 完成后释放 UI 控制器 |

HotPatch `GameInit.Start` 复用同一套 UI 显示 GameCore 加载进度，直至 `ProcedureStartGame` 调用 `InitialCtrl.Dispose()`。

## 与 HotPatch 衔接

```
Patch.ProcedureStartGame
  └─ YooAssets.LoadSceneAsync("GameApp")
       └─ GameInit (HotPatch)
            └─ GameCenter → GameContext.Init()
                 └─ ConfigDataManager.Load  ← 依赖 Table 包已在 InitPackage 就绪
```

Patch 负责「资源与 DLL 就绪 + 进场景」；HotPatch GameCore 负责「Manager 生命周期与业务启动队列」。

## 扩展 Procedure

1. 在 `ProcedureName` 枚举中追加（保持顺序语义）。
2. 继承 `ProcedureBase`，实现 `OnExecute`（及可选 `OnInit` / `OnExit`）。
3. 在 `ProcedureProcess.RegisterProcedureList` 中 `RegisterProcedure<T>`。
4. 在上游 Procedure 中 `ChangeProcedure` 到新节点。

## 已知注意点

- Patch 为 AOT 代码，修改后需重新打母包，不能仅热更 DLL。
- `ProcedureProcess.ChangeProcedure` 切换时会 `SetProgress(1f)`，各 Procedure 内需自行设置标题/进度。
- Editor 模式下不走远端下载，但修改资源后可能需要 YooAsset Simulate Build。
- `InitialLoadCtrl` / `IntialHotfixCtrl` 文件名拼写与源码一致（`Intial` 非 `Initial`）。
- Splash 动画逻辑当前为占位，直接 InitPackage。

## 参考

- YooAsset 三包配置与构建：[YooAsset.md](YooAsset.md)
- HybridCLR 编译与 DLL 加载：[HybridCLR.md](HybridCLR.md)
- 配表运行时加载：[ConfigDataManager.md](ConfigDataManager.md)
- HotPatch 启动与 Manager：[GameCore.md](GameCore.md)
