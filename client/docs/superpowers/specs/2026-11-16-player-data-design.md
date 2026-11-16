# 玩家物品与基础外观数据设计规格

> 日期：2026-11-16  
> 状态：已实现，配表、两端编译、真实 MongoDB 回归及 Unity 大厅验证通过  
> 关联计划：[实现计划](../plans/2026-11-16-player-data.md)  
> 工作目录：仓库根目录 `D:/Fork/Main/Trunk`；本文位于 `client/docs/superpowers/specs/`。

## 1. 设计原因

### 1.1 背景与目标

现有物品表已有货币类型，但物品 ID 尚未按种类分段；玩家存档、登录协议和客户端 PlayerModel 只有身份、昵称、等级和经验。本次将头像、头像框、货币及初始物品接入既有 Luban、MongoDB、Fantasy 协议和大厅流程，形成从配表到服务器存档、客户端数据及显示的完整链路。

本轮完成初始化、持久化、登录与拉取玩家同步、大厅显示。用户明确要求只有新玩家获得默认物品，旧账号不补发。新玩家初始金币 100、钻石 10，默认头像和默认头像框各 1 个并装备。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
| --- | --- | --- |
| 外观定义 | 新增 Avatar、AvatarFrame 两张表，Item 分别引用 | 外观资源独立维护，持有数量和奖励继续统一使用物品 ID |
| 物品分类 | Currency、Avatar、AvatarFrame 为独立类型；头像与头像框共享一个 ID 段 | 满足用户要求，同时保留明确的类型判断 |
| 初始物品 | Reward 配置初始物品列表，GlobalData 引用奖励组并指定默认装备 | 复用现有物品引用和数量结构，避免额外的列表字符串协议 |
| 数据权威 | 服务器创建存档时按配置初始化，客户端读取服务器结果 | 配表修改不会在客户端登录时重复发放或覆盖玩家数据 |
| 旧账号 | 新字段缺省为空列表和 0；不发物品、不自动装备 | 遵循用户明确选择，不建立补发或迁移发奖流程 |
| 持久化 | 沿用 Accounts 文档，新增物品列表和已装备外观 ID | 当前只有基础物品数据，沿用现有原子创建流程即可 |
| 客户端分层 | PlayerModel 管理基础信息与装备，ItemModel 管理持有物品；各自发布变化事件，由大厅分别刷新 | 遵循 MVSC 约束；新的 Service 调用仅由 Model 发起 |
| 服务端配表 | 使用现有 Luban server target 导出 JSON 与 C#，启动时加载 | 客户端和服务器共用 Excel 源表，避免复制硬编码默认值 |
| ID 规范 | 表内按类型或种类分千位段，从 1001 开始；跨表允许重复 | ID 表达本表分类，引用携带表语义，无需全库唯一 |
| 语义数值 | 配置记录 ID 与枚举、画质档位、引擎索引分离 | ID 迁移不能改变画质选择、已存偏好或协议枚举含义 |

### 1.3 边界

| 本轮负责 | 本轮不包含 |
| --- | --- |
| 头像、头像框源表、资源标识及物品关联 | 头像/头像框切换接口和选择界面 |
| 默认物品配置、新玩家初始化和持久化 | 旧账号补发、重置已有存档 |
| 登录、拉取玩家返回完整新增数据 | 商店、邮件、通用发奖/消耗接口和完整背包系统 |
| PlayerModel、ItemModel、变化通知及大厅显示 | SDK 验票、账号登录方式调整 |
| ID、引用、生成工具和配表 skill 同步 | 无关 UI、字体资源或框架重构 |

### 1.4 项目参考

- `Tables/Excel/BasicTables.md`、`Tables/Excel/luban.conf`、`Tables/Excel/gen.bat`、`Tables/Excel/gen.sh`。
- `Tables/Excel/Data/Item.xlsx`、`Reward.xlsx`、`GlobalData.xlsx`、`__tables__.xlsx`、`__enums__.xlsx`。
- `Server/Entity/Accounts/AccountDocument.cs`、`Server/Hotfix/Accounts/AccountRepository.cs`。
- `Server/Hotfix/Accounts/AccountDatabaseStartup.cs`、`Server/Hotfix/Network/AccountRpc.cs`。
- `Tools/NetworkProtocol/Outer/OuterMessage.proto`、`Tools/export-protocol.bat`。
- `client/Assets/Scripts/HotPatch/GamePlay/Model/Login/PlayerModel.cs` 及现有 LoginService、PlayerService。
- `client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LobbyUIModule.cs` 及 LobbyGUI。
- `client/.agents/skills/excel-table-style/SKILL.md`、`mvsc-ecs/SKILL.md`、`minimal-code-changes/SKILL.md`。
- `Server/README.md`、`Server/Tests/AccountFlowChecks.cs`。

