# MVCS Phase 0 设计规格

> 日期：2026-11-02
>
> 状态：主体已审阅，已同步用户确认的简化；本次交付设计与计划，不实施运行时代码
>
> 关联计划：[MVCS Phase 0 开发计划](../plans/2026-11-02-mvcs-phase0.md)

## 1. 设计原因

### 1.1 背景与目标

落实 DevRecord/MVSC-ECS.md 的 Phase 0，本文统一使用 MVCS 表示 Model、View、Controller、Service。
ControllerManager 是 MVCS 最外层入口，持有并初始化 Ctrl、Model、Service，复用现有 UI、事件、网络、输入和场景设施。
首期用现有 demo 自动登录验证 MVS，用可控 Ctrl 验证生命周期，ECS 后续接入。

当前 UIManager、NetWorkManager、ScenesManager 已实现，ControllerManager 只预留了枚举和注册注释。
LoginUIModule 直接处理网络请求，LoginGUI 尚无账号输入或登录按钮绑定；本次保留原有自动测试交互。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 最外层 | ControllerManager 统一拥有 Ctrl / Model / Service | 装配、运行和释放只有一个业务入口 |
| 注册 | RegisterModel<T>() / RegisterService<T>() / RegisterCtrl<T>(name) | 登记调用简单，无逐业务 new 或初始化 lambda |
| 初始化 | 注册即创建并 Init，Model → Service → Ctrl | 启动时登记即可完成装配，去掉工厂条目、冻结和第二轮创建 |
| 标识 | Ctrl 用 GameCtrlName；Model / Service 用类型 | 保留明确玩法 ID，数据和服务不用新增枚举 |
| 获取 | 统一 GetModel<T>() / GetService<T>() | 只返回已初始化对象，无需另设 Resolve API |
| Ctrl 周期 | Init 一次，Enter / Exit 多次，最终 Dispose | 实例可复用，场景资源按活动周期释放 |
| View | 沿用 GUI / UIModule，系统面板采用 MVS | 保留现有 UI 框架，登录无需增加 LoginController |
| 网络 | Service 直接复用 NetWorkManager.LoginAsync | 不新增网络适配对象或接口 |
| 登录响应 | Service 内立即复制 ErrorCode / Token，直接写 Model | 当前转换很小，无需独立 LoginHelper 或中间响应类型 |
| 事件 | Model 写入后由 Service 广播 | View 始终读取最新数据，Model 不依赖全局事件设施 |
| 范围 | 保留 GamePlay 目录、demo 自动登录，延后 ECS | 控制迁移范围，不批量重构其它业务 |

### 1.3 边界

| 模块 | 负责 | 边界 |
|------|------|------|
| GameContext | 全局 Manager 注册、驱动、逆序释放、业务就绪检查 | 不直接创建业务对象 |
| ControllerManager | 泛型注册、按序初始化、依赖获取、Ctrl 活动管理、统一释放 | 不承担登录等具体业务规则 |
| Ctrl | 模式编排、活动事件/输入、按需 Update | Init 不占用场景资源，不做实体逐帧仿真 |
| Model | 应用状态、纯规则、只读快照 | 不保存密码，不引用 Transform / UI / Fantasy Session |
| Service | 协议交互、响应复制、Model 写入与变更通知 | 不打开界面、不访问 ECS |
| GUI / UIModule | 界面表现、读 Model、调用 Service | 不解析协议、不管理共享业务对象生命周期 |

### 1.4 参考

- [原始 MVSC + ECS 设计](../../../DevRecord/MVSC-ECS.md)
- [GameCore](../../../DevRecord/GameCore.md)
- [UIManager](../../../DevRecord/UIManager.md)
- [EventManager](../../../DevRecord/EventManager.md)
- [NetWorkManager](../../../DevRecord/NetWorkManager.md)
- Assets/Scripts/HotPatch/Core/Common/GameContext.cs
- Assets/Scripts/HotPatch/Core/Common/GameEnum.cs
- Assets/Scripts/HotPatch/Core/Common/SingleCase.cs
- Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LoginUIModule.cs

