# ConfigDataManager

Luban 配表运行时加载与访问入口，涵盖 **Tables 配表规范**、**Luban 编辑器工具链** 与 HotPatch 运行时 API。源码位于 `Assets/Scripts/HotPatch/Core/Config`；普通表通过 `ConfigDataManager.Instance` 访问，全局静态参数通过 `Game.Core.GlobalData` 字段读取。

> **前置依赖**：配表 JSON 由 YooAsset **Table** 包提供，Table 包在 Patch 层初始化。详见 [Patch.md](Patch.md)。

## 职责概览

- **编辑期**：与 `client` 同级的 `Tables/Excel/` 维护 Luban Excel 源表；Unity **配表编辑器** 内嵌查看/编辑/校验/打表。
- **导出期**：Luban 生成 C# 代码（`HotPatch/Tables`）与 JSON 数据（`Assets/GameRes/Table`）；`LubanConfigCodegen` 自动生成 `ConfigDataManager.g.cs`。
- **运行期**：`ConfigDataManager.Load` 从 Table 包同步加载 JSON，构建 `cfg.Tables`；加载完成后广播 `ConfigLoadedEvent` 与 `GameEventId.ConfigLoadComplete`。

## 配表管线简图

```
[编辑] Tables/Excel/Data/*.xlsx
           │
           ▼
[打表] LubanGenerateRunner (dotnet Luban.dll -t client)
           ├─ 代码 → Assets/Scripts/HotPatch/Tables/
           ├─ 数据 → Assets/GameRes/Table/*.json
           └─ LubanConfigCodegen → ConfigDataManager.g.cs
           │
           ▼
[打包] YooAsset Table 包（见 Patch 配置）
           │
           ▼
[运行时] ConfigDataManager.Load
           ├─ YooAssets.GetPackage("Table")
           ├─ cfg.Tables(loader) → TbItem / TbReward / ...
           └─ EventManager.BroadcastEvent
```

---

## Tables 配表规范

### 目录结构

> 以下 `Tables/` 均指 **与 Unity 工程 `client` 同级** 的目录（例如 `trunk/Tables/`）。

| 路径 | 说明 |
|------|------|
| `Tables/Excel/luban.conf` | Luban 工程配置（schema、target、分组） |
| `Tables/Excel/gen.bat` | 命令行打表脚本（与编辑器参数一致） |
| `Tables/Excel/Data/` | **业务 Excel**（配表编辑器扫描此目录，不含子目录） |
| `Tables/Excel/Data/__tables__.xlsx` | 表定义（表名、输入文件、主键等） |
| `Tables/Excel/Data/__beans__.xlsx` | Bean 结构定义 |
| `Tables/Excel/Data/__enums__.xlsx` | 枚举定义 |
| `Tables/Excel/Defines/` | 额外类型定义（如 `builtin.xml` 中的 vector2/3/4） |
| `Tables/Tools/Luban/Luban.dll` | Luban 导表工具（需自行下载） |

### luban.conf 要点

- **groups**：`c`（客户端）、`s`（服务端）、`e`（编辑器），默认均启用。
- **schemaFiles**：`Defines` + `__tables__` / `__beans__` / `__enums__` 三类 schema Excel。
- **targets**：打表使用 **client** target（`groups: ["c"]`，`topModule: cfg`）。
- **dataDir**：`Data`（相对 `Excel/` 目录）。

### Excel 行约定（Luban 标准 + 编辑器识别）

首列以 `##` 开头的行视为**元数据行**，不可增删；数据行在其下方。

| 标记行 | 含义 | 示例 |
|--------|------|------|
| `##var` | 字段名 | `id`、`name`、`count` |
| `##type` | 字段类型 | `int`、`string`、`bool` |
| `##` 或 `##comment` | 字段注释 | 中文说明；枚举可写 `选项1,选项2` 供下拉 |

**编辑器校验规则**（`ExcelSheetValidator`）：

- 按 `##type` 校验 int / float / bool 等基础类型。
- 自动检测 `id` 列：非空 + 唯一（主键重复报错）。
- 枚举/自定义类型：编辑器侧不强制拦截，以 Luban 打表结果为准。

**命名与输出映射**：

- 表名在 `__tables__.xlsx` 中定义；导出 JSON 文件名为**小写表名**（如 `tbitem.json`、`tbreward.json`）。
- `cfg.Tables` 构造时 loader 传入 `"tbitem"`、`"tbreward"`（无扩展名、全小写）。
- `ConfigDataManager.LoadTableJson` 加载 `{fileName}.json`，须与 Luban 输出一致。

### 当前已有表