## 2. 问答记录

按实际确认顺序记录；未获批准的设计文档不会进入实现。

| 顺序 | 问题摘要 | 提供的选项 | 用户选择 |
| --- | --- | --- | --- |
| 1 | 是否启用 superpowers | 直接实施 / 启用并先确认设计 | 启用 superpowers，先确认设计 |
| 2 | 仅配表和静态数据，还是包含运行时与服务器 | 认可配表范围 / 加入运行时和服务器 / 调整 | 本轮还要接入玩家运行时和服务器 |
| 3 | 运行时与服务器接入到哪一步 | 初始化、持久化、同步和大厅显示 / 再加切换接口 / 再加接口和选择界面 | 初始化、持久化、登录同步及大厅显示 |
| 4 | 初始物品数量 | 头像与框各 1、货币各 0 / 头像与框各 1、金币 100、钻石 10 | 头像/头像框各 1，金币 100、钻石 10 |
| 5 | 完整方案是否包含旧账号补发 | 确认并补齐旧账号 / 仅新玩家获得 / 调整 | 仅新玩家获得默认物品，旧账号不补发 |

用户后续调整：物品数据使用独立 ItemModel 封装，基础资料与当前装备仍由 PlayerModel 管理；物品定义以统一 RelationId 按类型关联，所有带 Id 的业务表按 Id 升序排列。

## 3. 设计规格

### 3.1 配表结构和默认值

新增 `Avatar.xlsx`、`AvatarFrame.xlsx`，字段为 `Id`、`Comment`、`Icon`。Comment 仅供编辑，不导出；Icon 为客户端资源标识。首条记录均为 1001，分别使用现有首个角色头像和基础头像框美术资源。定义字段对客户端和服务器导出，资源字段仅客户端导出。

`Item.xlsx` 统一使用 int 字段 `RelationId`。根据 ItemType 选择关联表：Avatar 类型关联 Avatar.Id，AvatarFrame 类型关联 AvatarFrame.Id；当前其他类型无关联，填 0。类型对应的关联由业务校验检查，不增加分类型的关联字段。外观物品 MaxStack 为 1。物品名称、描述继续引用本地化表。

保留已有 ItemType 枚举值，追加 Avatar 和 AvatarFrame，不为匹配 ID 段而修改已有枚举协议。

| 物品 ID | 类型 | 初始数量 | 外观关联 |
| --- | --- | --- | --- |
| 1001 | Currency：金币 | 100 | 无 |
| 1002 | Currency：钻石 | 10 | 无 |
| 2001 | Avatar：默认头像 | 1 | Avatar.Id=1001 |
| 2002 | AvatarFrame：默认头像框 | 1 | AvatarFrame.Id=1001 |

Reward 新增初始物品奖励组 1005，Items 为 `1001,100;1002,10;2001,1;2002,1`。它是创建玩家时使用的初始物品定义，本轮不新增通用领取奖励 RPC。

GlobalData 新增以下 int 配置，Value 继续以文本填写，按现有流程生成静态字段：

| Key | 初始值 | 用途 |
| --- | --- | --- |
| DefaultPlayerRewardId | 1005 | 新玩家初始物品奖励组 |
| DefaultPlayerAvatarId | 1001 | 初始装备的 Avatar 记录 ID |
| DefaultPlayerAvatarFrameId | 1001 | 初始装备的 AvatarFrame 记录 ID |
| CoinItemId | 1001 | 大厅金币数量对应的物品 |
| DiamondItemId | 1002 | 大厅钻石数量对应的物品 |

GlobalData 注册和字段改为支持服务端导出；现有画质配置值不变。客户端继续使用现有 GlobalData 后处理生成器，不增加复杂类型支持。

### 3.2 记录 ID 与引用迁移

所有带 Id 的业务表按 Id 升序整行排列，保留原 ID、业务排序值及引用。GlobalData 等字符串 Key 表和 Luban 定义表不套用不存在的 Id 列排序。

规范适用于配置记录的整数主键：每张表独立编号，按类型或种类分段；首段 1001–1999，后续 2001–2999、3001–3999 等，段内从首号顺序分配。默认不使用整千号。类型与段的对应关系需记录，不要求等于枚举数值乘以 1000。

