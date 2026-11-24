# Trunk

一套游戏的完整工作区。Unity 客户端、Fantasy 网关、Luban 配表、网络协议和 FMOD 工程放在同一个 Git 仓库里。仓库根目录就是本文件所在的 `Trunk`。

本地联调时，客户端连 `127.0.0.1:20000`，服务器把账号和玩家存档写到本机 MongoDB 的 `fantasy_main`。配表和协议都从根目录生成，再分别写入客户端和服务端，不要只改某一端的生成结果。

## 目录

```
Trunk/
├── client/          Unity 6000.4.2f1 客户端
├── Server/          Fantasy.Net 网关，net10.0
├── Tables/          Luban 源表和导表工具
├── Tools/           协议导出、数据库浏览器
├── Fmod/            FMOD Studio 工程，客户端尚未接入
├── global.json      固定 .NET SDK 10.0.100，允许同功能带更新
└── .gitignore
```

`client/yoo/`、`client/Bundles/`、`**/bin/`、`**/obj/`、`Server/server-out.txt`、`Server/server-err.txt` 是本地产物。`MigrationBackup/` 和 `MigrationReports/` 也已忽略。

## 数据怎么走

```
Tables/Excel/Data/*.xlsx
    ├─ client 目标 → client/Assets/Scripts/HotPatch/Tables
    │                client/Assets/GameRes/Table/*.json
    └─ server 目标 → Server/Entity/Generate/Tables
                     Server/Config/Tables/*.json

Tools/NetworkProtocol/*.proto
    ├─ client/Assets/Scripts/HotPatch/Network/Generate/NetworkProtocol
    └─ Server/Entity/Generate/NetworkProtocol

客户端启动
    Patch 准备 Res / Table / DLL 三包并加载热更程序集
    → GameApp 里 GameCore 拉起各 Manager
    → 登录通过 Fantasy TCP 连 Gate:20000

Gate
    读 Fantasy.config 和 Server/Config/Tables
    → MongoDB fantasy_main.Accounts
```

业务规则字段用 Luban 分组 `c,s`，只给客户端展示的字段用 `c`。`e` 分组留给编辑器或额外导出。两端读到的规则表必须来自同一次 `gen.bat`。

## 客户端

用 Unity **6000.4.2f1** 打开 `client/`。脚本运行时是 .NET Standard 2.1。

| 组件 | 作用 |
|------|------|
| HybridCLR | 真机加载热更程序集。`client/Assets/Scripts/Patch` 是 AOT，改它要重新打母包 |
| YooAsset 2.3.18 | Res、Table、DLL 三个包。Res 收 `GameRes/Art`，Table 收 `GameRes/Table`，DLL 收 `GameRes/DLL` |
| UniTask | 异步 |
| Fantasy | 热更层里的 Gate 长连接 |

`Patch` 在进热更代码之前跑完：Launch → Splash → 初始化三个包 → 版本和清单 → 下载 → 清缓存 → 加载程序集 → 从 Res 包进入 `GameApp`。`Resources/PatchSettings/PatchSettings` 决定服务器类型。`Editor` 走本地模拟，不访问 CDN。`Intranet`、`Extranet`、`Formal` 走 Host 模式，按 `{CDN}/{包名}/{平台}/{文件名}` 拉差异。

进入 `GameApp` 后，`GameInit` 创建 `GameCenter`。`GameManagerName` 的枚举顺序就是 Init 顺序，Release 逆序。已注册的是事件、状态机、对象池、计时器、HTTP、文件下载、资源、画质、输入、配表、本地化、场景、UI、Gate 网络、Controller、公告、红点。相机、Shader、SDK、音频、通知只留了枚举，没有注册。

默认启动任务依次是 UI、配表、画质、本地化、公告、输入。配表从 Table 包读 JSON。公告数据准备失败不会卡住这条队列。队列结束后才尝试把公告开在当前 UI 之上。

业务代码在 `client/Assets/Scripts/HotPatch`。系统界面用 Model、View、Service，Service 只由 Model 调用。关掉界面后还要占输入、改场景或每帧更新的玩法，再加 Controller 和场景 ECS。当前注册的 Model 是 Login、Player、Item、Announcement，Service 是 Login、Player、Announcement。

热更 DLL 用菜单 **HybridCLR → Build → BuildAssets And Copy To AssemblyTextAssetPath**，产物进 `client/Assets/GameRes/DLL`。第一次缺 AOT 元数据时，要先打一次 Player。只改 HotPatch 不发布 DLL 包，真机不会变。

日志用 `Game.Logger.Logger`，按通道过滤。运行时调试浮标在 `WhosyourDaddy`，默认在屏幕右上角，反引号打开完整窗口。编辑器调试窗口菜单是 **游戏框架/调试器**。

## 服务端

`Server/Server.sln` 面向 **.NET 10**，框架包是 Fantasy-Net `2026.1.2003`。根目录 `global.json` 把 SDK 固定在 `10.0.100`，`rollForward` 为 `feature`。

