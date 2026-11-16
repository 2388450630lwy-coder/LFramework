# 玩家物品与基础外观数据 Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans or superpowers:subagent-driven-development to implement task by task. Track completion below. Do not commit unless the user explicitly asks.

**Goal:** 将头像、头像框和初始货币接入配表、服务器新账号存档、登录同步与大厅显示。

**Architecture:** Excel 是唯一静态数据源，Luban 输出两端数据与代码；GlobalData 指向初始 Reward 和默认外观。服务器在插入新账号时复制初始物品，PlayerProfile 返回快照，PlayerModel 复制基础资料和装备，ItemModel 复制持有物品，分别通知大厅刷新。

**Tech Stack:** Unity 6 C#、Luban、Fantasy/LightProto、.NET 10、MongoDB、openpyxl。

## Global Constraints

- 仅新玩家获得默认物品，旧账号不补发。
- 新玩家初始金币 100、钻石 10，默认头像和默认头像框各 1 个并装备。
- 头像与头像框共用物品 ID 2001–2999，但保留独立 ItemType。
- 保留已有 ItemType 枚举值、画质档位和引擎索引的业务含义。
- 保留工作区已有修改；不提交；生成文件修改源头后运行真实生成器。
- 新的 Service 调用仅来自 Model；GUI 只绑定与展示。

## Task 1: 配表、编号、两端导出和校验

**Files:** `Tables/Excel/Data/*.xlsx`、`Tables/Excel/gen.bat`、`gen.sh`、`tools/ValidateBasicTables.cs`、`tools/test_basic_tables.py`、`tools/generate_quality_tables.py`、`client/.agents/skills/excel-table-style/SKILL.md`、`Tables/Excel/BasicTables.md`、客户端及服务端 Luban 生成输出、本地化 prefab 引用。

**Produces:** cfg.Item 使用统一 int RelationId 按物品类型关联；ItemType.Avatar=5、AvatarFrame=6；TbAvatar/TbAvatarFrame；服务端 cfg.Tables(JsonElement loader)；GlobalData 默认配置 JSON。

- [x] 依规格迁移 ID 与引用，新增 Avatar/AvatarFrame/初始 Reward 和 GlobalData 配置。

```text
DefaultPlayerRewardId=1005
DefaultPlayerAvatarId=1001
DefaultPlayerAvatarFrameId=1001
CoinItemId=1001
DiamondItemId=1002
Reward 1005: 1001,100;1002,10;2001,1;2002,1
```

- [x] 增加服务端导出，输出 `Server/Entity/Generate/Tables` 与 `Server/Config/Tables`；保留客户端导出和业务校验。
- [x] 为类型、ID 分段、外观引用和默认奖励添加实际校验；扩展现有 Python 测试，用临时副本测试错误输入。
- [x] 更新画质生成脚本、Tier 查询、本地化 prefab 引用和配表 skill；实际执行 `Tables/Excel/gen.bat`，预期两端导出成功。
- [x] 执行 `python Tables/Excel/tools/test_basic_tables.py`，预期全部通过。

## Task 2: 协议、服务端初始化和持久化

**Files:** `Tools/NetworkProtocol/Outer/OuterMessage.proto`、协议生成输出、`Server/Entity/Accounts/AccountDocument.cs`、`PlayerItemDocument.cs`、`Server/Hotfix/Accounts/PlayerInitialData.cs`、`AccountRepository.cs`、`AccountDatabaseStartup.cs`、`Server/Hotfix/Network/AccountRpc.cs`、`Server/Entity/Entity.csproj`、`Server/Main/Main.csproj`、`Server/README.md`、`Server/Tests/AccountFlowChecks.cs`。

**Consumes:** Task 1 的 cfg.Tables 和 GlobalData JSON。
**Produces:** 玩家存档 Items/AvatarId/AvatarFrameId；PlayerProfile 新字段；PlayerInitialData.Initialize(string directory) 和 Apply(AccountDocument account)。

- [x] 在 proto 保留现有 tag，增加快照字段和 PlayerItem，然后运行 `Tools/export-protocol.bat`。

```proto
message PlayerItem { int32 ItemId = 1; int64 Count = 2; }
// PlayerProfile 追加：
// int32 AvatarId = 5;
// int32 AvatarFrameId = 6;
// repeated PlayerItem Items = 7;
```

