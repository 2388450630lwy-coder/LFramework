# 双端网络基础设计规格

> 日期：2026-11-10
>
> 状态：已批准；尚未实施
>
> 代码基线：`main`，`c4c2c0f`
>
> 关联计划：设计批准后生成 `docs/superpowers/plans/2026-11-10-network-foundation.md`
>
> 本次交付仅为设计与开发计划，不执行实现、提交或推送。

## 1. 设计原因

### 1.1 背景与目标

当前客户端已经接入 Fantasy 初始化、Gate TCP 连接、RPC 结果与超时处理，以及演示登录。共享协议具备双端导出工具。网络基础仍缺少心跳挂接、对外连接状态、主动断开/重连、移动端暂停处理、单请求取消，以及业务可使用的单向发送/推送接入示例。服务端配置了 8000ms 空闲超时，客户端目前没有启动心跳。

本期目标是形成可配置、可持续连接、能正确终止、可验证的双端 TCP 网络基础。覆盖 Unity Editor、Windows、Android 和 iOS；保留现有 RPC 调用方式。账号认证、Token、登录 UI 和业务数据恢复明确不在范围内。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 底层网络 | 保留 Fantasy 的 TCP、序列化、线上 RPC ID 与匹配 | 这些能力已经接入，重复实现会制造两套协议与资源生命周期。 |
| 网络初始化 | 初始化运行时与连接 Gate 分开；取消 `OnInit` 内自动建连 | 支持在第一次连接前设置地址；避免启动即连接固定本机地址。现有 `RpcHelper` 按需建连行为保留。 |
| 状态边界 | 传输状态独立于认证状态 | TCP Connected 不代表账号已认证，网络层不引用 LoginModel/LoginService。 |
| 心跳 | 挂接 Fantasy `SessionHeartbeatComponent` | 现成组件具备保活、超时关闭会话与延迟采样；不增加自定义 Ping 协议。 |
| 重连 | 提供显式接口，默认手动 | 上层控制是否重新连接；不暗中重新登录、不重发旧 RPC。 |
| 移动端暂停 | `OnApplicationPause(true)` 主动断开；恢复只通知 | 不依赖后台线程/计时器持续运行，不承诺 OS 挂起后的保活。失焦不等同暂停。 |
| RPC 取消 | 增加可选 CancellationToken，取消仅影响本地等待 | 窗口关闭或上层流程结束可以停止等待；不恢复已删除的 Controller Token 字段。 |
| 超时资源边界 | 保留原生回调消费；回复到达或 Session 销毁时结束原生等待 | 当前 Session.Call 没有公开的单请求取消接口。不反射修改 RequestCallback，也不因一次 RPC 超时断开全部请求。 |
| 消息推送 | Fantasy Handler 转为项目自有数据事件 | 不增加第二套反射消息分发；避免把池化协议对象传给长生命周期订阅者。 |
| 配置与诊断 | 小型连接配置、日志和只读快照 | 暂不建设配置中心、协议抓包平台或编辑器窗口。 |
| 双端版本 | 固定已恢复验证的 Fantasy-Net 2026.1.2003 | 客户端已固定同版本，服务端 Entity/Hotfix 仍使用 `*`；先消除非预期漂移，不升级依赖。 |

### 1.3 边界

| 本期负责 | 本期不负责 |
|----------|------------|
| 客户端连接参数与 Gate 配置校验 | 账号/密码验证、注册、Token 颁发与刷新 |
| 建连、断开、显式重连、状态事件 | 自动重连、自动登录、会话续期 |
| 原生心跳、失联检测、暂停断开 | 后台常驻保活、WebGL、WebSocket、KCP |
| RPC 超时、取消、断线与销毁清理 | 自动重发、请求持久化、服务端执行撤销、幂等业务 |
| 单向发送、服务端推送联调链路 | 真实业务消息、登录 UI 和其他业务 Model 改造 |
| 日志、只读统计、回归与真机验收 | 多连接池、多网关调度、通用重试/消息总线框架 |
| 最小 Gate 联调 Handler 与共享诊断协议 | 数据库、风控、生产认证或业务恢复 |

### 1.4 当前依据

下列文件为已检查的代码与资料；已有 DevRecord 部分描述落后于源码，以源码为准。