## 2. 问答记录

| 顺序 | 问题摘要 | 选项 | 用户选择 |
|------|----------|------|----------|
| 1 | 是否启用项目 superpowers 工作流 | 使用工作流 / 直接给计划 | 使用工作流 |
| 2 | 首期基础、ControllerManager、登录样例、保留目录并延后 ECS | 认可 / 调整 | 认可，进入细节澄清 |
| 3 | Model / Service 的持有方式（初版） | 业务上下文 / 独立两个 Manager / Controller 自持 | 初选业务上下文；由第 8 项最新要求替代 |
| 4 | ControllerManager 范围 | 基础生命周期与 Update / 加模式互斥 / 加场景自动绑定 | 基础生命周期与 Update |
| 5 | 登录样例交互范围 | 保留 demo 自动测试 / 增加正式输入与按钮 | 保留自动测试，只迁移分层 |
| 6 | 最终方案及计划生成方式 | 确认并直接编写计划 / 调整 / 停在设计 | 确认方案，允许直接编写计划 |
| 7 | 设计稿审阅 | 自由回复 | 先写入一些伪代码，查看核心调用方式 |
| 8 | 最外层及初始化归属 | 用户主动调整 | ControllerManager 最外层，Ctrl / Model / Service 都在其中初始化 |
| 9 | Ctrl 创建和活动时机 | 统一创建并 Init、按需 Enter / Exit / 初始化只注册工厂 | 统一创建并 Init，按需 Enter / Exit |
| 10 | 调整后的设计审阅 | 通过并生成开发计划 / 继续调整 | 通过，生成开发计划 |
| 11 | 初始化注册优化 | 用户主动补充 | 不逐项手写 new；GameEnum.cs 新增 GameCtrlName |
| 12 | GameCtrlName 范围 | Ctrl 用枚举、Model / Service 用类型 / 三者均用枚举 | Ctrl 用枚举，Model / Service 用类型 |
| 13 | 网络适配层必要性 | 用户询问能否移除 | 采用简化方案：移除独立适配对象与接口，Service 复用现有网络请求方法 |
| 14 | Model / Service 注册语法 | 用户要求简化 | RegisterModel<T>() / RegisterService<T>() 无需传入初始化 lambda |
| 15 | 进一步精简 | 注册即初始化 / 合并 Get 与 Resolve / Ctrl 无配置回调 / 移除登录 Helper 与中间响应类型 | 用户同意四项调整 |

本机未找到插件 `writing-plans` 技能。用户已明确允许：设计审阅通过后，由助手直接编写包含任务、文件、依赖和验收步骤的开发计划。
本次授权范围止于设计与计划，运行时代码实施与提交不包含在本次交付内。

## 3. 设计规格

### 3.1 注册即初始化

~~~csharp
private void RegisterModels()
{
    RegisterModel<LoginModel>();
}

private void RegisterServices()
{
    RegisterService<LoginService>();
}

private void RegisterCtrls()
{
    // 有实际玩法后在这里添加；预留枚举不自动创建玩法对象。
    // RegisterCtrl<HomeGameplayCtrl>(GameCtrlName.HomeGameplay);
}
~~~

- Manager.OnInit 依次调用 RegisterModels / RegisterServices / RegisterCtrls，每个 Register 内完成创建和 Init，全部成功后设置 IsReady。
- 无参构造保持轻量；创建仅在泛型工具内部 new T()，业务初始化逻辑放入统一生命周期契约。
- Model 实现 IGameModel.Init()；Service 实现 IGameService.Init(ControllerManager)。
- Ctrl 实现 GameController.OnInit()，从所属 Manager 获取依赖，RegisterCtrl 不接受配置回调。
- 不保存待创建工厂、不实现登记冻结、不提供 CreateAndInitAll，不增加依赖扫描或自动拓扑排序。
- 初始装配只能通过 Manager 私有 Register 方法进行；业务运行期间不开放注册。
- 不增加 GameBusinessContext、ModelManager、ServiceManager 或另一层全局容器。

