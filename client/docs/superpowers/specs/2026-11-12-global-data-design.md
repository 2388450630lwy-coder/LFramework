# GlobalData 静态配置设计规格

> 日期：2026-11-12
>
> 状态：已实现，独立编译与类型链路验证通过；待 Unity 集成验收
>
> 关联计划：[GlobalData 实现计划](../plans/2026-11-12-global-data.md)

## 1. 设计原因

### 1.1 背景与目标

增加逐行填写的 `GlobalData.xlsx`，用于配置 `int`、`long`、`float`、`bool`、`string` 全局静态数据。导表生成 `Game.Core.GlobalData` 静态类，每个配置项对应一个公开、强类型的静态字段。字段值在 ConfigDataManager 加载配表时赋入，业务通过 `GlobalData.字段名` 直接读取，不依赖实例表属性，也不在读取时转换字符串。

将现有 QualityGlobal 的 5 项业务配置迁入 GlobalData，同步切换 QualityManager，并移除旧全局表。保留 QualityTier、GpuProfile 和玩家已保存的画质偏好，不改变画质策略。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 业务入口 | `Game.Core.GlobalData` 静态类，配置项为 `public static` 字段 | 满足用户明确要求；不是实例表属性、静态属性或 const |
| Excel 组织 | 每项配置一行，列为 Key / Type / Value / Desc | 新增参数只需加行；便于描述和统一生成字段 |
| 字段定义与数据分离 | 生成字段和绑定代码；运行时从 Table 资源赋值 | 只修改值时无需重编 C#，保留现有资源更新方式 |
| 底层接入 | 继续使用 Luban、ConfigDataManager 和现有 Table 包 | 不建立新 Manager、资源句柄缓存或启动阶段 |
| 值的存储 | Excel Value 按文本填写，Luban 导出 string，加载时按 Type 解析一次 | 避免 Excel 数字单元格和现有 SimpleJSON 的 double 数字节点造成完整 Int64 精度损失 |
| 自动生成 | 沿用本地化的“Luban JSON → Editor 后处理 → .g.cs”模式 | 不手工维护字段清单，不手改 Luban 生成文件 |
| 画质迁移 | 转移原业务值，切换使用方，移除旧表及注册 | 避免新旧全局配置并存和来源不明确 |
| 生命周期 | 配置加载成功前完成赋值；配置释放时重置字段 | 对齐原配置可用时机，避免静态值跨生命周期残留 |

### 1.3 边界

| 本次负责 | 本次不负责 |
|----------|------------|
| 新增 GlobalData Excel、Luban 注册和输出 | 数组、集合、double、复杂对象或表达式 |
| 生成静态字段、赋值和重置代码 | 新配置管理框架、反射式通用容器 |
| 运行时一次性类型解析 | 每次读取时的类型转换、动态键读取 API |
| 迁移 QualityGlobal 的 5 项业务配置 | 合并 QualityTier 或 GpuProfile |
| 保持 PlayerPrefs 和画质初始化行为 | 修改玩家存档、画质策略或资源包布局 |
| 校验五种类型及 long 精度，核对生成结果 | 全局修改 SimpleJSON 或 Luban 模板 |

### 1.4 项目参考

- [设计模板](_template-design.md)
- [Luban 配置](../../../../Tables/Excel/luban.conf)
- [现有画质源表生成脚本](../../../../Tables/Excel/tools/generate_quality_tables.py)
- [ConfigDataManager](../../../Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.cs)
- [QualityManager](../../../Assets/Scripts/HotPatch/Core/Quality/QualityManager.cs)
- [LubanGenerateRunner](../../../Assets/Scripts/Editor/Luban/LubanGenerateRunner.cs)
- [表访问器生成器](../../../Assets/Scripts/Editor/Luban/LubanConfigCodegen.cs)
- [本地化后处理参照](../../../Assets/Scripts/Editor/Localization/LubanLocalizationCodegen.cs)
- [配置模块说明](../../../DevRecord/ConfigDataManager.md)
- [画质模块说明](../../../DevRecord/QualityManager.md)

## 2. 问答记录

### 2.1 工作流与设计方向

| 顺序 | 问题摘要 | 选项与用户选择 |
|------|----------|----------------|
| 1 | 是否使用 Superpowers | 完整流程 / 仅设计 / 直接实现；用户选择完整流程 |
| 2 | 复用 Luban 和既有加载流程、先支持五种类型、不迁移画质配置 | 认可 / 需要调整；用户选择需要调整，随后明确要求迁移现有画质配置 |
| 3 | 迁移 QualityGlobal，保留档位、显卡规则和玩家偏好 | 认可 / 继续调整；用户补充：GlobalData 就是 static 类，字段也是 static |

### 2.2 细节澄清与最终方案确认

