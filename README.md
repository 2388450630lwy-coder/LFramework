# LFramework

LFramework 是一套 **Unity 6 游戏客户端框架**，配套 C# 网关、MongoDB 存档和 Unity 编辑器工具。可以从两个例子读起，看看一次预制体改动如何同步到代码，以及一次更换头像的操作如何写入存档。

[设计与源码](#设计与源码) · [架构图](#架构图) · [界面绑定](#界面绑定) · [玩家外观](#玩家外观) · [验证记录](#验证记录) · [本地运行](#本地运行)

| 运行中的公告界面 | ClanGUI 的绑定配置 |
| :---: | :---: |
| <img src="docs/images/announcement.png" height="348" alt="Unity 运行时公告面板，包含分类、公告列表和图文详情"> | <img src="docs/images/clan-gui-binding.png" height="348" alt="Unity Inspector 中展开的 BtnSearch，引用 Search 节点的 UIButton"> |
| [切换公告后如何避免旧图覆盖新图？](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/AnnouncementUIModule.cs#L149-L162) | [移动搜索按钮后，代码如何跟着更新？](#界面绑定) |

## 设计与源码

| 工程问题 | 实现方式 | 源码入口 |
| --- | --- | --- |
| 新页面加载失败，返回栈怎么办？ | 导航请求排队执行。先计算栈的变化，加载成功并刷新显示后再提交。失败时释放未打开的页面，原栈保持不变。 | [UINavigator](client/Assets/Scripts/HotPatch/Core/UI/Navigation/UINavigator.cs#L200-L235) · [UIStack](client/Assets/Scripts/HotPatch/Core/UI/Navigation/UIStack.cs) |
| 两个请求同时加载同一资源，谁负责释放？ | 按包名和地址记录引用。异步加载返回后再次查表，复用已登记的条目并释放多余句柄。引用计数归零后释放底层资源句柄。 | [ResourceRegistry](client/Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceRegistry.cs#L57-L121) · [资源调试窗口](client/Assets/Scripts/Editor/Resource/ResourceDebugWindow.cs) |
| 哪些改动需要重打客户端？ | YooAsset 将美术、配表和程序集分为 `Res`、`Table`、`DLL`。HybridCLR 加载热更程序集，AOT 启动代码随母包发布。 | [程序集加载](client/Assets/Scripts/Patch/Procedure/ProcedureLoadAssembly.cs) · [发布对照表](docs/GettingStarted.md#构建与发布) |
| 客户端和服务端怎样共用规则？ | Luban 从同一份 Excel 导出双端类型和 JSON。协议导出保留操作码缓存，减少两端编号漂移的风险。 | [配表编辑器](client/Assets/Scripts/Editor/Luban/LubanEditorWindow.cs) · [协议与配表](docs/GettingStarted.md#配表与协议) |
| 重连前发出的请求晚到怎么办？ | 玩家服务在发送前记录会话，收到响应后复核连接、会话实例、运行时 ID 和登录状态，再更新玩家数据。 | [PlayerService](client/Assets/Scripts/HotPatch/GamePlay/Service/Login/PlayerService.cs) · [PlayerModel](client/Assets/Scripts/HotPatch/GamePlay/Model/Login/PlayerModel.cs) |

## 架构图

```mermaid
flowchart TD
    L["Launcher · AOT 启动"] --> P["Patch · YooAsset 与 HybridCLR"]
    P -->|"准备 Res / Table / DLL"| G["GameApp · GameCenter"]
    G --> U["UI 导航与界面模块"]
    G --> R["资源管理与对象池"]
    U -->|"业务操作"| M["Model · 玩家状态"]
    M -->|"请求"| S["Service · Fantasy RPC"]
    S --> F["Gate · .NET 10"]
    F --> D[("MongoDB")]
    T["Luban · Excel 源表"] -.->|"客户端配置"| M
    T -.->|"服务端规则"| F
```

[启动流程](client/Assets/Scripts/Patch/Procedure)负责准备资源并进入游戏。[GameContext](client/Assets/Scripts/HotPatch/Core/Common/GameContext.cs) 注册运行时管理器。普通界面由 UIModule、Model 和 Service 协作。退出登录涉及断开连接、切换场景和重启游戏上下文，由 [LogoutController](client/Assets/Scripts/HotPatch/GamePlay/Controller/LogoutController.cs) 统一处理。

## 界面绑定

[ClanGUI 预制体](client/Assets/GameRes/Art/Prefabs/UI/GUI/ClanGUI.prefab)的搜索按钮位于 `Main/Middle/Search`。在 Inspector 中选中 `Search` 节点的 `UIButton`，已有的 `Button` 字段可以继续使用。保存后，[ClanGUI.cs](client/Assets/Scripts/HotPatch/GamePlay/UI/GUI/ClanGUI.cs) 的 `FindComponents()` 里会出现这行代码。

```csharp
BtnSearch = Transform.FindComponent<Button>("Main/Middle/Search");
```

- **编辑时**，[GUIBinding](client/Assets/Scripts/HotPatch/Core/UI/View/GUIBinding.cs) 保存对象引用。移动原节点后，[生成器](client/Assets/Scripts/Editor/UI/Gui/GuiIndexBindingGenerator.cs) 在保存预制体时重新计算路径。只改尺寸或颜色，生成内容相同就跳过写入。
- **构建时**，校验预制体与脚本是否一致。使用 Scriptable Build Pipeline 打包时，剔除编辑器绑定组件及其脚本引用。
- **运行时**，`BaseGUI` 仍通过生成的路径查找组件。这个选择保留了现有界面接口，也要求路径变化时同步发布 `Res` 和 `DLL`。删除节点再重建时需要重新指定引用。

[查看绑定步骤与移动节点验证方法 →](docs/GettingStarted.md#界面绑定)

## 玩家外观

玩家点击更换头像时，客户端先判断是否已解锁。若限时外观恰好在请求途中到期，最终结果由服务端决定。

1. [界面模块](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/PlayerProfileSettingsUIModule.cs) 将选择交给 [PlayerModel](client/Assets/Scripts/HotPatch/GamePlay/Model/Login/PlayerModel.cs)，由 Model 调用 [PlayerService](client/Assets/Scripts/HotPatch/GamePlay/Service/Login/PlayerService.cs) 发出 RPC。
2. [Gate 处理器](Server/Hotfix/Network/C2G_SetAppearanceHandler.cs) 从当前会话取得账号。[AccountRepository](Server/Hotfix/Accounts/AccountRepository.cs) 把账号、外观归属和有效期放进同一次 MongoDB 条件更新。条件不满足时，原装备保持不变。
3. 请求成功后，客户端用返回的玩家快照更新 Model，广播 `PlayerDataChangedEvent`。[大厅](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LobbyUIModule.cs)和[个人资料页](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/PlayerProfileUIModule.cs)订阅同一事件，各自刷新显示。

## 验证记录

| 范围 | 已验证的结果 |
| --- | --- |
| UI 资源包 | 在 Unity 6000.4.2f1 编辑器中加载 Windows x64 实际构建的 `Res` 包，检查 **450 个 UI 预制体**（含非激活子节点），发现 **0 个残留 GUIBinding，0 个 Missing Script**。该记录仅覆盖编辑器加载构建产物。 |
| 服务端 | Debug、Release 构建及 [Server.Checks](Server/Tests/Program.cs) 通过。检查覆盖[并发首次登录、外观权限和存档恢复](Server/Tests/AccountFlowChecks.cs)、[道具使用](Server/Tests/ItemUseChecks.cs)、数据库不可用与停服流程。 |

[复现服务端检查](docs/GettingStarted.md#服务端检查) · [检查 UI 资源包](docs/GettingStarted.md#检查路径同步和打包结果)

## 本地运行

准备 Unity [6000.4.2f1](client/ProjectSettings/ProjectVersion.txt)、[.NET 10 SDK](global.json) 和本地 MongoDB。仓库已包含生成的配表和协议代码。

1. 启动本机 MongoDB，在仓库根目录运行 `.\Server\StartServer.bat`。macOS 使用 `bash Server/StartServer.sh`。
2. 用 Unity 打开 `client/`，保持 `PatchSettings` 为 `Editor`，点击工具栏的 **开始游戏**。要走完整启动流程，从 [Launcher](client/Assets/Resources/Scene/Launcher.unity) 按 Play。
3. 用 `dev_001` 登录，重新进入后可通过[数据库浏览器](Tools/DatabaseBrowser/README.md)核对同一份存档。

> 账号直登只适用于 Unity Editor 和 Debug Gate。Release 拒绝直登，当前尚未接入 SDK 验票。

[开发指南](docs/GettingStarted.md) · [客户端](client/README.md) · [服务端](Server/README.md) · [Luban 配表](Tables/README.md) · [协议定义](Tools/NetworkProtocol)

## 依赖与后续工作

客户端使用 [YooAsset、UniTask 和 Fantasy.Unity](client/Packages/manifest.json)，仓库内保留了 [HybridCLR](client/Packages/com.code-philosophy.hybridclr/LICENSE) 和 [Luban](client/Packages/com.code-philosophy.luban/LICENSE) 的许可文件。UI 导航、资源引用管理、绑定生成器和编辑器工具的实现见上方源码入口。

后续计划在独立 Player 中验证资源与 DLL 联合更新，并对重复打开界面的耗时和 GC 分配进行基准测试。