#### 简单注册工具

Model / Service 各持有一个内部 BusinessObjectRegistry；Ctrl 使用 ControllerRegistry。
工具仅需要类型/枚举索引、已成功初始化对象和所有权顺序列表。

每次 Register 顺序：

1. 检查重复类型；Ctrl 额外检查枚举合法性和 ID 唯一性。
2. 泛型创建对象，立即记录所有权；构造函数本身不申请需要外部回滚的资源。
3. 调用生命周期 Init。
4. 成功后加入可获取集合；失败由 Manager 清理包括半初始化对象在内的所有已拥有对象。

获取只查询成功集合。正在 Init、初始化失败或尚未注册的对象不可获取；最终释放时统一拒绝获取。
Model / Service 按注册顺序初始化，依赖必须先注册完成；不支持初始化循环依赖。

### 3.2 统一 Get 与启动就绪

- GetModel<T>() / GetService<T>() 返回对应已成功初始化实例；不存在时明确报错，不自动创建。
- Get 不要求整个 Manager.IsReady，因此 Service.Init 可以读取已完成注册的 Model；未就绪依赖仍因不在成功集合而被拒绝。
- IsReady 继续用于整个 MVCS 的启动检查：所有注册成功前为 false，全部完成后为 true。
- GameContext 在现有 Manager 初始化结束后检查 ControllerManager.IsReady，保证打开业务界面前整体已就绪。
- ControllerManager 的注册位置使用原 L4 枚举项，依赖已初始化的 L0～L3 基础设施。
- OnInit 失败必须在自身 catch 中清理，再抛出；现有 SingleCase.Init 会捕获异常，不能等失效 Manager 的 OnRelease 补清理。
- 就绪检查失败时 GameContext 释放基础 Manager 并抛出异常，阻止 GameCenter 创建 GameLoadCtrl。

### 3.3 GameCtrlName 与 Ctrl 生命周期

在现有 GameEnum.cs 中新增独立 GameCtrlName，保留原 GameManagerName 的顺序与编号：

~~~csharp
public enum GameCtrlName
{
    None = 0,
    HomeGameplay = 1,
    Build = 2,
    MaxCount
}
~~~

HomeGameplay / Build 为原设计中的玩法预留标识，首期不因此创建空玩法 Ctrl。
None、MaxCount、未定义 ID 不可注册；已定义但未注册的 ID 不能进入。

- Ctrl.Init 保存所属 Manager / GameContext，执行 OnInit，并保持待命。
- Enter 创建本次活动的 Token、事件和输入资源；Exit 清理活动资源，保留初始化实例。
- 同一实例允许 Enter → Exit → Enter，每次活动使用新的 TokenSource；Dispose 才清空初始化依赖。
- 初始化 owner 与活动 owner 分开，Exit 不清初始化订阅，Dispose 最终清理全部订阅。
- 可选 Update 仍通过 IUpdatableGameController.Update(float deltaTime) 提供，仅活动对象参与。
- Registry 保存已初始化对象、初始化顺序和活动顺序；同类型只注册一个实例。
- 对外 API：
  - TryGetCtrl<T>(GameCtrlName name, out T controller)：查询待命或活动实例并校验类型。
  - TryEnter<T>(GameCtrlName name, out T controller)：激活已有实例；重复进入返回 false 并返回同一实例。
  - Exit(GameCtrlName name)：退出活动但保留实例；未活动时返回 false。
  - ExitAll()：按活动顺序逆序退出，仍保留初始化对象。