| 项目 | 职责 |
|------|------|
| `Server/Main` | 可执行入口。加载程序集、接 NLog、启动 Fantasy。参数 `--stop` 走停服命令 |
| `Server/Hotfix` | Gate 业务。登录、拉玩家、改昵称、设置外观 |
| `Server/Entity` | 协议和 Luban 生成代码，以及账号、物品实体。编译时还引用客户端包里的 Luban `BeanBase` |
| `Server/Tests` | `Server.Checks`。连真实 MongoDB，用随机端口和 `fantasy_checks_` 库，跑完删除 |

`Server/Fantasy.config` 是当前生效的本地配置，没有启用 Control Center：

| 项 | 值 |
|----|----|
| 机器 | `127.0.0.1` |
| 数据库 | MongoDB `127.0.0.1:27017`，库名 `fantasy_main` |
| Scene | Gate，外网 TCP `20000`，内网端口 `11002`，多线程 |
| 会话 | 空闲 8 秒断开，每 5 秒检测一次 |
| 单条消息上限 | 1048560 字节 |

账号和基础玩家存档在同一个 `Accounts` 文档里，集合上的唯一索引是 `NormalizedAccount_Unique`。不保存密码。账号去掉首尾空格后是 3–32 位 ASCII 字母、数字或下划线，比较时不区分大小写。不存在就创建，已存在就读原档，不重置物品。昵称去掉首尾空格后是 1–24 个字符，不能含控制字符。新玩家等级 1、经验 0。初始物品由 `GlobalData.DefaultPlayerRewardId` 指向的奖励组决定：金币 100、钻石 10、默认头像和头像框各 1。这只在创建账号时写一次。

登录身份绑在当前 Session 上。断线要重新登录，Token 不能拿到另一条连接上复用。改昵称等保存要等数据库确认才返回成功。配表缺失，或默认奖励、默认外观无效时，Gate 启动失败。

客户端编辑器里的账号直登只在 Unity Editor 显示，服务端必须是 Debug 构建。`StartServer.bat` 默认打 Debug。Release 拒绝这种直登。SDK 验票还没有接。

已有的外网处理：

| 处理 | 作用 |
|------|------|
| `C2G_LoginHandler` | 查找或创建账号，并在这条 Session 上建立身份 |
| `C2G_RegisterHandler` | 只返回玩家 ID，不建立 Session 身份 |
| `C2G_GetPlayerHandler` | 拉玩家快照 |
| `C2G_UpdateNicknameHandler` | 改昵称 |
| `C2G_SetAppearanceHandler` | 按已解锁且未过期的外观改一个装备位 |

`Items` 是背包数量，用 Int64。`Appearances` 是已解锁外观和到期时间。发奖励时相同物品 ID 会合并；超过 `MaxStack` 则整组失败。

Windows 启动和停止：

```bat
Server\StartServer.bat
Server\StopServer.bat
```

Mac 用 `Server/StartServer.sh` 和 `Server/StopServer.sh`。Unity 菜单 **游戏框架/服务器/服务器工具** 会按当前平台选脚本。端口被占用时先停再开，不要起第二个进程。

在仓库根目录验证：

```powershell
dotnet build Server/Server.sln -c Debug -p:RestoreLockedMode=true
dotnet build Server/Server.sln -c Release -p:RestoreLockedMode=true
dotnet run --project Server/Tests/Server.Checks.csproj -c Release -- ./Server
```

测试 Mongo 地址可用环境变量 `FANTASY_TEST_MONGO_URI` 覆盖。

## 配表

源表在 `Tables/Excel/Data/`。表定义、Bean、枚举分别是 `__tables__.xlsx`、`__beans__.xlsx`、`__enums__.xlsx`。类型补充在 `Tables/Excel/Defines/`。工具是 `Tables/Tools/Luban/Luban.dll`，需要 .NET SDK 8 以上，并且 `dotnet` 在 PATH 里。

`Tables/Excel/gen.bat`（Mac 用 `gen.sh`）按这个顺序做完：

1. 客户端目标 `client`，代码生成器 `cs-simple-json`，数据是 JSON。代码写到 `client/Assets/Scripts/HotPatch/Tables`，JSON 写到 `client/Assets/GameRes/Table`。
2. 服务端目标 `server`，代码生成器 `cs-dotnet-json`。代码写到 `Server/Entity/Generate/Tables`，JSON 写到 `Server/Config/Tables`。
3. `ValidateBasicTables.cs` 校验刚写出的客户端 JSON。
4. `GenerateErrorCodes.cs` 读错误码表，写出两端的 `ErrorCodes.g.cs`：`Server/Entity/Generate/` 和 `client/Assets/Scripts/HotPatch/Core/Config/`。
5. `SyncExcelDropdowns.cs` 回写 Excel 下拉。

