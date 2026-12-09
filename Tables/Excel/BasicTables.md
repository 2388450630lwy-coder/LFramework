# 基础业务配表

Excel 源表位于 `Data/`，生成代码和 JSON 通过 Luban 维护。字段、文件、枚举和 Bean 使用大驼峰；Luban 保留标记不改名。表头采用等线字体和整行蓝色填充。

## 表与数据

| 表 | 用途 | 示例 |
| --- | --- | --- |
| Item | 物品静态定义 | 1001 金币、1002 钻石、2001 默认头像、2002 默认头像框、3001 经验药水、4001 木材、5001 旧钥匙 |
| Reward | 固定奖励组 | 1001 金币包、1002 钻石包、1003 经验药水、1004 材料与金币、1005 新玩家初始物品 |
| Task | 任务定义、前置条件、奖励和重置类型 | 主线、支线、每日、每周、活动 |
| TaskObjective | 一个任务下的多个目标 | 累计获得、累计消耗、登录、完成任务 |
| Activity | 固定时间段活动 | 1001 收集庆典，默认不启用 |
| ActivityTask | 活动与任务的关联 | 1001 关联任务 5001、5002 |

Avatar、AvatarFrame 各自从 1001 开始，字段为 Id、Comment、Icon。Comment 不导出，Icon 仅客户端导出，Icon 填写完整的图集精灵路径，格式为图集名/精灵名。Item 统一使用 int 字段 RelationId：Avatar=5 关联 Avatar.Id，AvatarFrame=6 关联 AvatarFrame.Id，两类 MaxStack 限制待使用券的数量；当前其他物品没有关联记录，填0。关联表由 ItemType 决定，由业务校验检查对应记录，不生成分类型的关联字段。

整数记录 ID 按每张表内的种类划分千位段，段内从 1001、2001 等顺序分配，不使用整千号，跨表允许重复。Item：货币1001起、头像与头像框共享2001起、消耗品3001起、材料4001起、任务物品5001起。Task：Main1001、Side2001、Daily3001、Weekly4001、Activity5001起；TaskObjective：Login1001、GainItem2001、ConsumeItem3001、CompleteTask4001起。Activity、ActivityTask、Reward 各自1001起。GpuProfile 按 Adreno/Mali/Apple/NVIDIA/AMD/Intel 分别从1001至6001起。

QualityTier.Id 为1001–1006，独立 Tier 保留0–5，UnityQualityIndex 不变。枚举、数量、排序、引擎索引及字符串 Key 不套用记录 ID 规则。修改已投入使用的 ID，必须同步跨表引用、运行时代码及存量玩家数据；本轮玩家物品字段为新增，无旧持有 ID 需要迁移。

GlobalData 的五个 int 文本配置为 DefaultPlayerRewardId=1005、DefaultPlayerAvatarId=1001、DefaultPlayerAvatarFrameId=1001、CoinItemId=1001、DiamondItemId=1002。Reward1005 为 `1001,100;1002,10;2001,1;2002,1`。服务器仅创建新账号时复制这些物品并装备默认外观，旧账号不补发。

Localization 仅客户端导出，使用字符串 `Key` 作为主键，不含 `Id` 列。Item、Task、Activity 使用 `NameKey` / `DescKey`，ErrorCode 使用 `LocalizationKey`（空表示待配置）；`LocalizationKey.g.cs` 导出字符串 Key 常量。修改 Key 时需同步更新这些引用。

## 填写规则