| 表 | Excel 源 | JSON | C# |
|----|----------|------|-----|
| 物品表 | `Data/item.xlsx` | `tbitem.json` | `TbItem` / `Item` |
| 奖励表 | `Data/reward.xlsx` | `tbreward.json` | `TbReward` / `Reward` |
| 全局静态参数 | `Data/GlobalData.xlsx` | `tbglobaldata.json` | `TbGlobalData` / `GlobalDataEntry`，业务使用 `Game.Core.GlobalData` |

### GlobalData 静态配置

- 每项配置一行：`Key / Type / Value / Desc`。Key 为 PascalCase、无下划线，直接生成公开静态字段名。
- Type 支持 `int`、`long`、`float`、`bool`、`string`；Value 必须按文本填写，bool 使用 `true` / `false`，浮点数使用小数点。long 从文本直接解析为 Int64，不经过 double。
- 编辑器一键打表执行 `LubanGlobalDataCodegen`，生成 `Core/Config/GlobalData.g.cs`。生成器校验 Key、类型和值后才写文件；失败会使打表结果报告失败。
- `ConfigDataManager.Load` 完成表构造及静态字段赋值后才设置 IsLoaded、广播成功事件；配置释放时重置字段。
- 业务仅在 `ConfigDataManager.Instance.IsLoaded` 为 true 后读取，例如 `GlobalData.QualityDefaultTargetFps`。字段不是 const 或属性，不用于保存可变游戏状态。
- 只改 Value 可更新 Table 资源；新增 Key、改名或改类型需通过编辑器一键打表重新生成并编译代码。`gen.bat` / `gen.sh` 仅执行 Luban，不运行 Editor 后处理。
- 原画质全局表的 5 项配置已迁入 GlobalData，QualityTier 和 GpuProfile 保持独立。

### 新增配表 Checklist

1. 在 `Data/` 新建业务 Excel（含 `##var` / `##type` 元数据行）。
2. 在 `__tables__.xlsx` 注册表定义（输入文件、主键、分组 `c` 等）。
3. 若为新 Bean/Enum，同步更新 `__beans__.xlsx` / `__enums__.xlsx`。
4. 配表编辑器或 `gen.bat` 打表 → 确认代码/JSON/`.g.cs` 均已更新。
5. 确认 `Assets/GameRes/Table/` 下 JSON 可被 YooAsset **Table** 包收集。
6. Play Mode 验证 `ConfigDataManager.Load` 日志与 `ConfigLoadedEvent`。

---

## Luban 编辑器工具链

源码位于 `Assets/Scripts/Editor/Luban`。菜单根路径：**游戏框架/Luban**。

### 菜单项

| 菜单 | 类 | 说明 |
|------|-----|------|
| 配表编辑器 | `LubanEditorWindow` | 内嵌 Excel 查看/编辑 + 一键打表 |
| 一键打表 | `LubanEditorWindow` | 打开编辑器并立即打表 |
| 打开 Data 目录 | `LubanMenuCommands` | 打开 `Tables/Excel/Data` |
| 打开输出代码目录 | | 打开 `HotPatch/Tables` |
| 打开输出数据目录 | | 打开 `Assets/GameRes/Table` |
| 打开 Luban 下载页 | | Luban 发布页（需下载 `Luban.dll`） |

### 关键路径

| 文件 | 说明 |
|------|------|
| `LubanPathSettings.cs` | 统一路径：`TablesRoot`、`ConfigRoot`、`OutputCodeDir`、`OutputDataDir` |
| `LubanGenerateRunner.cs` | 异步调用 `dotnet Luban.dll` 打表 |
| `LubanConfigCodegen.cs` | 打表成功后根据 `Tables.cs` 生成 `ConfigDataManager.g.cs` |
| `LubanGlobalDataCodegen.cs` | 根据 `tbglobaldata.json` 生成 GlobalData 强类型静态字段、赋值和重置代码 |
| `LubanEditorWindow.cs` | 配表编辑器主窗口 |
| `Excel/ExcelWorkbookService.cs` | 轻量 xlsx 读写（无 ClosedXML 依赖） |
| `Excel/ExcelSheetModel.cs` | Sheet 模型（元数据行 / 数据行） |
| `Excel/ExcelGridDrawer.cs` | IMGUI 表格绘制与编辑 |
| `Excel/ExcelSheetValidator.cs` | 类型与主键校验 |
| `Excel/ExcelColumnEditHint.cs` | bool/枚举列下拉推断 |
| `Excel/ExcelEditHistory.cs` | Undo/Redo |
| `Excel/ExcelSheetSearcher.cs` | Ctrl+F 搜索 |

### 打表命令（编辑器与 gen.bat 一致）

```text
dotnet Tables/Tools/Luban/Luban.dll
  -t client
  -c cs-simple-json
  -d json
  --conf Tables/Excel/luban.conf
  -x outputCodeDir=Assets/Scripts/HotPatch/Tables
  -x outputDataDir=Assets/GameRes/Table
```