| 顺序 | 问题摘要 | 选项与用户选择 |
|------|----------|----------------|
| 4 | 静态字段的值何时赋入 | 加载配表后赋值 / 导表时写入初始值；选择加载配表后赋值 |
| 5 | Excel 的配置组织方式 | 每个配置一行 / 每个配置一列；选择每个配置一行 |
| 6 | 确认逐行配置、静态字段、运行时赋值、五类类型和画质迁移命名 | 确认并编写规格 / 需要修改；选择确认并编写规格 |
| 7 | 审阅本设计规格并进入实现计划 | 通过并进入实现计划 / 需要修改；选择通过并进入实现计划 |
| 8 | 缺少后续 Superpowers 插件时的执行方式 | 按计划直接执行 / 暂停补齐插件；选择按计划直接执行 |

设计规格已获批准。用户已明确接受缺少插件的限制，授权依据仓库规范直接执行实现计划。

## 3. 设计规格

### 3.1 数据结构与生成链

数据流：

`GlobalData.xlsx → Luban → tbglobaldata.json + cfg.GlobalDataEntry / cfg.TbGlobalData → Editor 后处理 → Game.Core.GlobalData.g.cs`

运行时：

`ConfigDataManager.Load → 构造 cfg.Tables → GlobalData.Initialize → 发布配置加载成功与完成事件 → 既有画质初始化`

释放时：

`ConfigDataManager.OnRelease → GlobalData.Reset → 释放已有表资源`

#### Excel

路径为仓库根目录 `Tables/Excel/Data/GlobalData.xlsx`，即 client 工作目录的 `../Tables/Excel/Data/GlobalData.xlsx`。

| 字段 | Luban 类型 | 约定 |
|------|------------|------|
| Key | string | 主键，直接作为公开静态字段名；PascalCase、无下划线、合法 C# 标识符 |
| Type | string | 仅接受 `int`、`long`、`float`、`bool`、`string` |
| Value | string | 以文本存储；按 Type 解释，不能先转为 Excel 数值或 JSON 数字 |
| Desc | string | 中文用途说明 |

- 保留 Luban 的 `##var`、`##type`、`##group`、`##` 元信息结构。
- 字段说明行使用 `Key`、`类型`、`值`、`说明`，A 列保留 `##`。
- 全部业务字段按客户端组 `c` 导出。
- 标题区整行蓝底 `#5B9BD5`，包括行级样式；实际使用单元格字体为等线，数据区不刷蓝。
- Value 单元格既写入字符串，也设置文本格式；完整 long 必须从文本进入生成链。
- bool 值填写 `true` / `false`；浮点数使用点号作为小数分隔符；string 允许空字符串。

#### Luban 注册

在 `__tables__.xlsx` 注册 `TbGlobalData`，记录类型为 `GlobalDataEntry`，读取业务表 schema，`mode=map`，主键 `Key`。

使用 `GlobalDataEntry` 而非 `GlobalData` 作为 cfg 记录类型，避免与业务静态类混淆。不新增 enum 或 bean 定义表记录。

#### Editor 后处理

增加 `LubanGlobalDataCodegen`，读取实际导出的 `tbglobaldata.json`，在编辑器现有一键打表流程中生成 `GlobalData.g.cs`。

- 校验根数据结构、Key 唯一性、字段标识符、五种 Type 和对应 Value 的格式、值域。
- Key 不得与静态类名及生成的生命周期方法冲突；不悄悄重命名 Key。
- 生成内容按 Key 稳定排序，不把 Value 生成为 C# 初始化字面量。
- 校验通过后再写入文件；失败时不覆盖已有生成文件，并让本次打表结果报告失败。
- 继续通过已有 `LubanConfigCodegen` 从 Tables.cs 生成管理器表访问属性，不手改该产物。
- 生成工具和客户端分别在各自的外部数据入口校验一次；不在业务读取路径追加校验。

现有 `gen.bat` / `gen.sh` 只执行 Luban，本次不将其扩展为新的工具链。新增字段或改名、改类型后，应走编辑器一键打表完成后处理；只更改值仍沿现有数据导出流程。验证时必须实际执行 C# 后处理生成器，不能手写一份等价产物代替执行。

### 3.2 文件布局与职责