- Enter 失败执行 OnExit 回滚与活动资源清理，清理完成后可重试，不重复 Init。
- Exit 先撤销活动资格，公共清理置于 finally；一个对象清理异常不阻断其它对象。
- Update 使用活动快照并检查实例仍活动；新激活对象下帧更新，已退出对象不再更新。
- Update 可请求 Enter / Exit；生命周期回调内的嵌套切换拒绝，最终释放期间拒绝新进入。

### 3.4 登录 Service 与 Model

调用：LoginUIModule → LoginService → NetWorkManager.LoginAsync。

返回：Service 立即复制响应字段 → LoginModel → LoginStateChangedEvent → UIModule 读取快照。

- LoginModel 维护 Idle / LoggingIn / Succeeded / Failed 状态，对外提供不可变 LoginSnapshot。
- Snapshot 只含状态、账户标识、错误码；Token 单独保存在 Model，密码不进入 Model，事件和日志均不含密码/Token。
- Model 状态写入使用 internal 方法；Model 不依赖 EventManager、Transform 或协议对象。
- LoginService 的统一 Init 获取 Manager.GetModel<LoginModel>()，绑定已有网络请求方法与 EventManager，建立自身生命周期资源。
- 保留内部依赖初始化方法接受请求委托，便于可控验证；正式 Manager 登记仍只有 RegisterService<LoginService>()。
- 网络响应返回后，在下一次 await 前立即复制 uint ErrorCode 与 Token 到局部变量；不持有协议对象引用。
- Service 直接将普通字段写入 Model，不增加 LoginHelper 或 LoginResponseData；以后转换复杂时再提取 Helper。
- LoginResult 仅表达 Success / Rejected / NetworkFailure / Busy / Cancelled 和错误码，不携带 Token。
- 有效请求开始先清旧错误与 Token，写入 LoggingIn 后通知；完成后先写 Model，再发事件。
- 所有底层 RPC 未结束期间的重复调用返回 Busy，不重复提交请求。
- Service 不打开登录后面板、公告或场景；这些流程保持原有职责。

### 3.5 异步与 View 生命周期

- Service 由 ControllerManager 持有，关闭面板不销毁 Model / Service。
- 合并调用者 Token 和 Service 生命周期 Token；await 后检查取消及对象有效性，迟到响应不能回写已销毁对象。
- 底层 RPC 不支持撤销，本地取消只结束等待；底层完成/异常仍要观察，实际结束前保留 RPC 占用标记。
- 网络失败与服务器拒绝进入 Failed；正常调用者取消恢复 Idle；Service 销毁期间不写 Model 或发送 UI 事件。
- 保留 LoginUIModule.LoginAsync(account, password) 的 UniTask<bool> 签名，内部转换 Service 结果。
- OnShow 先订阅事件，再读最新快照，再按现有首次显示规则执行 demo 自动测试。
- OnHide / OnDispose 注销 View owner 订阅，不销毁共享业务对象；测试续体不访问 GUI。
- 当前无登录状态控件，Refresh 只消费/记录状态；不增加账号输入、按钮或 Prefab 改动。
- 保持 GameLoadCtrl 的“登录界面已显示后才关闭 Loading”及公告衔接。

### 3.6 释放顺序

GameContext 保留 SingleTool 逆序释放。ControllerManager 内部：

1. IsReady=false，标记正在释放，拒绝新的获取和 Enter。
2. 逆活动顺序 Exit，此时 Ctrl 可使用已缓存的 Model / Service。
3. 逆初始化顺序 Dispose 全部 Ctrl，包括从未 Enter 的对象。
4. 逆初始化顺序 Dispose Service，取消等待，停止新请求。
5. 逆初始化顺序 Dispose Model，清会话与全部引用。

单个清理异常不跳过其余对象，半初始化对象也进入清理；重复释放安全。
网络、UI、事件在业务清理期间仍存活，各自仍归 GameCore 释放。
再次进入 Play 创建新业务实例；Ctrl.Exit 与整个游戏结束时的 Dispose 含义不同。

### 3.7 文件布局

