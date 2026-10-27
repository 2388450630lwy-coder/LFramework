# YooAsset（资源包）

第三方资源框架（`com.tuyoogame.yooasset` 2.3.18），负责 AssetBundle 收集、构建与运行时加载。本项目通过 **Res / Table / DLL** 三包与 Patch 层集成。

## 职责概览

- **编辑器**：AssetBundle Collector 配置收集规则，构建 AB 包。
- **运行时**：Patch `ProcedureInitPackage` 初始化包；后续 Procedure 更新 Manifest、下载资源。
- **HotPatch**：`ConfigDataManager` 读 **Table** 包；`ProcedureStartGame` 从 **Res** 包加载场景。

## 关键路径

| 文件 / 目录 | 说明 |
|-------------|------|
| `Assets/Resources/PatchSettings/AssetBundleCollectorSetting.asset` | 三包 Collector 配置 |
| `Assets/Resources/PatchSettings/YooAssetSettings.asset` | 全局设置（默认输出目录 `yoo`） |
| `Assets/Resources/PatchSettings/PatchSettings.asset` | Package 名列表与 CDN 地址 |
| `Assets/GameRes/` | 主要资源源目录（Art、Table、DLL） |
| `Bundles/` | 本地构建/Simulate 输出（如 `StandaloneWindows64/*/Simulate/`） |
| `yoo/` | YooAsset 运行时缓存/足迹文件 |
| Patch `ProcedureInitPackage.cs` | Editor Simulate / HostPlayMode 初始化 |

## 三包配置

Collector 定义于 `AssetBundleCollectorSetting.asset`：

| Package | 说明 | 收集路径 | 打包规则 |
|---------|------|----------|----------|
| **Res** | 游戏资源 | `Assets/GameRes/Art/*`（Effect、Font、Material、Prefabs、Scene、Shader、UIRaw 等分组） | 多数 `PackDirectory`；Scene 按文件名寻址 |
| **Table** | 配表 JSON | `Assets/GameRes/Table` | `PackDirectory`；`AddressByFileName` |
| **DLL** | 热更程序集 | `Assets/GameRes/DLL` | `PackSeparately`（每个 `.bytes` 独立包） |

Package 名须与 `PatchResourcesConfig.ResPackageNames` 一致（默认 `Res, Table, DLL`）。

### Res 包分组（节选）

Effect / Font / Material / Prefabs / Scene / Shader / UIRaw（Altas + Raw）。

### Table 包

- 数据来源：Luban 打表输出 → `Assets/GameRes/Table/*.json`
- 运行时：`ConfigDataManager` 通过 `YooAssets.GetPackage("Table")` 加载

### DLL 包

- 数据来源：HybridCLR 编译输出 → `Assets/GameRes/DLL/*.bytes`
- 运行时：`ProcedureLoadAssembly` 从 **DLL** 包加载热更与 AOT 元数据

## 架构简图

```
AssetBundleCollectorSetting
        │
        ▼
  [Editor 构建 AB]
        │
        ├─ Simulate → Bundles/{Platform}/*/Simulate/
        └─ 正式包 → 上传 CDN（Patch CDN 路径）
                │
                ▼
Patch ProcedureInitPackage
        ├─ Editor: EditorSimulateModeHelper.SimulateBuild
        └─ 真机: HostPlayMode + RemoteServices
                │
                ▼
UpdateVersion → UpdateManifest → Download → ...
                │
                ▼
HotPatch 运行时 LoadAsset / LoadScene
```

## 运行时模式

| PatchServerTypeEnum | YooAsset 模式 | 说明 |
|---------------------|---------------|------|
| Editor | EditorSimulateMode | 本地 SimulateBuild，无需 CDN |
| Intranet / Extranet / Formal | HostPlayMode | 内置 + 缓存文件系统，CDN 拉取 |

CDN 路径格式（`PatchSettingsUtils.GetResDownLoadPath`）：

```text
{CDN基址}/{packageName}/{Platform}/{fileName}
```

Platform 示例：`Windows64`、`Android`、`IOS`、`MacOS`。

## 与 Patch 集成

| Procedure | YooAsset API |
|-----------|--------------|
| InitPackage | `YooAssets.Initialize()`、`package.InitializeAsync` |
| UpdateVersion | `package.RequestPackageVersionAsync()` |
| UpdateManifest | `package.UpdatePackageManifestAsync(version)` |
| CreateDownloader | `package.CreateResourceDownloader` |
| DownloadFile | `downloader.BeginDownload()` |
| ClearCache | `package.ClearCacheFilesAsync` |
| StartGame | `package.LoadSceneAsync` + `SetDefaultPackage(Res)` |
| LoadAssembly | `package.LoadAssetAsync<TextAsset>`（DLL 包） |

详见 [Patch.md](Patch.md)。

## 编辑器工作流

### 日常开发（Editor Simulate）

1. 修改 `Assets/GameRes/` 下资源（或打表更新 Table、编译 DLL 更新 DLL 包源文件）。
2. Unity 菜单 **YooAsset → AssetBundle Collector** 确认收集规则。
3. **YooAsset → AssetBundle Builder** 构建（或 Play 时由 `SimulateBuild` 自动生成）。
4. `PatchSettings.ServerType = Editor`，Play 即走 Simulate 模式。

> 修改 Table JSON 或 DLL `.bytes` 后若加载旧数据，重新 Simulate Build 对应 Package。

### 真机 / 热更新验证

1. 构建三包 AB（目标平台）。
2. 将输出上传到 `PatchSettings` 配置的 CDN 路径。
3. `ServerType` 设为 Intranet / Extranet / Formal。
4. 真机或 Player 走完整 UpdateVersion → Download 流程。

## 构建输出

本地 Simulate 示例路径：

```text
Bundles/StandaloneWindows64/Res/Simulate/
Bundles/StandaloneWindows64/Table/Simulate/
Bundles/StandaloneWindows64/DLL/Simulate/
```

含 `{Package}_Simulate.bytes/json/hash`、`{Package}.version` 等。

## 已知注意点

- `YooAssetSettings` 中 `DefaultYooFolderName: yoo`，与项目根 `yoo/` 目录对应。
- **Res** 为默认包：`ProcedureStartGame` 对 `ResPackageNames[0]` 调用 `SetDefaultPackage`。
- Table 包 `EnableAddressable: 0`，按文件名加载 JSON；与 Luban 小写表名约定一致。
- DLL 包 `PackSeparately`，每个程序集独立 AB，便于热更替换。
- 三包顺序在 Patch 中按 `ResPackageNames` 列表遍历，顺序本身不影响 Init，但 StartGame 依赖第一项为 Res。

## 参考

- 官方文档：https://www.yooasset.com/
- Patch 启动流程：[Patch.md](Patch.md)
- 配表 JSON 来源：[ConfigDataManager.md](ConfigDataManager.md)
- DLL 编译与打包：[HybridCLR.md](HybridCLR.md)