| 路径，相对 client | 职责 / 改动 |
|------------------|-------------|
| `../Tables/Excel/Data/GlobalData.xlsx` | 新配置源表，初始承载迁移的 5 项配置 |
| `../Tables/Excel/Data/__tables__.xlsx` | 新增 GlobalData 注册，移除旧 QualityGlobal 注册，保留其他记录和样式 |
| `../Tables/Excel/tools/generate_quality_tables.py` | 不再生成或注册旧全局表；仍负责档位和显卡表，不覆盖 GlobalData |
| `Assets/Scripts/Editor/Luban/LubanGlobalDataCodegen.cs` | 新的静态字段与绑定代码生成器，无窗口 UI 改动 |
| `Assets/Scripts/Editor/Luban/LubanGenerateRunner.cs` | 接入新后处理，报告其失败 |
| `Assets/Scripts/HotPatch/Core/Config/GlobalData.cs` | 静态 partial 类，提供内部解析辅助逻辑 |
| `Assets/Scripts/HotPatch/Core/Config/GlobalData.g.cs` | 生成的公开静态字段、Initialize、Reset |
| `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.cs` | 接入初始化及释放重置，沿用现有资源和事件机制 |
| `Assets/Scripts/HotPatch/Core/Quality/QualityManager.cs` | 改用 GlobalData 静态字段，保持业务策略 |
| `Assets/Scripts/HotPatch/Tables/` | 按源表重新生成记录、表和聚合类型 |
| `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.g.cs` | 执行已有生成器刷新访问器 |
| `Assets/GameRes/Table/tbglobaldata.json` | 由 Luban 生成的配置值 |
| `DevRecord/QualityManager.md`、`DevRecord/ConfigDataManager.md` | 仅同步与本功能直接相关的模块说明，不额外创建每日记录 |

迁移完成后移除旧源表 `QualityGlobal.xlsx`、旧输出 `QualityGlobal.cs` / `TbQualityGlobal.cs` / `tbqualityglobal.json` 及对应 Unity meta。先检查具体目标和当前内容，仅移除已被本功能替代的文件，不删除其他生成内容。

### 3.3 对外 API 与字段语义

业务入口是 `Game.Core.GlobalData`。配置字段均为 `public static`，不是 const、readonly 或属性。业务约定只读取配置，不在运行中将其作为可变游戏状态使用。

| 字段 | C# 类型 | 原字段 | 初始迁移值 |
|------|---------|--------|------------|
| IsQualityAutoEnabledByDefault | bool | AutoQualityDefault | true |
| QualityDefaultTargetFps | int | DefaultTargetFps | 60 |
| QualityMobileMaxTier | int | MobileMaxTier | 4 |
| IsQualityGpuWhitelistEnabled | bool | EnableGpuWhitelist | true |
| ShouldApplyExpensiveQualityChanges | bool | ApplyExpensiveChanges | true |

旧表的 Id 是单例记录标识，不迁移为业务参数。实施时重新核对源表当前值；若用户在规格编写期间更新了数据，保留其最新值，不用表中的初始快照覆盖。

生成的内部生命周期入口为 `Initialize(cfg.TbGlobalData table)` 和 `Reset()`，由 ConfigDataManager 调用，不提供额外的全局 Manager 或第二个 IsLoaded 状态。

- 初始化时使用 Key 查找对应记录，检查其 Type 与已编译字段一致，按目标类型解析 Value。
- 数值采用固定文化规则，long 使用 Int64 解析而非经过 double；bool 解析 `true` / `false`。
- 初始化先完成全部配置解析，再统一提交到静态字段，避免中途失败留下部分新值。
- 重置时数值为 0、bool 为 false、string 为 `string.Empty`。
- 静态字段无法拦截加载前访问；调用方必须在 `ConfigDataManager.IsLoaded` 为 true 后读取。未加载或已释放时，字段只是上述默认值，不代表有效配置。

### 3.4 生命周期与错误处理

- 仍由现有配置启动任务触发加载；配置加载在画质初始化之前，无需新增 GameContext 注册或调整启动顺序。
- 使用局部 Tables 构造并完成 GlobalData 初始化后，再发布到 ConfigDataManager 的 `_tables`，保证 IsLoaded 表示静态配置也已经可用。
- 初始化完成后才发出已有配置成功事件；不扩展事件字段，也不增加第二套完成事件。
- 缺少必要 Key、Type 与代码不符或值无法解析时，进入现有配置加载失败路径，日志包含 Key、Type 和失败原因；不静默回退为 0 或 false。
- 保持现有失败也调用启动完成回调的语义；不借本功能重构启动队列或其他错误处理。
- 已加载状态的重复 Load 沿用现有行为，不自动重载。释放时清理 GlobalData，重新初始化后重新读取配置。

### 3.5 画质迁移与数据更新边界

QualityManager 原 ApplyGlobalConfig 对 5 项配置的赋值关系保持不变，仅更换数据来源：

- GPU 白名单、高开销画质变更、移动端最高档从对应静态字段读取。
- 默认帧率仍只在玩家没有保存目标帧率且配置值大于 0 时应用。
- 首启自动分档开关仍只在玩家没有保存该偏好时应用。
- 不更改 PlayerPrefs 的键、保存格式和已保存的值。
- 不更改档位读取、显卡匹配及实际画质应用流程。