- [客户端网络管理器](../../../Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs)
- [RPC 调用管理](../../../Assets/Scripts/HotPatch/Core/Network/RpcCaller.cs)
- [现有配置](../../../Assets/Scripts/HotPatch/Core/Network/NetworkGateSettings.cs)
- [网络模块记录](../../../DevRecord/NetWorkManager.md)
- [生命周期记录](../../../DevRecord/GameCore.md)
- [HybridCLR 发布链路](../../../DevRecord/HybridCLR.md)
- [服务端配置](../../../../Server/Entity/Fantasy.config)：当前空闲超时 8000ms，检查间隔 5000ms。
- [演示登录 Handler](../../../../Server/Hotfix/Network/C2G_LoginHandler.cs)：仅检查非空并生成字符串 Token，本期不将其扩展成认证。
- [协议源目录](../../../../Tools/NetworkProtocol/Outer/)、[导出配置](../../../../Tools/ProtocolExportTool/ExporterSettings.json)、[导出脚本](../../../../Tools/export-protocol.bat)。
- Fantasy 2026.1.2003：已检查 Scene.Connect、Session.Call/Dispose、UnitySessionHeartbeatComponent。当前手动 Scene.Connect 不自动挂接心跳。
- 当前 Editor 工程已有 NUnit 与 Unity Test Runner 引用，可沿用编辑器测试环境，不为测试拆分运行时程序集。

## 2. 问答记录

| 顺序 | 问题摘要 | 选项与用户选择 |
|------|----------|----------------|
| 1 | 制定计划采用什么流程？ | 完整流程 / 仅设计 / 直接给计划；选择「Superpowers 完整流程」。 |
| 2 | 是否按稳定性、消息、会话恢复分阶段？ | 认可 / 仅聚焦网络基础 / 调整；选择「仅聚焦网络基础」。 |
| 3 | 是否包含服务端与共享协议？ | 客户端＋最小联调配套 / 仅客户端 / 双端网络基础；选择「双端网络基础」。 |
| 4 | 目标平台？ | 桌面＋移动 TCP / 仅桌面 TCP / 同时支持 WebGL；选择「桌面＋移动端 TCP」。 |
| 5 | 断线后如何重连？ | 提供接口默认手动 / 有限自动重连 / 暂不做；选择「提供接口，默认手动」。 |
| 6 | 移动端暂停策略？ | 暂停断开、恢复手动重连 / 保留连接、恢复检测；选择「暂停断开，恢复手动重连」。 |
| 7 | 是否进入设计文档？ | 确认生成设计规格 / 调整；选择「确认，生成设计规格」。 |

工作约束：本轮只形成设计和开发计划。当前会话未提供 writing-plans 插件入口，用户已在最终范围确认中获知将按项目规范手工编写同等结构的计划；不执行实现。

## 3. 设计规格

### 3.1 分层与数据流

- `NetWorkManager`：运行时初始化、连接配置、唯一当前会话、状态迁移、主动断开/重连、心跳和暂停入口。
- `RpcCaller`：本地请求编号、待处理调用、超时/取消、响应结果转换。线上 ID 和响应匹配仍归 Fantasy。
- `RpcHelper`：保留现有四个调用名称与按需连接行为，将超时/取消参数传到下层。
- `RpcExtensions`：面向已经连接的 NetWorkManager 调用，不隐式启动另一套连接逻辑。
- 客户端消息 Handler：在当前会话内消费推送，复制必要标量后广播项目事件；不直接控制 UI。
- Gate：使用 Fantasy 原生会话/心跳调度，提供受开发开关限制的诊断消息处理。

数据流：业务调用 → RpcHelper/网络门面 → 当前 Fantasy Session → Gate；推送 → Fantasy Handler → 项目自有值事件 → 上层订阅者。认证不在上述传输层中出现。

### 3.2 连接状态与事件

`NetworkConnectionState` 包含 `Uninitialized`、`Initializing`、`Disconnected`、`Connecting`、`Connected`、`Disposed`。

- 初始化成功进入 Disconnected；初始化失败也进入 Disconnected，但状态事件明确原因，EnsureFantasyReadyAsync 返回 false。首次初始化失败后允许下一次显式 Connect 发起一次受控重新初始化；并发调用共享该次任务，不无限重试。
- 同一时刻最多一个实际建连任务。多个 Connect 等待者共享连接结果；一个等待者取消，不取消其他等待者共享的建连。
- 显式 Disconnect、暂停、Release 必须终止当前连接尝试，该次所有连接等待者均以 OperationCanceledException 结束；单个等待者自己的令牌取消只影响自己。
- 连接超时、连接失败、初始化失败，或未连接成功就发生非主动网络关闭，ConnectGateAsync 返回 false；已暂停时所有 Connect/Reconnect 入口也返回 false，且不创建 Session。已释放后新调用抛 ObjectDisposedException；Disconnect 本身仍幂等。
- 连接成功、失败、断开只允许当前尝试修改当前会话。失效尝试返回的 Session/Scene 必须释放；不能在 Release 后恢复引用或发布 Connected。
- `IsConnected` 同时检查状态、Session 非空及 Session 未销毁。
- 主动断开、重复断开、重复释放均幂等。

