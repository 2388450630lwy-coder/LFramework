# GlobalData 实现计划

> 日期：2026-11-12
>
> 状态：已执行，独立编译与类型链路验证通过；待 Unity 集成验收
>
> 设计规格：[GlobalData 静态配置设计规格](../specs/2026-11-12-global-data-design.md)

## 执行约束

- 当前会话没有挂载 writing-plans、executing-plans、verification-before-completion 插件，且未找到本机 writing-plans 技能文件。本计划依据项目共享 Superpowers 规范手工编写，不宣称调用过这些插件；用户已确认接受按项目规范直接执行。
- 先遵循 minimal-code-changes、两份适用的 C# 风格、excel-table-style 和 xlsx 规范；修改 DevRecord 时遵循对应 skill。
- 不修改 EditorWindow 或新增 UI，不引入新 Manager、反射容器、Luban 模板或 JSON 库改造。
- 保留现有工作区的 Excel 重命名、定义表、本地化、错误码和生成物变更，不恢复文件到 HEAD。
- 只从源表和生成器修改生成行为，不手工修补生成文件；不提交、不推送。

## 当前环境与验证条件

- 已确认本机提供 .NET SDK 10.0.100、Python 3.14.0，Luban 工具文件位于 `../Tables/Tools/Luban/`。
- 默认 Python 环境未安装 openpyxl；实施时先检查已有可用环境，必要时在临时隔离环境使用仓库 Excel 脚本已采用的 openpyxl，不修改项目依赖。
- 本机存在运行中的 Unity Editor 进程；尚未确认其对应项目，不退出用户的编辑器，也不对已打开项目强行启动第二个 batchmode 实例。
- 当前生成的 csproj 使用显式源文件列表。新增代码必须被工程实际收录后，相关构建结果才可作为编译验收。
- 需要实际执行 Editor C# 后处理；若 Unity 执行通道不可用，采用临时 .NET 验证入口调用真实生成器，仅隔离 Unity 日志和路径等外部宿主依赖，不复制生成或解析逻辑。无法完成的 Unity 集成验证明确列为待验证。

## 任务 1：确认输入与迁移基线

### 操作

1. 刷新 `git status --short`，核对现有用户改动。
2. 重新只读检查 `QualityGlobal.xlsx`、`__tables__.xlsx`，记录最新 5 项业务值和旧注册。
3. 检查将被替换或删除的源文件、旧生成文件和 meta，确认没有新增的使用方。
4. 读取 QualityManager 的配置应用段，记录原 PlayerPrefs 优先规则；保持其余画质代码不动。

### 验收

- 迁移以当前工作区源表为准，不用历史值覆盖用户更新。
- 清理目标仅限已被 GlobalData 替代的旧全局表。

## 任务 2：实现静态配置运行时与生成器源头

### 文件

- 新增 `Assets/Scripts/HotPatch/Core/Config/GlobalData.cs`。
- 新增 `Assets/Scripts/Editor/Luban/LubanGlobalDataCodegen.cs`。
- 修改 `Assets/Scripts/Editor/Luban/LubanGenerateRunner.cs`。

### 操作

1. 实现静态 partial 类中的类型解析辅助逻辑：严格匹配 Type，使用固定文化规则解析 int、long、float、bool，原样保留 string。
2. 实现实际 JSON 驱动的生成器，校验 Key、Type、Value 后生成 `GlobalData.g.cs`。
3. 生成公开强类型静态字段、内部 Initialize、Reset；生成代码不包含业务配置值字面量。
4. Initialize 先读取、解析到局部值，再统一赋给字段；Reset 清空为规格约定的默认值。
5. 将新生成器接入已有导表后处理；新后处理失败时返回失败结果，不顺带重构其他后处理。

### 验收

- 不依赖反射、不增加实例或第二套缓存。
- 生成顺序稳定，非法输入不会覆盖已有生成文件。
- 失败信息包含可定位的 Key 和类型上下文。

## 任务 3：迁移源表并执行实际生成

### 文件

- 新增 `../Tables/Excel/Data/GlobalData.xlsx`。
- 修改 `../Tables/Excel/Data/__tables__.xlsx`。
- 修改 `../Tables/Excel/tools/generate_quality_tables.py`。
- 移除旧 `QualityGlobal.xlsx` 及被替代的生成资产。

### 操作

1. 创建 Key / Type / Value / Desc 四列逐行配置表，将最新 5 项画质业务值迁入已批准的字段名。
2. Value 写入文本，落实等线、中文描述、蓝色整行标题，不创建整行空白单元格。
3. 追加 TbGlobalData / GlobalDataEntry 的 Key-map 注册，仅移除旧 TbQualityGlobal 注册，保留定义表其他内容和样式。
4. 修改画质源表脚本，使其不再生成或注册 QualityGlobal，不让它接管或覆盖 GlobalData。
5. 执行现有 Luban 命令生成表代码和 JSON，再执行真实 GlobalData 生成器与已有 ConfigDataManager 访问器生成器。
6. 检查具体文件后清理旧 QualityGlobal.cs、TbQualityGlobal.cs、tbqualityglobal.json 及对应 meta；处理新 Unity 资产的 meta。

