# HybridCLR（热更程序集）

第三方热更新方案（`com.code-philosophy.hybridclr`），使 IL2CPP 下可加载额外 C# 程序集。本项目 HotPatch 逻辑（`Assets/Scripts/HotPatch`）设计为热更域；Patch 层（AOT）负责加载 DLL。

## 职责概览

- **编译期**：将热更程序集编译为 DLL，AOT 程序集裁剪后生成补充元数据。
- **打包期**：DLL 转为 `.bytes` 放入 `Assets/GameRes/DLL`，由 YooAsset **DLL** 包收集。
- **运行期**：Patch `ProcedureLoadAssembly` 加载 AOT 元数据 + 热更 DLL，再进入 HotPatch 场景。

## 关键路径

| 文件 / 目录 | 说明 |
|-------------|------|
| `Assets/Scripts/Editor/BuildDLLCommand.cs` | 菜单：编译并复制 DLL 到 `GameRes/DLL` |
| `Assets/Scripts/Patch/Settings/PatchHybridConfig.cs` | 热更/AOT 程序集列表、主逻辑 DLL 名 |
| `Assets/Scripts/Patch/Procedure/ProcedureLoadAssembly.cs` | 运行时加载 AOT 元数据与热更 DLL |
| `Assets/GameRes/DLL/*.bytes` | 打包前的 DLL 文本资产 |
| `Assets/HybridCLRGenerate/link.xml` | 链接保护（自动生成/维护） |
| `Assets/HybridCLRGenerate/AOTGenericReferences.cs` | AOT 泛型引用清单（HybridCLR 生成） |
| `Packages/manifest.json` | `com.code-philosophy.hybridclr` 包引用 |

## 架构简图

```
[Editor] HybridCLR Generate/Build
        │
        ├─ CompileDll → 热更 DLL（如 Assembly-CSharp.dll）
        └─ Strip AOT → 补充元数据（mscorlib 等）
                │
                ▼
BuildDLLCommand.Copy → Assets/GameRes/DLL/*.bytes
                │
                ▼
YooAsset 构建 DLL 包（见 YooAsset.md）
                │
                ▼
Patch ProcedureLoadAssembly
        ├─ LoadMetadataForAOTAssembly（真机）
        └─ Assembly.Load(热更 bytes)
                │
                ▼
ProcedureStartGame → HotPatch GameInit / GameCore
```

## 配置

### 脚本宏

| 宏 | 作用 |
|----|------|
| `ENABLE_HYBRIDCLR` | 启用 HybridCLR；`BuildDLLCommand` 静态构造中设置 `SettingsUtil.Enable` |

未定义时 `PatchHybridConfig.EnableHyBridCLR` 为 false，走 Editor 式直接 `GetMainLogicAssembly()`。

### PatchHybridConfig（PatchSettings 内）

| 字段 | 默认值 | 说明 |
|------|--------|------|
| `HotUpdateAssemblies` | `Assembly-CSharp.dll` | 热更程序集列表 |
| `AOTMetaAssemblies` | mscorlib、System、System.Core、UnityEngine.CoreModule | AOT 补充元数据 |
| `LogicMainDllName` | `Assembly-CSharp.dll` | 主逻辑程序集标识 |
| `AssemblyTextAssetExtension` | `.bytes` | 打包后缀 |
| `AssemblyTextAssetPath` | `AssetRaw/DLL`（配置项；实际复制目标见 BuildDLLCommand） | 历史字段，运行时以 YooAsset DLL 包为准 |

实际复制目录以 `BuildDLLCommand` 为准：`Assets/GameRes/DLL/`。

### 程序集划分

| 程序集 | 位置 | 热更 |
|--------|------|------|
| Patch | `Assets/Scripts/Patch/Patch.asmdef` | 否（AOT 母包） |
| HotPatch | `Assets/Scripts/HotPatch/`（默认 Assembly-CSharp 或独立 asmdef） | 是 |
| ThirdParty | `Assets/Scripts/ThirdParty/` | 视 HybridCLR 热更列表配置 |

当前热更主程序集为 **Assembly-CSharp.dll**（HotPatch + 同程序集内脚本）。