| 表 | 本轮划分 |
| --- | --- |
| Item | 货币 1001–1999；头像和头像框共享 2001–2999；消耗品 3001–3999；材料 4001–4999；任务物品 5001–5999 |
| Avatar、AvatarFrame | 各自从 1001 开始；当前均只有默认记录 |
| Reward | 当前无分类字段，沿用 1001 起的单段，新增初始奖励组 1005 |
| Task | Main 1001 起；Side 2001 起；Daily 3001 起；Weekly 4001 起；Activity 5001 起 |
| TaskObjective | Login 1001 起；GainItem 2001 起；ConsumeItem 3001 起；CompleteTask 4001 起 |
| Activity、ActivityTask | 各自从 1001 开始 |
| Localization | 按 Key 的领域划分：UI 1001 起、物品 2001 起、任务 3001 起、活动 4001 起；外观物品沿用物品领域 |
| ErrorCode | 已从 1001 开始，保持现有错误码 |
| QualityTier | 记录 ID 改为 1001–1006；独立 Tier 字段保留档位 0–5；UnityQualityIndex 不变 |
| GpuProfile | 按 Vendor 分段：Adreno 1001 起、Mali 2001 起、Apple 3001 起、NVIDIA 4001 起、AMD 5001 起、Intel 6001 起；保留匹配规则和优先级 |
| GlobalData | 使用字符串 Key，保持现有键规则，不改为整数主键 |

同步全部跨表引用、奖励中的物品 ID、目标中的物品/任务 ID、前置任务、生成的本地化常量以及 prefab 序列化的本地化 ID。只迁移确认为本地化组件的序列化字段，不全局替换数字。

QualityTier 的读取改为按独立 Tier 值匹配；枚举和玩家保存的画质偏好保留 0–5。更新现有画质源表生成脚本，避免再次运行脚本时写回旧记录 ID。GpuProfile 的内置回退规则 ID 同步到新记录 ID，规则效果不变。

在 excel-table-style skill 中加入上述编号原则和物品分段规则，说明：修改已使用 ID 必须同时处理引用和存量数据；枚举、数量、排序、引擎索引及字符串 Key 不套用整数记录 ID 规则。本轮尚无旧物品持有字段，无需转换已有玩家物品 ID。

### 3.3 服务端配置加载与部署

扩展现有 gen.bat、gen.sh：保留客户端 C# 和 JSON 导出，并增加 server target 的 C#（cs-dotnet-json）与 JSON 导出。服务端生成代码位于 `Server/Entity/Generate/Tables/`，JSON 位于 `Server/Config/Tables/`。服务端使用 System.Text.Json 和仓库已有 Luban 运行时源码所需部分，不引入另一套 Excel 工具或配置框架。

服务端构建和发布时将 JSON 复制到输出目录的 `Config/Tables/`。启动时使用相对于 AppContext.BaseDirectory 的路径加载配置；进入接受账号请求之前完成初始化。

新增聚焦玩家初始化的配置入口，读取生成表并解析必要的 GlobalData int 值。启动加载时校验默认奖励组、默认外观及相应持有物品的关联，构建只读初始配置。创建账号时为每个玩家复制独立的物品记录，不能共享可变列表。

缺失配置、无效类型或默认物品关联错误使启动失败，不使用硬编码金币或默认外观兜底。具体配置错误携带表名、Key 或 ID，沿用现有启动错误报告流程。

### 3.4 玩家存档与新建行为

Accounts 文档新增 `AvatarId`、`AvatarFrameId` 及 `Items`；Items 元素只有 `ItemId` 和 `Count`，数量使用 long。货币和外观均通过统一物品列表保存；不另建金币、钻石余额字段。

AvatarId、AvatarFrameId 引用独立外观表，0 表示未装备；持有外观仍使用 Item 中的 2001、2002。新增字段的 CLR 默认值分别为 0、0、空列表，兼容读取不存在这些 BSON 字段的旧账号。

仅在 AccountRepository.GetOrCreateAsync 已确定账号不存在、构造待插入 AccountDocument 时使用默认配置。沿用唯一索引及现有并发创建处理；并发竞争失败的一方返回实际已保存的账号，不能再次初始化或发奖。

旧账号查找、登录、修改昵称和服务器重启均不会补发或重置物品。现有文档若缺少新增字段，可直接以空数据返回，不为此进行批量数据库更新。

### 3.5 协议与客户端数据

在 OuterMessage.proto 扩展 PlayerProfile，保留字段 1–4，追加 `AvatarId=5`、`AvatarFrameId=6`、`Items=7`；新增 PlayerItem 消息，字段为 `ItemId=1`、`Count=2`。使用现有协议导出脚本同步生成两端代码，不手改产物。

AccountRpc.ToProfile 映射完整数据，因此登录、拉取玩家和修改昵称响应沿用同一数据快照结构。客户端成功接收后将基础资料复制到 PlayerModel、物品列表复制到 ItemModel 自有数据；不保留可能被协议对象池回收的消息或列表引用。

