# 登录、断线重连与登出设计

2026-11-27 · 设计文档已审阅通过 · [实现计划](../plans/2026-11-27-session-lifecycle.md)

## 1. 设计原因

玩家在登录页和大厅之间切换时，运行时只应有一个已加载的业务场景。登录成功后需要保留刚建立的会话；主动退出账号时需要释放整个客户端会话；意外断线则需要在原大厅恢复同一账号。

| 决策 | 选择 | 原因 |
| --- | --- | --- |
| 场景所有权 | 由 YooAsset 以 Unity 的 Single 模式加载 GameApp 或 Lobby | Unity 在替换场景时卸载上一个场景，可避免旧场景中的相机和对象继续运行。 |
| 登出边界 | 由 LogoutController 编排，沿用 GameCenter 的释放和启动路径 | GameContext 已登记全部游戏 Manager，SingleTool 已实现逆序释放。以后新增的 Manager 也能随上下文重建。 |
| 重连完成条件 | 同一账号重新认证成功，且玩家快照已应用 | 连接到网关只恢复传输；现有登录响应还提供本次会话令牌、玩家资料和物品。 |
| 重连交互 | 保留大厅，显示旋转图标和「正在连接...」，持续自动重试 | 玩家能看到连接状态，重复的断线通知和退出点击都不会启动另一套会话流程。 |

游戏 Manager 的重启边界是 GameContext。Patch 和 YooAsset 的资源包初始化属于应用启动层。数据清理覆盖当前客户端会话、玩家运行时数据和上次登录账号；服务器存档及设备级语言等设置具有独立生命周期。

现有入口及依据见 [GameCenter](../../../Assets/Scripts/HotPatch/Core/Common/GameCenter.cs)、[GameContext](../../../Assets/Scripts/HotPatch/Core/Common/GameContext.cs)、[SingleTool](../../../Assets/Scripts/HotPatch/Core/Common/SingleTool.cs)、[网络管理器](../../../Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs) 和[服务端登录处理](../../../../Server/Hotfix/Network/C2G_LoginHandler.cs)。

## 2. 问答记录

| 步骤 | 问题与选项 | 用户选择 |
| --- | --- | --- |
| 工作流 | 直接实现，或先确认设计 | 使用 superpowers，先确认设计。 |
| 总体方向 | 认可单场景切换与 GameCenter 重启，或调整 | 认可，进入细节确认。 |
| 意外断线 | 留在 Lobby，或回 GameApp 重启 | 留在 Lobby，仅主动登出触发重启。 |
| 首次汇总 | 确认方案，或补充需求 | 补充断线时的 loading 图标和「正在连接...」文本。 |
| 重试与退出 | 三次后给出重试和退出，或持续重试并允许退出 | 用户修订为**持续自动重试，重连期间点击退出登录无效**。 |
| 最终汇总 | 写入设计文档，或调整 | 确认，写入设计文档。 |

## 3. 设计规格

### 场景和框架生命周期

| 时机 | 场景、会话与界面 |
| --- | --- |
| 启动 | Patch 进入 GameApp。GameInit 创建 GameCenter，正常执行 Manager 初始化和加载队列，完成后打开登录页。 |
| 首次登录成功 | 应用认证结果，单场景加载 Lobby，进入成功后打开大厅。保留 GameCenter、网络连接及玩家数据。 |
| Lobby 意外断线 | 立即进入重连状态，使旧连接和令牌失效，清理失效的玩家快照。保留本次重新认证所需的账号标识。维持当前 Lobby 和 GameCenter。 |
| 重连成功 | 应用同一账号的新令牌、玩家资料和物品快照，再关闭提示并恢复操作。 |
| 在线主动登出 | 先标记正在登出，再清理本机会话、玩家数据及记住的账号，断开连接。以 Single 模式进入 GameApp。进入 GameApp 后，常驻 GameInit 释放旧 GameCenter，创建新 GameCenter。新启动队列显示登录页。 |

**场景与入口对象。** ScenesManager 提供单场景切换入口，同一时间只允许一次切换；登录和登出入口统一走 Single。框架保留 Additive 入口，供显式附加加载使用。Lobby 拥有大厅所需的相机。AppDelegate、GameSDK 和调试器各自作为根节点常驻。GameSDK 保留 Android 消息使用的对象名。再次加载 GameApp 时，各自的启动脚本销毁重复实例。原 GameInit 继续驱动重建后的 GameCenter，登录页由启动队列打开一次。

**模型、网络与界面。** LoginModel 维护登录、重连和登出状态，并通过 Service 发起认证。首次登录和重连共享认证及应用快照的逻辑，只有首次进入大厅才加载 Lobby。重连提示订阅会话状态，位于大厅及设置窗口上方，显示旋转图标和精确文本「正在连接...」。LogoutController 的公共退出入口也检查重连状态，确保按钮点击和其他入口均无效。

**重试和失败处理。** 每个会话最多运行一个重连循环。每轮建立连接、完成当前账号认证并接收玩家快照；临时网络或服务器故障时保留提示，间隔后继续，次数不限。若服务端明确拒绝凭据，或返回的玩家身份与本次恢复目标不符，则结束重连，提示玩家从设置退出并重新登录。应用暂停时停止发起请求，回到前台后继续。旧连接的迟到响应不能覆盖新快照。主动断开、框架释放和进程退出均终止旧任务，不能触发自动重连。首次认证失败留在登录页；登录后加载 Lobby 失败时，清理这次未完成的登录并允许重试。返回 GameApp 加载失败时提示玩家再次点击退出登录重试，并保留原 GameCenter。

**实现位置与接口。** 场景入口放在 Core/Scene 的 ScenesManager（拟用 LoadSingleAsync）。Core/Common 的 GameInit 和 GameCenter 管理上下文的持有、释放与创建。GamePlay/Controller 的 LogoutController.LogoutAsync 是主动登出的统一入口。账号恢复逻辑归 GamePlay/Model/Login 与 GamePlay/Service/Login，大厅提示归 GamePlay/UI，网络连接沿用 NetWorkManager。

**交付范围。** 本次覆盖现有登录协议下的客户端生命周期。项目现有服务端仅在 Debug 构建中接受编辑器测试登录，因此联调验收使用 Unity Editor 和 Debug 服务端。后续接入正式渠道认证时，可沿用相同的重连状态和快照完成条件。

### 验收标准

1. 从 GameApp 登录到 Lobby，Unity 已加载的业务场景数为 1，活动场景为 Lobby，GameCenter 实例一致，玩家数据可用。
2. 连续执行两轮登录与主动登出。每次登出后仅加载 GameApp，旧 Manager 各释放一次，新 Manager 各初始化一次。账号 B 登录后只能看到 B 的资料和背包，场内只有一套更新驱动与 UI 根节点，GameInit 保持同一实例。
3. 在大厅已打开设置时断网，立即出现旋转图标和「正在连接...」。连续点击退出，场景与 GameCenter 均保持不变。多次重连失败后仍持续重试，只有一个提示和一个重连循环。
4. 网关恢复、认证或数据同步尚未完成时，提示持续显示。新玩家快照应用后提示关闭，大厅无需重载，此后点击退出可正常返回 GameApp。
5. 重连中切后台再恢复，不会产生并发重试。主动登出导致的断开不会弹出重连提示。旧会话的响应无法回写到下一位玩家的模型。