## 编辑器工作流

### 菜单

**HybridCLR → Build → BuildAssets And Copy To AssemblyTextAssetPath**

对应 `BuildDLLCommand.BuildAndCopyDlls()`：

1. `CompileDllCommand.CompileDll(activeBuildTarget)` — 编译热更 DLL
2. `CopyAOTAssembliesToAssetPath()` — 复制裁剪后 AOT 元数据（`.bytes`）
3. `CopyHotUpdateAssembliesToAssetPath()` — 复制热更 DLL（`.bytes`）
4. `AssetDatabase.Refresh`

### 首次 / AOT 元数据缺失时

AOT 补充 DLL 来自 **BuildPlayer 后 IL2CPP Strip** 输出。若报错「文件不存在」：

1. 先完整 **Build 一次游戏 App**（生成 Strip 后 AOT DLL）
2. 再执行 **HybridCLR/Build/BuildAssets And Copy...**
3. 构建 YooAsset **DLL** 包并部署

### 完整发布 Checklist

1. 修改 HotPatch 代码。
2. HybridCLR 面板生成/link（按需）：`link.xml`、`AOTGenericReferences`。
3. **BuildAssets And Copy** → 更新 `GameRes/DLL/*.bytes`。
4. YooAsset 构建 **DLL** 包（及有变更的 Res/Table）。
5. 上传 CDN；真机验证 Patch 全流程。

## 运行时加载（ProcedureLoadAssembly）

| 条件 | 行为 |
|------|------|
| Editor 或未启用 HybridCLR | `GetMainLogicAssembly()`，从已加载域查找 |
| 真机 + HybridCLR | 先 AOT 元数据，再 `Assembly.Load` 热更 bytes |

加载顺序：

1. **AOT 元数据**（仅 `#if !UNITY_EDITOR` 且 EnableHyBridCLR）：  
   对每个 `AOTMetaAssemblies` 从 DLL 包加载 `.bytes` → `RuntimeApi.LoadMetadataForAOTAssembly`（`SuperSet` 模式）
2. **热更程序集**：对每个 `HotUpdateAssemblies` → `Assembly.Load(bytes)`  
3. 匹配 `LogicMainDllName` 的 assembly 作为主逻辑程序集
4. 成功 → `ProcedureStartGame`

资源加载：`LoadAssemblyAssetAsync` 优先从 **DLL** YooAsset 包异步加载；包不存在时 fallback `YooAssets.LoadAssetSync`。

## HybridCLRGenerate

| 文件 | 说明 |
|------|------|
| `link.xml` | 防止必要类型被 IL2CPP 裁掉 |
| `AOTGenericReferences.cs` | 记录需 AOT 泛型实例；辅助排查补元数据 |

由 HybridCLR Unity 插件菜单生成/更新，**勿随意手改**（除非明确知道影响）。

## 与 YooAsset / Patch 关系

```
HybridCLR 产出 .bytes
    → GameRes/DLL
    → YooAsset DLL 包
    → Patch LoadAssembly
    → HotPatch 代码生效
```

- Patch 层代码不在热更 DLL 内，修改 Patch 需重打母包。
- HotPatch Manager、业务逻辑在热更 DLL 内，可只更 DLL 包。

## 已知注意点

- `EnableHyBridCLR` 由编译宏控制，不是 Inspector 勾选。
- AOT 元数据 DLL 名须与 Strip 输出一致；增删程序集需同步 `PatchHybridConfig.AOTMetaAssemblies`。
- 热更 DLL 在 YooAsset 中以 **无 `.dll` 后缀的 asset 名** 加载（如 `Assembly-CSharp` 对应 `Assembly-CSharp.dll.bytes`）。
- Editor Play 通常不走 `Assembly.Load`，直接调试已编译程序集；真机行为才与热更一致。
- 官方文档：https://www.hybridclr.cn/

## 参考

- YooAsset DLL 包：[YooAsset.md](YooAsset.md)
- Patch 加载流程：[Patch.md](Patch.md)
- HotPatch 启动：[GameCore.md](GameCore.md)