PlayerModel 管理身份、等级、经验和当前装备的外观，Apply/Reset 发布 PlayerDataChangedEvent；Dispose 仅清理数据，不通知 UI。ItemModel 独立注册到 ControllerManager，管理只读 Items 集合和 `GetItemCount(int itemId)` 查询，未持有物品返回 0；Apply 复制服务器物品快照，Reset 清空持有数据，两者发布 ItemDataChangedEvent；Dispose 仅清理数据，不广播业务变化事件。登录与拉取玩家成功时同步更新两个 Model；开始登录、断线或会话失效时分别清空，避免换号残留。

如本轮需要公开重新拉取玩家的方法，则在 PlayerModel 暴露 LoadAsync，由 Model 调用现有 PlayerService；GUI 和 UIModule 不直接调用 Service。

### 3.6 大厅显示与资源生命周期

沿用当前 LobbyGUI 和 LobbyUIModule，保留工作区已有昵称显示和 UI 改动。增加必要的头像、头像框及金币、钻石文本绑定，绑定代码按现有 GUI 生成流程更新。

LobbyUIModule 打开时读取 PlayerModel 刷新基础资料、读取 ItemModel 刷新货币，分别订阅 PlayerDataChangedEvent 和 ItemDataChangedEvent；隐藏或销毁时取消订阅。物品变化只刷新货币，不重新加载外观。头像和头像框按各自配置表的资源标识加载，沿用现有 UI 资源加载与释放方式。

金币、钻石通过 ItemModel.GetItemCount 配合 GlobalData.CoinItemId、DiamondItemId 查询持有数量；等级显示服务端等级。经验进度本轮不新增升级规则。

旧账号 AvatarId 或 AvatarFrameId 为 0 时显示未装备状态，清除对应图片，不显示成已获得默认外观。切换快照或界面关闭后不得由旧的异步资源回调覆盖当前显示；优先使用现有加载组件已提供的生命周期处理。

### 3.7 文件范围与生成约束

- 源数据：`Tables/Excel/Data/` 中新增两张表并修改定义、物品、奖励、静态数据、其他 ID 相关表。
- 导表和校验：`Tables/Excel/gen.bat`、`gen.sh`、`tools/ValidateBasicTables.cs`、`tools/test_basic_tables.py`、`tools/generate_quality_tables.py`。
- 服务端：配置生成目录、配置加载入口、AccountDocument、AccountRepository、AccountDatabaseStartup、AccountRpc、Main.csproj 和相关回归检查。
- 协议：OuterMessage.proto 及脚本生成的客户端/服务端协议文件。
- 客户端：PlayerModel、ItemModel、玩家与物品数据事件、大厅 GUI/UIModule、必要的 prefab 绑定、画质 ID 查询及生成的配表/静态字段/本地化代码。
- 规范：excel-table-style skill、BasicTables.md 和 Server/README.md 中与本功能直接相关的说明。

不覆盖已有未提交改动；涉及同一文件时基于现有工作区增量修改。Luban、协议、GUI 及其他生成文件均修改源头后运行实际生成流程。

### 3.8 验收标准

1. Luban 严格导出成功；两端物品、默认奖励和外观 ID 一致。新表与修改区域保留等线字体、整行蓝色标题和中文说明。
2. 配表校验覆盖物品分类与 ID 段、外观引用与类型、默认奖励与默认装备、货币类型，以及现有奖励/任务/活动规则；错误配置在导出或启动入口被拒绝。
3. 新账号首次登录前已持久化金币 100、钻石 10、默认头像和头像框各 1，并正确装备；并发首登只创建一份存档。
4. 重复登录、拉取玩家、修改昵称和重启服务器后数据不被重置，默认物品不重复发放；两个玩家的物品列表互不影响。
5. 预置缺少新增字段的旧账号后登录，原有身份、昵称、等级、经验保留；新增物品为空，外观 ID 为 0，没有补发记录。
6. 登录和拉取玩家返回完整数据；客户端 Apply 后即使释放协议对象，PlayerModel 和 ItemModel 的数据仍有效；断线/换号清空旧数据。
7. 新账号进入大厅显示默认头像、头像框、金币 100、钻石 10及真实等级；旧账号正确显示空外观和货币 0。
8. ID 迁移后任务、奖励、活动、本地化文本、画质档位及引擎画质效果保持原业务含义，生成脚本不会重新产生旧编号。
9. 执行现有配表回归检查，服务器 Debug/Release 构建和真实 MongoDB 回归；完成适用的客户端编译及 Unity 大厅验证。环境无法执行的部分明确记录，不以静态检查代替实测结论。
10. 对本任务修改文件执行 git diff --check；不自动提交。