- [x] 存档新增两个外观 ID 和 `List<PlayerItemDocument>`，缺省为 0、0、空列表；在 GetOrCreateAsync 的新文档构造分支调用 Apply。
- [x] 启动加载生成表并校验初始 Reward 和外观所属物品；缺失配置启动失败；每次 Apply 复制独立列表。
- [x] ToProfile 映射物品与外观；服务端链接所需现有 Luban runtime 源文件并复制配置到运行目录。
- [x] 在真实 MongoDB 检查中增加新玩家、并发首登、重复登录、重启保持和旧账号不补发的断言。

```csharp
Check(login.Player.Items.Single(item => item.ItemId == 1001).Count == 100,
    "New player receives configured coins");
Check(legacy.Player.Items.Count == 0 && legacy.Player.AvatarId == 0,
    "Existing accounts receive no default grants");
```

- [x] 执行 Debug、Release 构建及 `dotnet run --project Server/Tests/Server.Checks.csproj -c Release -- ./Server`。

## Task 3: 客户端快照与大厅显示

**Files:** `client/Assets/Scripts/HotPatch/GamePlay/Model/Login/PlayerModel.cs`、`PlayerDataChangedEvent.cs`、`GamePlay/UI/GUI/LobbyGUI.cs`、`GamePlay/UI/UIModule/LobbyUIModule.cs`、`Assets/GameRes/Art/Prefabs/UI/GUI/LobbyGUI.prefab`、必要生成代码及 .meta。

**Consumes:** PlayerProfile 完整快照、GlobalData 货币 ID、TbAvatar/TbAvatarFrame。
**Produces:** PlayerModel.AvatarId、AvatarFrameId 和 PlayerDataChangedEvent；ItemModel.Items、GetItemCount(int itemId) 和 ItemDataChangedEvent。

- [x] ItemModel 将协议物品复制到自有只读数据，Apply/Reset 发布 ItemDataChangedEvent，不持有池化协议对象；PlayerModel 保留基础信息和已装备外观。

```csharp
public long GetItemCount(int itemId)
{
    return _items.TryGetValue(itemId, out long count) ? count : 0;
}
```

- [x] 按 prefab 的实际层级增加头像、框、金币/钻石 TMP 绑定，并执行真实 GuiScriptGenerator。
- [x] LobbyUIModule 在显示时订阅和刷新，在隐藏时退订；姓名、等级从 PlayerModel 读取，货币从 ItemModel 读取。
- [x] 资源按配置标识加载；关闭/重刷后旧回调释放句柄而不覆盖当前显示；ID=0 清空外观。
- [x] 执行真实 Luban Config/GlobalData/Localization 后处理；使用当前 Unity 编辑器或独立 C# 宿主调用现有生成器，不仿写生成文件。
- [x] 验证客户端编译、PlayerModel 与 ItemModel 拷贝/清空行为，以及可执行的 Unity 大厅显示；不能执行的项明确保留为限制。

## Task 4: 集成验证与交付

- [x] 检查规格每项验收标准；执行独立代码审查并修复具体问题。
- [x] 对所有任务修改文件执行 `git diff --check`；核对未覆盖原有工作区更改。
- [x] 将各任务结果和执行命令记入本计划，设计文档状态按实际验证结果更新。
- [x] 交付简短说明、验证证据和实际未验证项，不自动提交。


## 执行结果（2026-11-16）