**打表成功后自动步骤**：

1. `LubanConfigCodegen.Generate()` → 更新 `ConfigDataManager.g.cs`
2. `AssetDatabase.Refresh`

**环境要求**：.NET SDK 8+，`dotnet` 在 PATH 中；`Tables/Tools/Luban/Luban.dll` 存在。

### 配表编辑器功能要点

| 功能 | 快捷键 / 操作 |
|------|---------------|
| 保存 | Ctrl+S |
| 撤销 / 重做 | Ctrl+Z / Ctrl+Y |
| 搜索 | Ctrl+F；F3 / Shift+F3 跳转 |
| 增行 / 删行 / 复制行 | 工具栏；Delete 删选中行 |
| 折叠元数据 | 工具栏「折叠元数据」 |
| 校验问题面板 | 逐条跳转问题单元格 |
| 打表日志 | 底部日志面板；点击可尝试跳转到出错行列 |
| 打开 Excel | 工具栏调用系统默认程序打开当前文件 |

**工作流建议**：编辑 → 保存 → 校验通过 → 一键打表 → Play Mode 验证。

---

## 运行时

### 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Config/ConfigDataManager.cs` | 加载逻辑、YooAsset 句柄管理、事件广播 |
| `Core/Config/ConfigDataManager.g.cs` | 表访问属性（自动生成，勿手改） |
| `HotPatch/Tables/Tables.cs` | Luban 导出的表聚合类（`cfg` 命名空间） |
| `HotPatch/Tables/Tb*.cs` | 各表运行时数据结构 |

### 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` 中 **L2 数据与平台**：
  `AddGameManager<ConfigDataManager>(GameManagerName.ConfigDataManager)`
- Init 顺序：在 EventManager（L0）之后 Init；`OnInit` 当前为空，实际加载由 `GameLoadCtrl` 驱动。
- 加载时机：`GameCenter.BuildLoadTasks` 将 `ConfigDataManager.Instance.Load` 作为启动队列首项（`"LoadConfig"`）。
- Release：`OnRelease` 清空 `_tables` 并 Release 全部 `AssetHandle`。

### 加载逻辑

```csharp
private const string TablePackageName = "Table";

private JSONNode LoadTableJson(string fileName)
{
    var package = YooAssets.GetPackage(TablePackageName);
    var handle = package.LoadAssetSync<TextAsset>($"{fileName}.json");
    // handle 缓存在 _assetHandles，Release 时统一释放
    return JSON.Parse(textAsset.text);
}
```

### 对外 API

```csharp
void Load(Action onComplete);   // 同步；已加载则直接回调
bool IsLoaded { get; }

TbItem TbItem { get; }          // .g.cs 生成，随 Tables.cs 增量扩展
TbReward TbReward { get; }
```

### 使用示例

```csharp
if (ConfigDataManager.Instance.IsLoaded)
{
    var item = ConfigDataManager.Instance.TbItem.Get(1001);
}

EventManager.Instance.RegisterEvent<ConfigLoadedEvent>(OnConfigLoaded);
EventManager.Instance.RegisterEvent(GameEventId.ConfigLoadComplete, OnConfigLoadComplete);
```

### 事件约定

| 通道 | 类型 | 说明 |
|------|------|------|
| 强类型 | `ConfigLoadedEvent` | `ItemTableCount` / `RewardTableCount` |
| 整型 | `GameEventId.ConfigLoadComplete` (1002) | L0/L1 系统层通知 |

---

## 已知注意点

- `Load` 为**同步**加载；异常会 `LogError` 但仍调用 `onComplete`（`_tables` 可能为 null，须检查 `IsLoaded`）。
- `ConfigDataManager.g.cs` 与 `HotPatch/Tables/` 均为生成物，**勿手动编辑**。
- 配表编辑器仅扫描 `Data/` **顶层** `.xlsx`；以 `~$` 开头的临时文件自动忽略。
- 打表前须保存 Excel；编辑器会在未保存/校验失败时提示。
- Table 包须在 Patch `ProcedureInitPackage` 中初始化完成后，`Load` 才能成功（见 [Patch.md](Patch.md)）。
- 加载完成时若尚无监听者，Development 下可能出现 EventManager 零订阅 WARN（预期行为）。

## 参考

- 热更新与 Table 包：[Patch.md](Patch.md)
- YooAsset Table 包构建：[YooAsset.md](YooAsset.md)
- 配表目录：[Tables/README.md](../../Tables/README.md)
- 事件系统：[EventManager.md](EventManager.md)
- 启动与 Manager 生命周期：[GameCore.md](GameCore.md)