新增 13 个 C# 文件，实施时配套 Unity .meta：

~~~text
Assets/Scripts/HotPatch/
  Core/Controller/
    ControllerManager.cs
    GameController.cs
    IUpdatableGameController.cs
    IGameModel.cs
    IGameService.cs
    Internal/ControllerRegistry.cs
    Internal/BusinessObjectRegistry.cs
  GamePlay/
    Model/Login/LoginModel.cs
    Model/Login/LoginSnapshot.cs
    Model/Login/LoginState.cs
    Service/Login/LoginService.cs
    Service/Login/LoginResult.cs
    Service/Login/LoginStateChangedEvent.cs
~~~

修改 GameEnum.cs、GameContext.cs、LoginUIModule.cs 共 3 个现有 C# 文件。
GameLoadCtrl / LoginGUI / 生成协议 / Prefab / 场景仅回归检查。
不新增独立 Helper 或响应 DTO，不重划 asmdef。

实施完成后再新增 DevRecord/MVCS.md，并同步 MVSC-ECS.md、GameCore.md、NetWorkManager.md、FrameWork.md。

### 3.8 验证与验收

| 范围 | 要求 |
|------|------|
| 注册 | 每个 Register 返回时实例已初始化；同类型/ID 重复登记被拒绝 |
| 获取 | Service.Init 可 Get 已就绪 Model；半初始化、未登记或循环依赖报错 |
| 装配失败 | 半成品被清理，IsReady=false，启动不继续打开业务界面 |
| Ctrl | Init 一次，Enter / Exit 多次；Exit 后仍取得同一实例，待命不 Update |
| 集合变化 | 更新期间切换不破坏遍历，新激活对象下帧更新，已退出对象停止更新 |
| 响应 | 立即复制普通字段，事件发生时 Model 已更新，不持有池化协议引用 |
| 请求 | 成功、拒绝、异常、Busy、取消可观察；取消后底层未结束时不重复提交 |
| 释放 | Ctrl → Service → Model，清全部 owner / Token，迟到响应不回写 |
| 启动 | Loading、登录、公告及 demo 自动测试保持原有行为 |
| 工程 | 新增文件进入生成项目后编译运行时与 Editor 项目，完成任务文件空白检查 |

使用可控请求委托与计数 Ctrl 验证，不将替身注册到正式业务；真实启动仍在 Unity 中回归。
未实际完成的检查不标为通过，编译结果不替代功能验收。

### 3.9 首期范围外

ECS、Job、Unity Entities、正式账号 UI、重连、登出协议、Token 持久化、模式互斥、场景自动激活、Ctrl 层级树。
不批量迁移公告或红点，不新增运行时注册、反射注入和额外全局管理器。

### 3.10 核心伪代码

下面只说明调用结构；省略参数检查、部分字段与常规异常日志，不能直接当成完整实现。

#### Manager 与注册工具

~~~csharp
protected override void OnInit()
{
    try
    {
        RegisterModels();   // 每个 Register 返回时已经完成 Init。
        RegisterServices();
        RegisterCtrls();
        IsReady = true;
    }
    catch
    {
        CleanupAllSafely();
        throw;
    }
}

private void RegisterModels()
{
    RegisterModel<LoginModel>();
}

private void RegisterServices()
{
    RegisterService<LoginService>();
}

private void RegisterCtrls()
{
    // RegisterCtrl<HomeGameplayCtrl>(GameCtrlName.HomeGameplay);
}

private void RegisterModel<T>() where T : class, IGameModel, new()
{
    _models.AddAndInit<T>(model => model.Init());
}

private void RegisterService<T>() where T : class, IGameService, new()
{
    _services.AddAndInit<T>(service => service.Init(this));
}

private void RegisterCtrl<T>(GameCtrlName name) where T : GameController, new()
{
    _ctrls.AddAndInit<T>(name, this);
}
~~~