`NetworkStateChangedEvent` 携带前后状态及原因；原因至少区分初始化失败、连接失败、连接丢失、手动断开、应用暂停和关闭。原生回调无法可靠区分的远端关闭与心跳超时统一记录为连接丢失，不捏造更精确的原因。

`ApplicationPausedChangedEvent` 传递真实暂停/恢复信息。网络事件在主线程发布；EventManager 已先于 NetWorkManager 初始化、后于其释放，无需更改 Manager 分层顺序。

### 3.3 配置

将 NetworkGateSettings 从固定常量门面扩展为可传入的连接配置快照，保留当前常量默认值，避免影响已有调用。通过 `NetWorkManager.Configure(settings)` 在连接前设置，连接中/已连接/已释放时拒绝替换；切换环境先显式断开再配置。

| 配置项 | 默认值 / 规则 |
|--------|----------------|
| RemoteAddress | `127.0.0.1:20000`；外部填写可达地址，不在代码中杜撰测试/正式域名。 |
| ConnectTimeoutMs | 5000ms。 |
| RpcTimeoutSeconds | 10 秒；单次调用可以覆盖。 |
| HeartbeatIntervalMs | 2000ms。 |
| HeartbeatTimeoutMs | 5000ms，作为原生 Start 的 timeOut 参数。 |
| HeartbeatCheckIntervalMs | 1000ms。 |
| ProtocolLogging | 默认关闭；只能记录允许的元信息，不能默认输出完整协议 JSON。 |

在配置入口校验地址和正数时间参数，内部不层层重复校验。Fantasy 心跳的实际 TimeOut 为 interval + timeOut，以上默认值对应约 7000ms，再叠加最多一个检查周期；验收不能把 5000ms 参数误当成精确断线期限。

服务端保留 Fantasy.config 为唯一基础网络配置源，检查 TCP、端口、maxMessageSize、空闲超时与检查间隔。8000ms 空闲超时必须大于正常心跳间隔，现场环境可以显式调大；不引入第二份运行时服务器地址配置中心。

### 3.4 对外能力与兼容性

- 保留 EnsureFantasyReadyAsync、ConnectGateAsync 及现有 RpcHelper 调用名称。
- 新增 Configure、Disconnect、ReconnectGateAsync、传输状态与诊断快照访问。
- ReconnectGateAsync 先结束旧会话及旧 RPC，再使用当前配置建立新会话；没有认证恢复、没有请求重发。
- RpcCaller、RpcHelper、RpcExtensions 的调用参数在现有 timeoutSeconds 之后添加可选 CancellationToken；保持当前源码调用兼容。本期不承诺预编译外部程序集的二进制兼容。
- 新增单向发送入口 `Send<TMessage>`，明确要求已经连接；不为发送自动建连或排队。普通消息与 RPC 请求分清，不允许通过该入口绕过 RPC 管理发送 IRequest。
- 配置、连接、发送等操作在 Unity 主线程使用，不承诺 Session 的跨线程调用支持。

### 3.5 心跳与暂停生命周期

连接成功后，在当前 Session 上挂接并启动原生 SessionHeartbeatComponent；重复回调不能重复创建组件。断开/释放时通过 Session 生命周期释放心跳及定时器。不得额外运行一套业务 Ping 定时器。

补充真实暂停信号的转发链：GameInit → GameCenter → GameContext → SingleTool → SingleCase.OnApplicationPause → NetWorkManager。保留已有焦点信号，不把 OnApplicationFocus(false) 当作暂停。

- Pause(true)：先标记应用已暂停，拒绝所有显式 Connect/Reconnect 和 RpcHelper 按需建连入口，然后结束连接尝试、取消本地待处理请求、关闭 Session，发布暂停状态与必要的断开事件。新的 Connect/Reconnect 返回 false；RpcHelper 的结果入口返回离线结果、抛异常入口沿用现有离线异常契约。
- Pause(false)：解除暂停标记，发布恢复事件，保持 Disconnected；不自动建立连接。之后只有新的显式连接或新的上层 RPC 调用才可按既有门面策略建连。
- 单纯失焦：不主动断开。
- Release：禁止新调用，结束连接尝试和所有本地等待，关闭 Session/Scene；正在完成的异步初始化结果不得复活管理器。

### 3.6 RPC 与对象所有权