### 验收

- 导出的 Value 是字符串，long 不经过 JSON 数字节点。
- 生成 Tables 和管理器访问器包含 TbGlobalData、不再包含 TbQualityGlobal。
- 真实后处理生成 GlobalData.g.cs，重复生成稳定。
- 保存后重新读取 Excel，核对内容、格式、数据类型及其他注册记录未丢失。

## 任务 4：接入加载与画质读取

### 文件

- 修改 `Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.cs`。
- 修改 `Assets/Scripts/HotPatch/Core/Quality/QualityManager.cs`。

### 操作

1. ConfigDataManager 使用局部 Tables 完成构造和 GlobalData.Initialize 后，再将其赋给 `_tables`。
2. 保持现有配置加载成功事件、启动回调和资源释放方式；OnRelease 增加静态字段 Reset。
3. QualityManager 的全局配置应用段改为读取静态字段，删除旧 TbQualityGlobal 参数依赖。
4. 不改变玩家偏好的键、默认值应用条件、档位读取和显卡匹配逻辑。

### 验收

- IsLoaded 为 true 及成功事件发出时，静态字段已完整填充。
- 无配置偏好时使用迁入值；已有 PlayerPrefs 偏好仍按原逻辑覆盖。
- 源码中不再有旧表的运行时依赖。

## 任务 5：真实链路验证

### 类型和生成验证

1. 在临时验证目录准备五种类型的源表夹具，调用真实 Luban、真实生成器和真实运行时 Initialize，不向正式配置填入示例参数。
2. 检查 int 正负值、long 的 `9007199254740993`、Int64 最大/最小值、float 小数、bool false 和空字符串。
3. 检查非法 Type、非法/重复 Key、缺少必要项、Type 不匹配和越界/不可解析值的失败结果。
4. 检查生成失败不会覆盖已有文件、Initialize 失败不会提交部分字段、Reset 后恢复默认值以及再次初始化可更新值。
5. 测试完成后还原正式输入与正式生成结果，不遗留验证夹具字段。

### 工程与集成验证

1. 确认实际项目的 Unity 状态和项目文件收录情况。
2. 在条件允许时通过 Unity 完成真实导入和编译；工程文件刷新后，运行最小相关 Runtime / Editor 构建。
3. 检查配置加载到画质初始化的实际顺序、画质读取及偏好覆盖；无法自动验证的项目明确留给 Unity 验收，不伪称运行通过。
4. 搜索旧表引用；允许历史设计文档保留历史名称，不修改无关历史记录。
5. 重新查看全部差异，核对派生产物的变更来源，运行 `git diff --check`；新增未跟踪文本也单独进行空白检查。

### 验收

- 只报告实际执行过的生成、测试和构建结果。
- 区分独立逻辑验证通过与 Unity 完整集成验证通过。
- 不将 csproj 尚未收录新文件时的构建成功当作验收依据。

## 任务 6：同步说明与交付

1. 按 dev-record 规范，仅更新 ConfigDataManager 和 QualityManager 模块说明中直接受影响的入口、表结构与使用约定，不新增每日记录。
2. 在设计规格与本计划中记录真实实施和验证状态，不提前标记已完成。
3. 交付说明：静态字段使用方式、五类类型、迁移内容、加字段与只改值的更新区别，以及尚未完成的实际验证。
4. 不执行 git commit 或 push。

## 完成判定

以设计规格 §3.7 为准。任何生成、构建或 Unity 集成阻碍都需如实列出；未完成的验证不得勾选为通过。

## 执行结果

- 任务 1–4 已实施：当前值迁入逐行 GlobalData，生成静态字段并接入配置生命周期、画质读取；用户明确授权后完成旧文件清理。
- 任务 5 的独立验证已通过：正式与夹具的真实导表、C# 后处理、五类类型和 Int64 精度、失败路径、重置与重新初始化、重复生成稳定性，以及使用实际 Unity 引用的临时 Runtime / Editor 工程编译（均 0 warnings / 0 errors）。
- Unity 已完成新资产导入、meta 生成和工程刷新；提交前实际编译 `Assembly-CSharp-Editor.csproj` 通过（0 warnings / 0 errors）。Table 包启动、PlayerPrefs 场景及 Play Mode 验收尚未运行。
- 手写源码和模块文档格式检查通过；两个新增 Luban 表文件的既有模板尾随空白使完整 `diff --check` 未完全通过，未手改生成文件或扩大修改模板。
- 任务 6 已同步两份模块说明和规格验证记录；未新建每日记录，未提交或推送。