~~~csharp
// 内部工具的创建与初始化顺序。
public void AddAndInit<T>(Action<T> initialize) where T : class, new()
{
    EnsureTypeNotOwned(typeof(T));
    T instance = new T();
    RecordOwnership(typeof(T), instance); // Init 失败也能清理。
    initialize(instance);
    AddInitialized(typeof(T), instance); // 只有成功对象可 Get。
}

public T Get<T>() where T : class
{
    EnsureNotReleasing();
    return GetInitializedOrThrow<T>(); // 不检查整个 Manager.IsReady。
}
~~~

#### Model / Service 自动 Init

~~~csharp
public interface IGameModel : IDisposable
{
    void Init();
}

public interface IGameService : IDisposable
{
    void Init(ControllerManager manager);
}

// LoginModel：数据初始化，不接收 Manager。
void IGameModel.Init()
{
    Reset();
}

// LoginService：依赖获取放在自己的初始化中。
void IGameService.Init(ControllerManager manager)
{
    InitializeDependencies(manager.GetModel<LoginModel>(), NetWorkManager.Instance.LoginAsync, EventManager.Instance);
}
~~~

#### Service 直接复制响应字段

~~~csharp
// LoginService 内部网络执行路径；外层负责可取消等待，底层任务仍被观察。
private async UniTask<LoginResult> ExecuteLoginRequestAsync(string account, string password, CancellationToken token)
{
    try
    {
        G2C_Login response = await _requestLogin(account, password, token);
        uint errorCode = response.ErrorCode;
        string sessionToken = response.Token; // 在后续 await 前复制，不保留 response。

        token.ThrowIfCancellationRequested();
        if (_isDisposed)
            return LoginResult.Cancelled();

        _model.ApplyResponse(account, errorCode, sessionToken);
        PublishStateChanged();
        return LoginResult.FromErrorCode(errorCode);
    }
    catch (OperationCanceledException)
    {
        return CompleteCancelledIfAlive();
    }
    catch (Exception error)
    {
        return CompleteNetworkFailureIfAlive(token, account, error);
    }
    finally
    {
        _isRpcInFlight = false; // 只有底层任务结束才允许再次提交。
    }
}
~~~

模型方法只接收普通值，不接收协议或中间响应类型：

~~~csharp
internal void ApplyResponse(string account, uint errorCode, string token)
{
    bool isSuccess = errorCode == 0;
    _sessionToken = isSuccess ? token : null;
    Snapshot = new LoginSnapshot(
        isSuccess ? LoginState.Succeeded : LoginState.Failed, account, errorCode);
}
~~~

外层 LoginAsync 在发出 LoggingIn 事件前设置请求保护，内部开始请求前设置 _isRpcInFlight。
本地等待被取消时恢复 Idle；底层迟到完成只释放 RPC 占用，不改业务状态。
所有异常都有明确的处理/日志路径，不通过二次 await 同一个单次消费 UniTask 来观察底层任务。

#### Ctrl 与 View 使用相同获取入口

~~~csharp
// 未来玩法 Ctrl：所属 Manager 由统一 Init 保存，注册处不传配置回调。
protected override void OnInit()
{
    _model = Manager.GetModel<LoginModel>();
    _service = Manager.GetService<LoginService>();
}

// View：整体业务就绪后才由现有 UI 启动链打开。
protected override void OnInit()
{
    _model = ControllerManager.Instance.GetModel<LoginModel>();
    _service = ControllerManager.Instance.GetService<LoginService>();
}

// 已注册 Ctrl 只切换活动，不重新创建。
controllers.TryEnter<HomeGameplayCtrl>(GameCtrlName.HomeGameplay, out HomeGameplayCtrl ctrl);
controllers.Exit(GameCtrlName.HomeGameplay);
~~~

Ctrl.Exit 清理活动 owner / Token，保留初始化依赖；最终 Dispose 再清初始化资源与上下文。
HomeGameplayCtrl 仅用于说明后续接入方式，不作为首期空业务实现。