- 配表：实际执行 gen.bat，两端 Luban 输出和业务校验通过；20 项 Python 回归通过，含外观引用、默认奖励、ID 分段及画质源表脚本重复执行。
- 生成：Unity 实际执行“生成 GUI 脚本”和“一键打表”，生成 LobbyGUI、ConfigDataManager.g.cs、GlobalData.g.cs、LocalizationKey.g.cs；新增客户端资产的 .meta 已由 Unity 导入生成。
- 服务端：Debug、Release 构建均为 0 警告、0 错误；Server.Checks 在真实 MongoDB 和 TCP 下全部通过，包含新玩家默认物品、并发首登、旧账号不补发、保存后余额、重启保持、授权、停服和失败启动。
- 客户端：Assembly-CSharp 构建通过；Assembly-CSharp-Editor 顺序构建通过，0 警告、0 错误。最初并行构建两个共享中间目录的项目时出现文件锁，改为顺序构建后通过。
- Model：临时 .NET 检查宿主链接实际 PlayerModel 源码与生成的 PlayerProfile，验证协议对象回收后快照有效、Int64 精度、只读物品集合、替换快照清空旧项、Reset 清空及事件通知；框架事件和 Service 入口使用检查宿主替身，未复制 Model 逻辑。
- Unity：实际 Play 模式连接独立 fantasy_checks_ui_ 测试数据库并登录新玩家，大厅显示默认头像、头像框、玩家等级 1、金币 100、钻石 10。退出 Play，停止测试服务器并删除该测试数据库；正式数据库未用于本次验证。
- 审查：独立代码审查通过，无待处理的规格或正确性问题。
- Git：改动保留在 codex/player-data 分支，未提交；原有未提交 UI 与字体改动保留。任务新增差异的 diff --check 通过；LobbyGUI 原有未提交差异包含 Unity YAML 尾空格，已按本次五处命名改动单独校验并保留原内容。

- Skill 标准 quick_validate.py 在当前 Python 中缺少 PyYAML，未执行成功；已核对 frontmatter 与原文件完全一致，新增内容仅为编号规则正文。


## 后续调整：ItemModel 封装（2026-11-16）

- 用户要求物品数据由 ItemModel 封装，已将物品字典、只读 Items 和 GetItemCount 从 PlayerModel 移入独立注册的 ItemModel。
- 新增 ItemDataChangedEvent，大厅分别订阅基础资料事件和物品事件；物品变更只刷新货币。
- 登录、拉取玩家和修改昵称响应分别更新两个 Model；开始登录、断线、会话失效时清空两个 Model，释放时各自清理自身数据。
- 客户端 Assembly-CSharp 编译通过，0 警告、0 错误。临时检查宿主直接链接实际 ItemModel/PlayerModel 源码，验证池化协议复制、Int64 精度、只读集合、替换快照、Reset/Dispose 和独立事件通知通过。
- 配表、协议和服务器数据结构保持本轮已确认形式；此调整不新增发奖或持久化路径。


## 后续调整：关联编号与表格排序（2026-11-16）

- 删除物品定义的 AvatarId/AvatarFrameId，改为 RelationId；头像关联 Avatar.Id，头像框关联 AvatarFrame.Id，当前其他物品填 0。
- 按关联物品类型更新业务校验和服务器默认装备检查，并实际重新生成客户端及服务器 C#/JSON。
- 全部带 Id 的业务源表按 Id 升序检查与整理，整行保留数据和样式；本次实际调整 Item、GpuProfile、Localization、Task、TaskObjective，其余已符合升序。画质源表脚本同步保持排序。
- 回归检查增加统一关联字段、无效关联、非关联物品、所有源表与导出 JSON 升序的断言。

- 验证结果：23 项配表回归全部通过；服务器 Debug/Release 与客户端 Assembly-CSharp 编译均通过（0 警告、0 错误）；真实 MongoDB/TCP 服务器回归全部通过，包含无效 RelationId 拦截、默认装备、新玩家初始化和旧账号不补发。工作簿字体/蓝色表头及关联值检查、任务范围 diff --check 通过。


## 修复：退出 Play 时 Model 事件访问已释放的 ControllerManager（2026-11-16）

- Unity Editor.log 确认调用链：GameSingleObject 先清除 ControllerManager.Instance，Model.Dispose 调用 Reset 广播变化，仍存活的 LobbyUIModule 回调再次读取 Model.Instance，从而报错。ItemModel 和 PlayerModel 均出现同一问题。
- ItemModel.Dispose 改为直接清空持有数据；PlayerModel 抽出 ClearData 供 Dispose 和 Reset 复用，Dispose 不广播，业务 Reset 保留通知。
- 回归先在原实现上确认“Dispose 不应发布事件”的断言失败，再在修复后通过；使用实际 Model 源码，验证有数据的两个 Model 释放后已清空且事件数不增加，同时 Apply/Reset 仍发布通知。
- 客户端 Assembly-CSharp 构建通过，0 警告、0 错误；未修改管理器释放顺序或屏蔽日志。