| 情况 | 本地行为 | 原生请求与响应 |
|------|----------|----------------|
| 成功 | 返回 RpcResult/响应 | 成功响应由调用方 Dispose。 |
| 业务错误 | WithResult 返回失败；抛异常入口抛 RpcException | RPC 层先释放错误响应。 |
| 类型不匹配/非法空响应 | 确定结束并报告协议错误 | 存在响应对象时由 RPC 层释放。 |
| 连接失败/未连接/已暂停 | 保持现有离线结果契约；已连接扩展入口给出明确不可用错误 | 不发送请求。 |
| 单请求超时 | 移除本地 pending，抛 TimeoutException | 不关闭整个 Session；迟到响应被消费并释放。 |
| 主动取消 | 移除本地 pending，抛 OperationCanceledException | 不撤销服务端执行；迟到响应被消费并释放。 |
| 主动断开/暂停/销毁/连接丢失 | 对应会话已有 RPC 均以 OperationCanceledException 结束，包括 WithResult 入口，不伪装成业务失败结果 | Session 销毁终结原生等待；不得转移到新 Session。 |
| Session 尚未销毁时的发送/传输异常 | 两类入口均传播实际异常 | 按原生 Call 的异常收尾，不吞掉或改写为 ErrorCode=0。 |

取消令牌覆盖等待连接与等待响应。超时参数仍只限制已进入 RPC 阶段的响应等待；连接超时独立计算。取消在发送前检查，等待期间由主线程 Update 检查令牌，不在任意线程的取消回调中操作 pending 字典。等待中的单请求取消最迟在下一次网络 Update 被观察；暂停/关闭走确定清理路径，不等待下一帧。

本地编号递增不复用，不能当作线上 Fantasy RpcId。客户端超时/取消不代表服务端未执行；不自动重发任何请求。

**已知依赖限制：** 当前原生 Session.Call 未暴露单请求删除接口。即使本地调用已经结束，原生回调及消费它的等待状态仍可能保留至响应到达或 Session 销毁。健康连接上服务端长期不回复时，这个限制仍存在。本期不把它宣称为“即时释放全部资源”，不使用反射或直接修改 PackageCache 规避。

### 3.7 单向消息与双端联调协议

新增独立的 `Tools/NetworkProtocol/Outer/NetworkDiagnostics.proto`，不改动现有登录消息。诊断协议只用于验证基础链路：

- `C2G_NetworkProbe / G2C_NetworkProbe`：回显 Sequence 与小型 Payload，验证 RPC 与元信息。
- `C2G_NetworkNotify`：普通单向消息，验证无 RPC 等待的发送。
- `G2C_NetworkPush`：回显 Sequence 与 Payload，验证客户端推送 Handler 与项目事件。
- 诊断 RPC/单向消息均可在开发环境触发一次对应推送；测试按 Sequence 匹配，不依赖响应与推送的到达顺序。

诊断 Handler 仅在服务端 Debug 构建并以现有 Develop 模式运行时开放；非开发环境返回明确的功能不可用业务错误或忽略普通诊断消息，不执行推送。Payload 限制为 256 个字符，不提供任意延迟、任意广播或故障注入远程入口。服务端模式判断复用 `ProgramDefine.RuntimeMode == ProcessMode.Develop`，不新增环境配置框架。

客户端推送 Handler 只接受当前 Session 的消息；从协议对象复制 Sequence/Payload 到自有事件后按 Fantasy Handler 生命周期归还协议对象。不将原始池化消息存到事件、Model 或等待中的任务中。测试验证不重复归还，按原生 Handler 所有权约定执行。

协议只能修改源文件并运行现有导出工具，提交工具生成的双端文件与 OpCode.Cache；不得手写生成文件或复用既有协议号。

### 3.8 基础诊断与服务端配套

客户端只读快照包括当前传输状态、暂停标记、当前环境地址、当前会话标识、本地 pending 数量、累计成功/业务失败/超时/取消数量，以及可用时的原生延迟采样。原生 PingMilliseconds 按其实现是平滑后的约半 RTT，不标成完整 RTT。

日志包含操作、状态、地址、会话/本地请求编号、协议号和耗时。不得记录账号密码、Token、完整 Payload；默认不启用 Fantasy 完整消息 JSON 输出。会话结束后快照不能继续显示为 Connected 或保留上一会话的活跃 pending。

服务端完成：固定 Entity/Hotfix 的 Fantasy-Net 2026.1.2003 依赖、核对并记录 Gate 配置、添加诊断 Handler、记录开发联调所需的会话与消息元信息。当前 StartServer.bat 仅在 EXE 不存在时编译，改了代码后仍可能启动旧 EXE；本期将其调整为启动前显式构建当前源码，并保留端口占用检测及失败退出，不启动第二个 Gate。