只修改 Value 不改变生成的字段 API，可随兼容的 Table 数据更新。新增 Key、改 Key、改 Type 会改变静态字段契约，必须重新打表并更新 C# 程序集。GlobalData 不是运行时增删字段或监听资源变化的系统。

### 3.6 范围外与扩展边界

本次只实现五种基础类型，不预建集合、复杂对象、反射绑定、配置分组框架、运行时写回或编辑器新窗口。后续若新增类型，需要同时扩展生成校验、运行时解析和真实链路测试，不影响现有直接读字段的 API。

保留工作区现有 Excel 命名、样式、本地化及错误码相关修改。重新生成时，已有变动可能自然出现在派生产物中，应核对来源，不将其误报为本功能新增内容，不回滚用户已有修改。

### 3.7 验收标准

- [x] GlobalData.xlsx 每配置一行，字段、字体、中文说明、蓝色整行标题和 Value 文本存储符合项目规范。
- [x] 通过实际 Luban 和 Editor 后处理生成代码及数据，无手改生成产物；重复生成结果稳定。
- [x] 生成的 GlobalData 是静态类，配置项是正确类型的公开静态字段；无编译进代码的配置值。
- [x] 使用真实生成器、生成类型和实际初始化方法验证 int、long、float、bool、string；额外类型样例只放验证夹具，不加入正式业务配置。
- [x] long 至少验证 `9007199254740993`、Int64 最大值和最小值，经 Excel 文本、导出 JSON 到 C# 静态字段全链路保持精确。
- [x] 覆盖 float 小数、false、空字符串，以及非法 Type、无效 Key、重复 Key、缺少必要项、类型或值不匹配时的失败结果。
- [ ] 配置完成事件发生时字段已正确赋值；加载失败不发布成功状态，释放后重置，重新加载可重新赋值。
- [ ] 5 项画质配置迁移值正确；无玩家偏好时使用配置，有偏好时维持原有覆盖行为。
- [x] QualityManager 不再依赖 TbQualityGlobal；旧表注册、源文件、旧生成资产和生成脚本引用已清理；档位和显卡表保持不变。
- [x] 对真实 Runtime 和 Editor 代码进行相关编译或 Unity 验证；新增文件未被当前 csproj 收录时，不将旧工程的构建成功当作验证通过。
- [ ] 对本任务改动运行 `git diff --check`，检查 diff，保留无关用户修改；不提交或推送。

### 3.8 本次实际验证记录

- 实际执行 `Tables/Excel/gen.sh` 及 C# GlobalData / ConfigDataManager 后处理生成器，成功生成正式输出；重复执行后全部代码与数据输出逐字节一致。
- 使用独立 Excel 夹具走真实 Luban、真实生成字段和真实 Initialize：验证九项值，包含五种类型、Int32 边界、`9007199254740993`、Int64 两端、固定文化浮点、false、中文和空字符串。
- 生成器十项非法输入与不覆盖旧输出的检查通过；运行时缺项、重复项、类型不匹配、越界、解析失败不部分提交、值更新、Reset 和重新初始化检查通过。
- 正式 cfg.Tables 从当前全部 JSON 构造成功，五项画质迁移值与重置结果通过真实运行时代码验证。
- 在临时验证工程中使用 Unity 工程的实际引用和源文件，并补齐过期 csproj 缺少的新增项，Runtime 和 Editor 均编译成功：0 warnings / 0 errors；未改写 Unity 生成工程文件。
- 与操作前备份比较，其他表代码和 JSON 内容未变；定义表其他注册的值、字体、单元格填充和标题行填充保持一致。访问器新增 TbErrorCode 是同步用户已有源表，不是本功能新增业务表。
- 手写源码、生成的 GlobalData.g.cs、直接修改的模块说明格式检查通过。Luban 原生生成的 GlobalDataEntry.cs / TbGlobalData.cs 带有既有模板的尾随空白和结尾空行，`git diff --no-index --check` 对这两个文件报告失败；未手工修改产物或扩大修改全局模板。
- Unity 已导入新资产、生成 meta 并刷新工程文件；提交前实际执行 `dotnet build Assembly-CSharp-Editor.csproj --verbosity quiet`，编译通过，0 warnings / 0 errors。真实 Table 包启动、玩家偏好场景和 Play Mode 验收仍待在 Unity 内完成。
- 旧 QualityGlobal 注册和运行时依赖已移除，旧 C# / JSON 由 Luban 自动清理；用户进一步明确授权后，旧 Excel 及三个旧 meta 已删除。
- 操作前源表和生成物备份保留在系统临时目录 `global-data-hkgqngqa`。未提交或推送。
