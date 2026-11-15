# 基础业务配表

Excel 源表位于 `Data/`，生成代码和 JSON 通过 Luban 维护。字段、文件、枚举和 Bean 使用大驼峰；Luban 保留标记不改名。表头采用等线字体和整行蓝色填充。

## 表与数据

| 表 | 用途 | 示例 |
| --- | --- | --- |
| Item | 物品静态定义 | 1001 木材、1002 金币、1003 钻石、1004 经验药水、1005 旧钥匙 |
| Reward | 固定奖励组 | 1001 金币包、1002 钻石包、1003 经验药水、1004 材料与金币 |
| Task | 任务定义、前置条件、奖励和重置类型 | 主线、支线、每日、每周、活动 |
| TaskObjective | 一个任务下的多个目标 | 累计获得、累计消耗、登录、完成任务 |
| Activity | 固定时间段活动 | 4001 收集庆典，默认不启用 |
| ActivityTask | 活动与任务的关联 | 4001 关联任务 2004、2005 |

已有物品 1001、1002 和奖励 1001、1002、1003 的 ID 保留。旧物品是无业务引用的示例数据，本次分别定义为木材、金币；旧 `Count` 不再作为物品定义字段。玩家持有数量属于玩家数据，`MaxStack` 只表示堆叠上限。

物品和任务的 `NameId`、`DescId`，以及活动的名称和说明，引用 `Localization.xlsx`。本次新增本地化 ID 10001～10024，覆盖简体中文、繁体中文、英文和韩文。`Icon`、`Banner` 是可空的资源标识，示例暂未配置美术资源。

## 填写规则

- 六张业务表的 `Comment` 列紧跟 `Id`，用于填写描述或注释，示例数据已逐行填写；无业务含义，分组为 `e`，不参与客户端和服务端导出。
- `Reward.Items`：`物品编号,数量;物品编号,数量`，使用英文逗号和分号，例如 `1001,5;1002,50`。
- `Task.PreTaskIds`：使用英文竖线分隔，例如 `2001|2002`；空白表示无前置任务，多项表示全部完成。
- 一个任务可以有多条 `TaskObjective`，按全部目标完成设计。`TaskObjective.TaskId` 是归属关系，不在任务表重复维护目标列表。
- `GainItem` 表示累计获得，`ConsumeItem` 表示累计消耗；不代表当前持有数量。
- `Login` 的 `TargetId` 填 0；获得或消耗物品填物品 ID；完成任务填任务 ID，不能指向自己。
- `ResetType` 描述进度重置周期：None=不重置、Daily=每日、Weekly=每周。重置执行时刻由后续服务器业务定义。
- `Activity.StartTime`、`EndTime` 使用 UTC Unix 秒，生效区间为 `[StartTime, EndTime)`。示例窗口为 2026-11-15 00:00 UTC 至 2026-11-22 00:00 UTC，示例活动保持禁用。
- 同一活动与同一任务只绑定一次。玩家活动任务进度应按活动实例与任务 ID 隔离，不能写回静态配表。
- 表中 ID、枚举数值是配置协议，已投入使用的 ID 和枚举值不能随意重排。

## 导出与校验

完整编辑器流程：`游戏框架/Luban/一键打表`。它执行 Luban 严格校验、基础业务校验，并生成 ConfigDataManager、GlobalData 和 LocalizationKey 访问代码。

命令行流程：Windows 执行 `gen.bat`，其他环境执行 `gen.sh`。脚本导出客户端 C# 与 JSON，并调用 `dotnet run --file tools/ValidateBasicTables.cs -- <JSON目录>` 执行业务校验；需要仓库 `global.json` 指定的 .NET 10 SDK。命令行不会执行 Unity 编辑器后处理，新增表或本地化常量后应再执行编辑器一键打表。

Luban 负责主键唯一、枚举、跨表引用、堆叠上限及奖励/目标数量的范围校验。业务校验补充奖励非空、任务至少一个目标、目标类型与目标编号匹配、前置任务无环、活动时间顺序和绑定去重。

业务规则字段使用 `c,s` 分组，展示字段使用 `c`。`luban.conf` 已有 server target，可导出相同的业务规则；本轮运行时接入仍使用现有客户端配置管理器。

回归检查执行 `python Tables/Excel/tools/test_basic_tables.py`（仓库根目录）。测试使用临时副本验证正常导出、业务错误，以及 Luban 对缺失引用、零奖励数量、重复主键的拦截，不修改正式源表。

## 读取示例

```csharp
var binding = ConfigDataManager.Instance.TbActivityTask.Get(5002);
var task = binding.TaskId_Ref;
var reward = task.RewardId_Ref;
var item = reward.Items[0].ItemId_Ref;
string name = LocalizationManager.Instance.Get(item.NameId);
```

业务在 `ConfigDataManager.IsLoaded` 后读取。任务接取、进度累计、发奖、每日重置和活动参与状态由后续 Model 与服务器实现。