### 3.9 拟涉及的文件

以下是实施范围，不代表文件已创建。

| 区域 | 路径/职责 |
|------|-----------|
| 客户端网络 | `Assets/Scripts/HotPatch/Core/Network/NetWorkManager.cs`、`NetworkGateSettings.cs`、`RpcCaller.cs`、`RpcHelper.cs`、`RpcExtensions.cs`；新增连接状态、状态/暂停事件与只读快照类型。 |
| 生命周期 | `Assets/Scripts/HotPatch/Core/Common/GameInit.cs`、`GameCenter.cs`、`GameContext.cs`、`SingleTool.cs`、`SingleCase.cs`，只添加暂停转发。 |
| 客户端推送 | `Assets/Scripts/HotPatch/Network/Handler/` 下添加诊断推送 Handler 与自有值事件。 |
| 共享协议源 | `../Tools/NetworkProtocol/Outer/NetworkDiagnostics.proto`、工具维护的 `OpCode.Cache`。 |
| 生成协议 | 客户端 `Network/Generate/NetworkProtocol/`、服务端 `Entity/Generate/NetworkProtocol/`，仅工具产出。 |
| Gate | `../Server/Hotfix/Network/` 诊断 Handler、`../Server/Entity/Fantasy.config` 必要配置、Entity/Hotfix 的 csproj、`../Server/StartServer.bat`。 |
| 自动化测试 | `Assets/Scripts/Editor/Network/Tests/`，沿用当前 Editor 的 NUnit/Test Runner 引用，测试真实 RPC/网络门面实现；只替代网络传输边界，不复制生产逻辑，不为此拆运行时 asmdef。 |
| 验收资料 | `DevRecord/NetWorkManager.md`；必要时同步 `DevRecord/GameCore.md` 的暂停转发说明，保留历史开发记录。 |

不计划修改 GameController、LoginModel、LoginService、LoginUIModule，不升级网络库、不直接修改 Library/PackageCache、obj 或打包产物。

### 3.10 阶段与验收

| 阶段 | 交付 | 验收依据 |
|------|------|----------|
| M1 配置与连接生命周期 | 可配置地址、明确状态、主动断开/显式重连、异步收尾、固定双端依赖 | 并发连接共享一次实际建连；连接中断开/退出后没有悬挂等待或旧回调恢复状态；切换环境先断开。 |
| M2 心跳与暂停 | 原生心跳、空闲保活、失联关闭、真实 Pause 信号 | 空闲 60 秒不因 Gate 空闲检测被关闭；停止 Gate/断网后终结连接；暂停断开、恢复不自动建连；单纯失焦不断开。 |
| M3 RPC 生命周期 | 可选取消、失败契约、所有权与诊断计数 | 发送前取消、等待连接取消、等待响应取消、超时、断线、销毁、错类型和迟到响应都确定结束；单请求取消不影响其他调用。 |
| M4 发送/推送闭环 | 最小诊断协议、Gate Handler、客户端 Send/推送事件 | 单向发送不创建 RPC pending；RPC 回显与推送 Sequence 一致；断线后的旧会话消息不进入当前事件；非开发环境不执行诊断处理。 |
| M5 交付验证 | 自动化回归、联调清单、日志快照、真机/热更记录与文档 | 双端编译成功；Test Runner 通过；Windows 与 Android/iOS 按目标设备实测；IL2CPP/HybridCLR 下实际完成连接、心跳、RPC、推送与暂停循环。未实测的平台明确标记未验证。 |

每阶段先添加/更新与行为对应的测试，再修改实现，再执行最小相关构建与测试。既有 RPC 验证结果只能作为基线，不替代本次回归。

客户端使用 Unity 重新生成后包含当前源文件的工程进行编译；服务端构建 Server.sln；协议生成后检查双端与缓存的一致性。对实际改动执行 git diff --check，第三方已有警告与本次新增问题分开记录。

### 3.11 范围外与后续

本期不自动实现认证、Token、登录 UI、业务 Model 数据恢复、自动重连、RPC 自动重发、TLS/WSS 或多网关。当前演示登录在离线/取消时的业务状态收尾不随本期基础层自动修复，作为独立业务接入任务记录。

若未来需要在健康连接上即时删除原生单请求回调，须先评估 Fantasy 的受支持扩展或上游 API；属于独立依赖适配工作，不能在本期隐式承诺。若面向非可信公网发布，还需另行制定传输安全与认证方案，本计划不把当前 TCP 演示链路宣称为可直接上线的完整网络安全方案。