任意一步失败就停，不继续后面的步骤。Unity 里用 **游戏框架/Luban/配表编辑器** 改表。编辑器里的一键打表还会生成客户端的 `ConfigDataManager.g.cs` 和 `GlobalData.g.cs`。命令行 `gen.bat` 不跑这两步 Unity 后处理。只改 GlobalData 的 Value 可以只更新 JSON；改 Key、类型或新增项必须重新生成代码并编译。

服务端构建会把 `Server/Config/Tables/*.json` 复制到输出目录。客户端运行时不直接读 `Tables/`，而是等 Patch 把 Table 包准备好之后，由 `ConfigDataManager` 加载。

Excel 行仍然是 Luban 约定：`##var`、`##type`、`##group`、`##comment`，后面才是数据。JSON 文件名小写，例如 `tbitem.json`。

## 协议

源文件在 `Tools/NetworkProtocol/`。

| 文件 | 内容 |
|------|------|
| `Outer/OuterMessage.proto` | 客户端和 Gate 的外网消息 |
| `Inner/InnerMessage.proto` | 服务器内部消息 |
| `OpCode.Cache` | 导出工具记住的操作码，提交进仓库，避免两端编号漂移 |
| `RouteType.Config`、`RoamingType.Config` | Fantasy 路由配置 |

导出：

```bat
Tools\export-protocol.bat
```

脚本调用 `Tools/ProtocolExportTool/Fantasy.ProtocolExportTool.dll`，再跑 `Tools/Normalize-ProtocolOutput.ps1`。生成目录写在 `ExporterSettings.json` 里：

- 服务端：`Server/Entity/Generate/NetworkProtocol`
- 客户端：`client/Assets/Scripts/HotPatch/Network/Generate/NetworkProtocol`

这两处都不要手改。改完 proto 后要重新编译 Server。真机还要重新打热更 DLL 并发布 DLL 包。Unity 菜单 **游戏框架/服务器/一键导出网络协议** 走的是同一条导出。

## 数据库浏览器

`Tools/DatabaseBrowser` 是独立的 .NET 10 进程，给 Unity 编辑器查询 MongoDB。菜单是 **游戏框架/服务器/数据库浏览器**。

它默认读 `Server/Fantasy.config` 里的第一个 MongoDB 地址和库名，但不会自动连接。连接后可以按集合查询，Filter、Sort、Projection 用 MongoDB JSON，不执行 JavaScript。单页 1–100 条。「一键删档」只删当前库 `Accounts` 里的全部文档，不动其他集合。

URI 从标准输入传给进程，不放进命令行。窗口里可以填 `dotnet` 的绝对路径。首次查询会还原并编译，机器要能访问 NuGet。这个工具自己找本机 SDK，不受根目录 `global.json` 的版本钉死影响。单次请求大约最多 15 秒；把首次编译算进去，整个进程最多等两分钟。

## FMOD

`Fmod/client/` 是 FMOD Studio 工程，工程文件是 `client.fspro`。已有 Bank：`Master` 和 `Music`。桌面构建产物在 `Fmod/client/Build/Desktop/`。

Unity 客户端里还没有 FMOD 引用，`AudioManager` 也还没有注册进 `GameContext`。改 Bank 不会影响现在的游戏运行。

## 本地从零跑起来

1. 安装 Unity 6000.4.2f1、.NET SDK 10、MongoDB，并保证 MongoDB 听在 `127.0.0.1:27017`。
2. 在仓库根目录执行 `Tables\Excel\gen.bat`，让客户端 JSON 和服务端 `Config/Tables` 一起更新。
3. 协议有改动时执行 `Tools\export-protocol.bat`。
4. 运行 `Server\StartServer.bat`，确认 Gate 占住 20000。
5. 用 Unity 打开 `client`，`PatchSettings` 的服务器类型选 `Editor`，从 Launcher 进 Play。
6. 在编辑器登录界面输入账号。新账号会自动建档。

停服用 `Server\StopServer.bat`。查档用编辑器里的数据库浏览器。要删掉本地账号时，只用浏览器里的「一键删档」，或者自己删 `fantasy_main.Accounts`。

## 改哪里会影响到哪一端

| 改动 | 要做的事 |
|------|----------|
| `client/Assets/Scripts/Patch` | 重新打母包。热更 DLL 替换不了这段 |
| `client/Assets/Scripts/HotPatch` | 编辑器里直接生效。真机要重新拷贝 DLL 并发布 DLL 包 |
| `Tables/Excel/Data` | 跑 `gen.bat`。客户端还要让 Table 包重新模拟构建或重新发布。服务端要重新编译或至少带上新的 `Config/Tables` |
| `Tools/NetworkProtocol` | 跑 `export-protocol.bat`，然后编译 Server。真机再打热更 DLL |
| `Server/Hotfix` 或 `Server/Entity` | 重新构建并重启 Gate |
| `Server/Fantasy.config` | 重启 Gate。客户端默认地址要和这里的 `outerIP`、`outerPort` 一致 |
| `Fmod/client` | 目前不影响客户端 |
