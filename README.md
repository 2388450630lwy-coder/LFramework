# LFramework

LFramework 是一套 **Unity 6 游戏客户端框架**，覆盖启动与热更新、资源生命周期、UI 导航、业务分层和编辑器工具。项目用登录、公告、大厅和玩家资料展示这些模块怎样协作。

`Unity 6` · `C#` · `HybridCLR` · `YooAsset` · `UniTask` · `UGUI` · `Luban` · `Fantasy.Unity`

[客户端架构](#客户端架构) · [运行时模块](#运行时模块) · [业务示例](#业务示例) · [工程设计](#工程设计) · [编辑器工具](#编辑器工具) · [运行体验](#运行体验)

## 客户端架构

客户端分为随母包发布的 [Patch](client/Assets/Scripts/Patch)、可热更新的 [HotPatch](client/Assets/Scripts/HotPatch) 和辅助开发的 [Editor](client/Assets/Scripts/Editor)。HotPatch 内部再按职责拆为通用框架 [Core](client/Assets/Scripts/HotPatch/Core) 和业务实现 [GamePlay](client/Assets/Scripts/HotPatch/GamePlay)。

```mermaid
flowchart TD
    A["Launcher · Patch 启动流程"] --> B["YooAsset · 版本检查与资源下载"]
    B --> C["HybridCLR · 加载热更程序集"]
    C --> D["GameApp · GameInit → GameCenter"]
    D --> E["GameContext · 管理器生命周期"]
    D --> F["GameLoadCtrl · 启动任务队列"]
    E --> G["L0 基础设施<br/>事件、计时器、资源与对象池"]
    E --> H["L1 / L2 运行环境与数据<br/>输入、画质、配表与本地化"]
    E --> I["L3 / L4 表现与业务<br/>场景、UI、网络与控制器"]
    F --> J["GamePlay<br/>登录、公告与大厅"]
```

**母包如何进入热更代码？** [启动状态机](client/Assets/Scripts/Patch/Procedure)依次处理资源包初始化、版本与清单、差异下载、缓存清理和程序集加载。美术资源、配表与热更程序集分别进入 `Res`、`Table`、`DLL`。上图展示启用 HybridCLR 的 Player 启动路径，编辑器直接使用已编译的程序集。

**首屏何时可以交互？** [GameCenter](client/Assets/Scripts/HotPatch/Core/Common/GameCenter.cs) 先创建运行时上下文，再把 UI、配表、画质、本地化、公告和输入这六项加载任务交给 [WorkQueue](client/Assets/Scripts/HotPatch/Core/Common/WorkQueue.cs)。[GameLoadCtrl](client/Assets/Scripts/HotPatch/Core/Common/GameLoadCtrl.cs) 收到登录页显示事件后，尝试打开已就绪的公告并关闭加载遮罩。公告准备失败时仍可进入登录页。

## 运行时模块

[GameContext](client/Assets/Scripts/HotPatch/Core/Common/GameContext.cs) 按五层注册 **16 个管理器**。[SingleTool](client/Assets/Scripts/HotPatch/Core/Common/SingleTool.cs) 按枚举顺序初始化，统一分发帧循环、暂停和焦点变化，退出时逆序释放。表中每个模块都可直接打开对应源码。

| 层级 | 模块 | 主要职责 |
| --- | --- | --- |
| L0 基础设施 | [事件](client/Assets/Scripts/HotPatch/Core/Event/EventManager.cs) · [状态机](client/Assets/Scripts/HotPatch/Core/Fsm/Common/FsmManager.cs) · [计时器](client/Assets/Scripts/HotPatch/Core/Timer/TimerManager.cs) | 按订阅者管理事件、记录状态路径、调度延时和循环任务 |
| L0 基础设施 | [资源](client/Assets/Scripts/HotPatch/Core/Resource/ResourceManager.cs) · [对象池](client/Assets/Scripts/HotPatch/Core/ObjectPool/ObjectPoolManager.cs) | 管理资源句柄、预加载与实例释放，复用 C# 对象和 GameObject |
| L0 基础设施 | [HTTP](client/Assets/Scripts/HotPatch/Core/Http/HttpManager.cs) · [文件下载](client/Assets/Scripts/HotPatch/Core/Download/DownloadManager.cs) | 发送异步请求、限制并发、取消下载 |
| L1 运行环境 | [画质](client/Assets/Scripts/HotPatch/Core/Quality/QualityManager.cs) · [输入](client/Assets/Scripts/HotPatch/Core/Input/InputManager.cs) | 选择画质档位、控制渲染比例与帧率，通过输入上下文和阻断器决定哪些操作可用 |
| L2 数据 | [配表](client/Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.cs) · [本地化](client/Assets/Scripts/HotPatch/Core/Localization/LocalizationManager.cs) | 加载 Luban 导出的 JSON，按语言切换文本与字体 |
| L3 表现与通信 | [场景](client/Assets/Scripts/HotPatch/Core/Scene/ScenesManager.cs) · [UI](client/Assets/Scripts/HotPatch/Core/UI/UIManager.cs) · [网络](client/Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs) | 单场景与叠加加载、页面导航与浮层、Fantasy 长连接和重连 |
| L4 业务 | [控制器](client/Assets/Scripts/HotPatch/Core/Controller/ControllerManager.cs) · [公告](client/Assets/Scripts/HotPatch/Core/Announcement/AnnouncementManager.cs) | 管理 Model、Service 和 Controller 的生命周期，协调公告准备与展示 |

## 业务示例

| 运行中的公告界面 | ClanGUI 的绑定配置 |
| :---: | :---: |
| <img src="docs/images/announcement.png" height="348" alt="Unity 运行时公告面板，包含分类、公告列表和图文详情"> | <img src="docs/images/clan-gui-binding.png" height="348" alt="Unity Inspector 中展开的 BtnSearch，引用 Search 节点的 UIButton"> |
| [切换公告后如何避免旧图覆盖新图？](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/AnnouncementUIModule.cs#L149-L162) | [移动搜索按钮后，代码如何跟着更新？](#预制体绑定与构建) |

### 一条公告从加载到已读

1. **准备数据。** [AnnouncementModel](client/Assets/Scripts/HotPatch/GamePlay/Model/Announcement/AnnouncementModel.cs) 通过 [AnnouncementService](client/Assets/Scripts/HotPatch/GamePlay/Service/Announcement/AnnouncementService.cs) 准备公告数据，界面从 Model 读取当前分类和列表。
2. **处理异步返回。** 用户从公告 A 切到 B 时，A 的图片可能更晚返回。[AnnouncementUIModule](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/AnnouncementUIModule.cs#L149-L162) 在 `await` 后检查界面是否仍显示、选中 ID 是否一致。两项都满足才应用图片并标记已读。
3. **更新红点。** [AnnouncementRedDotModule](client/Assets/Scripts/HotPatch/GamePlay/Model/RedDot/AnnouncementRedDotModule.cs) 监听已读事件，按分类和公告 ID 更新叶子节点。[RedDotCtrl](client/Assets/Scripts/HotPatch/Core/RedDot/RedDotCtrl.cs) 汇总变化，在 `LateUpdate` 阶段集中通知绑定控件。

### 界面、数据与跨场景流程如何分工

更换头像时，[UIModule](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/PlayerProfileSettingsUIModule.cs) 把用户选择交给 [PlayerModel](client/Assets/Scripts/HotPatch/GamePlay/Model/Login/PlayerModel.cs)，由 Model 调用 [PlayerService](client/Assets/Scripts/HotPatch/GamePlay/Service/Login/PlayerService.cs)。收到响应后，Service 会复核当前连接、会话 ID 和登录状态，防止旧会话的结果覆盖新数据。Model 更新玩家快照后广播事件，[大厅](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LobbyUIModule.cs)和[个人资料页](client/Assets/Scripts/HotPatch/GamePlay/UI/UIModule/PlayerProfileUIModule.cs)各自刷新。

跨界面的操作由 Controller 协调。例如 [JumpCtrl](client/Assets/Scripts/HotPatch/Core/Jump/JumpCtrl.cs) 根据[跳转配置与处理器](client/Assets/Scripts/HotPatch/GamePlay/Jump/JumpRegistry.cs)选择目标，[LogoutController](client/Assets/Scripts/HotPatch/GamePlay/Controller/LogoutController.cs) 负责断开连接、重新加载场景并重建游戏上下文。

## 工程设计

### 导航和资源生命周期

| 场景 | 框架处理方式 |
| --- | --- |
| 新页面加载失败 | [UINavigator](client/Assets/Scripts/HotPatch/Core/UI/Navigation/UINavigator.cs#L200-L235) 串行处理导航请求。先计算[栈变化](client/Assets/Scripts/HotPatch/Core/UI/Navigation/UIStack.cs)，加载成功并刷新显示后再提交。失败时释放未打开的页面，保留原栈。 |
| 加载遮罩遇到返回操作 | [独立浮层](client/Assets/Scripts/HotPatch/Core/UI/Runtime/UIOverlayManager.cs)不占用页面栈。存在阻断输入的浮层时，导航器暂不执行返回。 |
| 关闭弹窗后立即重开 | [UIModulePool](client/Assets/Scripts/HotPatch/Core/UI/Runtime/UIModulePool.cs) 按模块策略回收实例，复用时撤销之前的销毁计时器。 |
| 两个异步请求加载同一资源 | [ResourceRegistry](client/Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceRegistry.cs#L57-L121) 按包名和地址登记引用。加载完成后再次查表，释放多余句柄。最后一个引用释放时归还底层句柄。 |

### 预制体绑定与构建

[ClanGUI](client/Assets/GameRes/Art/Prefabs/UI/GUI/ClanGUI.prefab) 上的 [GUIBinding](client/Assets/Scripts/HotPatch/Core/UI/View/GUIBinding.cs) 保存节点和组件引用。美术调整节点层级后，[生成器](client/Assets/Scripts/Editor/UI/Gui/GuiIndexBindingGenerator.cs) 在保存预制体时重新计算相对路径。只调整颜色或尺寸时，生成内容不变就跳过脚本写入。

运行时仍通过 [ClanGUI.cs](client/Assets/Scripts/HotPatch/GamePlay/UI/GUI/ClanGUI.cs) 中的路径获取组件，因此层级与生成代码同时变化时，需要配套发布 `Res` 和 `DLL`。

```csharp
BtnSearch = Transform.FindComponent<Button>("Main/Middle/Search");
```

构建前校验绑定，使用 Scriptable Build Pipeline 打包时剔除编辑器组件及脚本引用。此前在 Unity 6000.4.2f1 编辑器中加载 Windows x64 构建的 `Res` 包，检查 **450 个 UI 预制体**及其非激活子节点，未发现残留的 `GUIBinding` 或 `Missing Script`。[查看验证步骤与适用范围](docs/GettingStarted.md#检查路径同步和打包结果)

## 编辑器工具

| 开发任务 | 工具入口 |
| --- | --- |
| 设计状态切换，检查配置与文本 | [状态图编辑器](client/Assets/Scripts/Editor/Fsm/FsmGraphWindow.cs) · [Luban 配表编辑器](client/Assets/Scripts/Editor/Luban/LubanEditorWindow.cs) · [本地化调试](client/Assets/Scripts/Editor/Localization/LocalizationDebugWindow.cs) |
| 查看已加载资源与对象复用记录 | [资源管理器](client/Assets/Scripts/Editor/Resource/ResourceDebugWindow.cs) · [资源引用查询](client/Assets/Scripts/Editor/Resource/AssetReferenceWindow.cs) · [对象池管理器](client/Assets/Scripts/Editor/ObjectPool/ObjectPoolDebugWindow.cs) |
| 排查重复回调和未清理的任务 | [事件管理器](client/Assets/Scripts/Editor/Event/EventManagerDebugWindow.cs) · [定时器管理器](client/Assets/Scripts/Editor/Timer/TimerManagerDebugWindow.cs) |
| 制作界面和检查运行状态 | [图集构建](client/Assets/Scripts/Editor/UI/BuildAtlas/BuildAltasWindow.cs) · [绑定面板](client/Assets/Scripts/Editor/UI/Gui/GUIBindingEditor.cs) · [运行时调试器](client/Assets/Scripts/ThirdParty/GameDebugger/Framework/DebuggerManager.Register.cs) |

## 运行体验

1. 用 Unity [6000.4.2f1](client/ProjectSettings/ProjectVersion.txt) 打开 `client/`，等待依赖导入完成。将 [PatchSettings](client/Assets/Resources/PatchSettings/PatchSettings.asset) 的服务器类型设为 `Editor`，使用本地模拟资源。
2. 点击工具栏 **开始游戏** 直达 [GameApp](client/Assets/GameRes/Art/Scenes/GameApp.unity)，查看登录界面和公告。想跟踪资源包初始化时，打开 [Launcher](client/Assets/Resources/Scene/Launcher.unity) 再按 Play。
3. 运行中打开 **游戏框架 → 资源 → 资源管理器**，对照公告打开、切换和关闭前后的资源引用。退出运行后可打开 `ClanGUI` 预制体，展开 `GUIBinding` 查看搜索按钮的绑定。

登录并体验大厅与玩家存档时，再按[本地联调指南](docs/GettingStarted.md#快速开始)启动 Debug Gate 和 MongoDB。

[客户端技术文档](client/README.md) · [开发指南](docs/GettingStarted.md) · [配表与协议](docs/GettingStarted.md#配表与协议) · [构建与发布](docs/GettingStarted.md#构建与发布) · [第三方依赖](client/Packages/manifest.json)