- 所有带 `Id` 的业务表按 `Id` 升序整行排列，保留原 ID、业务排序值和引用；GlobalData、Localization 等字符串 Key 表不套用此规则。
- 业务表的 `Comment` 列紧跟 `Id`，用于填写描述或注释，示例数据已逐行填写；无业务含义，分组为 `e`，不参与客户端和服务端导出。
- `Reward.Items`：`物品编号,数量;物品编号,数量`，使用英文逗号和分号，例如 `4001,5;1001,50`。
- `Item.DurationSeconds` 为每张外观券使用时增加的有效秒数，`0` 表示永久。限时权益从当前时间和已有到期时间中的较晚者起算。默认外观及其他物品填 `0`。
- `Item.AcquireAction` 定义获得时的处理方式。`AutoUse` 立即使用，`InstantConsume` 直接折算为货币、经验等，`StoreToBag` 存入背包，`Vanish` 获得后消失且无效果。
- `Item.ItemPermission` 仅在 `AcquireAction` 为 `StoreToBag` 时生效。`UsableSell` 可使用且可出售，`UsableNonSell` 可使用且不可出售，`Unusable` 不可使用且不可出售。其他获得行为填 `Unusable` 作为占位。
- `Item.AcquireJumpIds` 按显示顺序填写 `Jump.Id`，用英文竖线分隔，例如 `1002|1005`。留空时隐藏获取途径。
- `Jump.AcquirePathKey` 配置获取途径名称的本地化 Key，供引用这条跳转的物品共享。
- `Task.PreTaskIds`：使用英文竖线分隔，例如 `2001|2002`；空白表示无前置任务，多项表示全部完成。
- 一个任务可以有多条 `TaskObjective`，按全部目标完成设计。`TaskObjective.TaskId` 是归属关系，不在任务表重复维护目标列表。
- `GainItem` 表示累计获得，`ConsumeItem` 表示累计消耗；不代表当前持有数量。
- `Login` 的 `TargetId` 填 0；获得或消耗物品填物品 ID；完成任务填任务 ID，不能指向自己。
- `ResetType` 描述进度重置周期：None=不重置、Daily=每日、Weekly=每周。重置执行时刻由后续服务器业务定义。
- `Activity.StartTime`、`EndTime` 使用 UTC Unix 秒，生效区间为 `[StartTime, EndTime)`。示例窗口为 2026-11-15 00:00 UTC 至 2026-11-22 00:00 UTC，示例活动保持禁用。
- 同一活动与同一任务只绑定一次。玩家活动任务进度应按活动实例与任务 ID 隔离，不能写回静态配表。
- 表中 ID、枚举数值是配置协议，已投入使用的 ID 和枚举值不能随意重排。

## 导出与校验

`ErrorCode.xlsx` 的 `Name` 和 `Id` 在命令行和 Unity 一键打表时导出为双端 `cfg.ErrorCodes` 常量。`Desc` 和 `LocalizationKey` 随 JSON 导出，供客户端展示错误提示。

完整编辑器流程：`游戏框架/Luban/一键打表`。它执行 Luban 严格校验、基础业务校验，并生成 ConfigDataManager、GlobalData 和 LocalizationKey 访问代码。

校验通过后，编辑器和命令行同步业务表的 Excel 下拉框。枚举选项读取 `__enums__.xlsx`，布尔选项使用 `FALSE` 和 `TRUE`。保存枚举表后照常打表即可更新。同步仅在选项或规则变化时写回工作簿。

命令行流程：Windows 执行 `gen.bat`，其他环境执行 `gen.sh`。脚本导出客户端 cs-simple-json C# 与 JSON，以及服务端 cs-dotnet-json C# 与 JSON（Server/Entity/Generate/Tables、Server/Config/Tables），并调用 `dotnet run --file tools/ValidateBasicTables.cs -- <JSON目录>` 执行业务校验；需要仓库 `global.json` 指定的 .NET 10 SDK。命令行不会执行 Unity 编辑器后处理，新增表或本地化常量后应再执行编辑器一键打表。

Luban 负责主键唯一、枚举、跨表引用、堆叠上限及奖励/目标数量的范围校验。业务校验补充物品分类 ID 分段、外观引用及类型、初始奖励与默认装备/货币关系、奖励非空、任务至少一个目标、目标类型与目标编号匹配、前置任务无环、活动时间顺序和绑定去重。

业务规则字段使用 `c,s` 分组，展示字段使用 `c`。`luban.conf` 已有 server target，可导出相同的业务规则；服务端启动时加载生成 JSON，默认数据错误会阻止启动。

回归检查执行 `python Tables/Excel/tools/test_basic_tables.py`（仓库根目录）。测试使用临时副本验证正常导出、业务错误，以及 Luban 对缺失引用、零奖励数量、重复主键的拦截，不修改正式源表。

## 读取示例

```csharp
var binding = ConfigDataManager.Instance.TbActivityTask.Get(1002);
var task = binding.TaskId_Ref;
var reward = task.RewardId_Ref;
var item = reward.Items[0].ItemId_Ref;
string name = LocalizationManager.Instance.Get(item.NameKey);
```

业务在 `ConfigDataManager.IsLoaded` 后读取。任务接取、进度累计、发奖、每日重置和活动参与状态由后续 Model 与服务器实现。
