# FsmManager

客户端有限状态机管理器，用于流程 FSM 与实体/AI FSM。源码位于 `Assets/Scripts/HotPatch/Core/Fsm`。对外唯一入口：`FsmManager.Instance`（继承 `GameSingleObject<FsmManager>`）。

## 职责概览

- 管理多个命名 FSM 实例（按 `OwnerType + name` 唯一）。
- 状态类生命周期：`OnInit` / `OnEnter` / `OnUpdate` / `OnLeave` / `OnDestroy`。
- 命令式 `ChangeState<T>()` 为主；可选 `AddTransition` 条件自动切换。
- `CompositeFsmState` 支持层级嵌套（通用流程 / AI，深度上限 8）。
- `FsmGraphAsset` + GraphView 编辑器编排层级与简单条件；复杂逻辑仍在手写状态类。
- 黑板 `SetData` / `GetData` / `TryGetData` 做跨状态临时数据。
- 每帧由 Manager `OnUpdate` Tick；支持 Pause / Resume。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Fsm/FsmManager.cs` | 对外唯一入口 |
| `Core/Fsm/IFsm.cs` | FSM 对外接口 |
| `Core/Fsm/FsmState.cs` | 状态抽象基类 |
| `Core/Fsm/CompositeFsmState.cs` | 组合状态（可递归嵌套，最大深度 8） |
| `Core/Fsm/Graph/*` | 图资源 / Builder / 条件 / 快照 |
| `Core/Fsm/Internal/Fsm.cs` | 单机实现（internal） |
| `Editor/Fsm/*` | GraphView 图编辑器窗口 |
| `Core/Fsm/Internal/FsmDataBag.cs` | 黑板字典 |
| `Core/Fsm/Internal/FsmTransition.cs` | 条件转换条目 |
| `Core/Fsm/Internal/IFsmInternal.cs` | Manager Tick / Shutdown 内部接口 |

## 架构简图

```
FsmManager.OnUpdate
    │
    └─ 遍历 IFsmInternal.Update
           ├─ CurrentState.OnUpdate
           └─ 评估 AddTransition（同帧最多一次自动切换）

业务 ──CreateFsm──▶ IFsm<TOwner>
                      ├─ Start / ChangeState / Pause
                      └─ SetData / GetData
```

## 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` 中 L0，紧随 EventManager：
  `AddGameManager<FsmManager>(GameManagerName.FsmManager)`
- Init：FsmManager 就绪后可 CreateFsm。
- Update：驱动所有未销毁 FSM。
- Release：Shutdown 全部 FSM 并清空。

## 对外 API

```csharp
IFsm<TOwner> CreateFsm<TOwner>(string name, TOwner owner, params FsmState<TOwner>[] states)
    where TOwner : class;

bool DestroyFsm<TOwner>(string name) where TOwner : class;
bool DestroyFsm<TOwner>(IFsm<TOwner> fsm) where TOwner : class;
bool HasFsm<TOwner>(string name) where TOwner : class;
bool GetFsm<TOwner>(string name, out IFsm<TOwner> fsm) where TOwner : class;

// IFsm
void Start<TState>() where TState : FsmState<TOwner>;
void ChangeState<TState>() where TState : FsmState<TOwner>;
void Pause();
void Resume();
void SetData(string key, object data);
T GetData<T>(string key);
bool TryGetData<T>(string key, out T data);
bool HasData(string key);
void RemoveData(string key);
void AddTransition<TFrom, TTo>(Func<IFsm<TOwner>, bool> condition)
    where TFrom : FsmState<TOwner>
    where TTo : FsmState<TOwner>;
Type CurrentLeafStateType { get; }
bool IsInState<TState>() where TState : FsmState<TOwner>;
void GetActiveStatePath(List<Type> path);
```

## 组合状态（HFSM）

`CompositeFsmState<TOwner>` 在父状态内维护子状态机，可再嵌套 `CompositeFsmState`（推荐业务深度 ≥3；硬上限 `MaxCompositeDepth = 8`）。

```csharp
public sealed class L3Leaf : FsmState<Owner> { }

public sealed class L2Phase : CompositeFsmState<Owner>
{
    public L2Phase() : base(new L3Leaf()) { }
}

public sealed class L1Combat : CompositeFsmState<Owner>
{
    public L1Combat() : base(new L2Phase(), new OtherChild()) { }

    protected override void OnCompositeInit(IFsm<Owner> fsm)
    {
        AddChildTransition<L2Phase, OtherChild>(f => f.Owner.NeedSwitch);
    }

    protected override void OnCompositeEnter(IFsm<Owner> fsm)
    {
        // 父层进入逻辑；默认会 Enter 构造时指定的 defaultChild
    }
}

// 根机
fsm.Start<L1Combat>();
// 路径: L1Combat -> L2Phase -> L3Leaf
fsm.IsInState<L3Leaf>();           // true
fsm.CurrentLeafStateType;          // typeof(L3Leaf)
```

| 层 | API |
|----|-----|
| 根兄弟切换 | `IFsm.ChangeState` / `AddTransition` |
| 组合内子切换 | `ChangeChildState` / `AddChildTransition` |
| 生命周期钩子 | `OnCompositeInit/Enter/Update/Leave/Destroy`（勿再 override 基类 OnEnter 等） |
| 进出顺序 | 进：父→子；出：子→父（嵌套递归） |

## 图编辑器（Fsm Graph）

菜单：**游戏框架 → 状态机 → 状态图编辑器**  
创建资源：**Create → 游戏框架 → 状态机 → 状态图**  
壳：IMGUI Common（顶栏 / 路径二级栏 / 右侧属性 Tab / 底栏）；主区画布仍是 GraphView。未保存时标题带 `*`，底栏显示 `[未保存]`。

### 工作流

1. 创建 `FsmGraphAsset`，在窗口中绑定「图资源」。
2. 根层添加叶子 / 组合；组合节点双击下钻编辑子状态（面包屑 + 返回上层）。
3. 第二行填写 **Owner**；右侧页签 **图设置** 填命名空间 / Owner 字段，**选中** 改类名并看校验。
4. **绑定类型** 可指向已有手写类；也可点 **生成代码** 导出 partial 类。
5. 同层连线；右侧 **转换** 页签配置来源 / Key / 类型 / 比较 / 比较值；画布边上会显示条件标签。
6. 注意左上角「当前层」提示，避免在子层里误加根节点。
7. 改图后校验/状态栏会提示「图已修改，请重新生成代码」。保存 + 校验；运行时二选一：

```csharp
// 路径 A：继续用图
var fsm = FsmGraphBuilder.CreateFsm(graphAsset, "Login", owner);
fsm.Start(/* 根节点对应状态类型 */);

// 路径 B：用生成工厂（不读 Asset）
var fsm2 = MyGraphFsmFactory.CreateAndStart("Login", owner);
```

### 代码生成（导出）

- 工具栏 **生成代码**：`Generated/User/` 每类一个手写文件（不覆盖）；`Generated/Gen/{图名}.Gen.cs` 一张图一个自动文件（含 Owner 字段、状态结构、Factory，每次覆盖）。
- 生成后自动把节点 `StateTypeName` 指到生成类（需等编译完成后再 Play）。
- 改类名/Owner 再生成时会重命名对应 `*.User.cs`，并删除上次生成、本次已不存在的 User 文件。
- Factory 提供 `Create` 与 `CreateAndStart<Root>()`（根节点类）。
- `FsmGraphBuilder` 仍可用；生成代码是并行产物，两边可能在你改图未再生成时不一致。

### 条件约定

| 来源 | Key | 值类型 | 比较 |
|------|-----|--------|------|
| 无条件 | 忽略 | 忽略 | 始终满足（慎用） |
| 黑板 | 黑板 key | bool / int / float / string | bool：为 true/false；数值：`== != > >= < <=`；string：`== !=` |
| Owner | Owner 字段/属性名 | 与 Owner 字段一致 | 同上，比较值是常量 |

旧边默认按「bool 为 true」解释。比较值只支持常量，不做字段对字段。float `==` 为精确比较。

### Play Mode

Play 模式下顶部出现「运行高亮」下拉，绑定运行中实例，按 `GetActiveStatePath` 高亮当前路径节点（只读）。

### 与纯代码分工

| 方式 | 适用 |
|------|------|
| 纯 `CreateFsm` + 状态类 | 结构简单、转换全在代码里 |
| Graph Asset + Builder | 多层结构/默认子状态/简单条件需可视化编排 |
| 图编辑器「生成代码」 | 导出 partial + Factory；复杂逻辑写在 `*.User.cs` |
| 手写状态 `OnEnter` 等 | 始终承载复杂逻辑（生成后在 User 文件） |

## 使用示例

### 流程 FSM

```csharp
public sealed class LoginOwner { }

public sealed class LoginIdleState : FsmState<LoginOwner>
{
    protected override void OnEnter(IFsm<LoginOwner> fsm)
    {
        // 等待 UI 点击后切状态
    }
}

public sealed class LoginRequestState : FsmState<LoginOwner>
{
    protected override void OnEnter(IFsm<LoginOwner> fsm)
    {
        fsm.SetData("RetryCount", 0);
    }
}

// 创建并启动
var owner = new LoginOwner();
var fsm = FsmManager.Instance.CreateFsm(
    "Login",
    owner,
    new LoginIdleState(),
    new LoginRequestState());
fsm.Start<LoginIdleState>();
fsm.ChangeState<LoginRequestState>();
```

### 实体 / AI FSM + 条件转换

```csharp
public sealed class EnemyOwner
{
    public float Hp;
    public bool IsTargetInRange;
}

public sealed class IdleState : FsmState<EnemyOwner> { }
public sealed class ChaseState : FsmState<EnemyOwner> { }

var enemy = new EnemyOwner { Hp = 100f };
var fsm = FsmManager.Instance.CreateFsm("EnemyAI", enemy, new IdleState(), new ChaseState());
fsm.AddTransition<IdleState, ChaseState>(f => f.Owner.IsTargetInRange);
fsm.Start<IdleState>();
```

## 行为约定

| 项 | 约定 |
|----|------|
| 唯一键 | `{TOwner.FullName}.{name}`，同名同 Owner 类型禁止重复创建 |
| 时间 | `OnUpdate` 传入 `deltaTime` / `unscaledDeltaTime` |
| 自动转换 | 当前状态 `OnUpdate` 后评估；同帧若已 ChangeState 则不再自动跳 |
| Pause | 跳过 `OnUpdate` 与自动转换，仍允许显式 `ChangeState` |
| Destroy | `OnLeave(isShutdown: true)` → 各状态 `OnDestroy` → 清黑板 |
| 异常 | 单状态回调异常隔离，不拖垮 Manager |
| 黑板 | `object` 存取；禁止长期挂 `UnityEngine.Object` 强引用 |

## 与 Patch Procedure 的关系

**完全独立**。Patch 层 `ProcedureProcess` 仅服务 AOT 热更启动；本 Manager 仅服务 HotPatch 进游戏后的逻辑。不要把 Patch Procedure 迁到 FsmManager。

## HFSM

已支持 `CompositeFsmState` 递归嵌套，以及 `FsmGraphAsset` 可视化编排。`FsmManager` / `CreateFsm` / `DestroyFsm` 契约不变。

## 不适用

| 场景 | 建议 |
|------|------|
| 热更启动流程 | Patch Procedure |
| 复杂并行行为 | 行为树 / 专用 AI 框架 |
| 无状态一次性流程 | 直接方法 / async |

## 已知注意点

- `TOwner` 约束为 `class`。
- 状态类型按 `Type` 注册；根机内、同一 `Composite` 内均不可重复。不同层级字典独立，但业务上避免跨层复用同一状态类型以免调试混淆。
- 组合最大深度 8；超出只打 Error，不阻断运行。
- 同层多个 `GraphComposite`（空 StateTypeName）会因状态 `Type` 键冲突；兄弟 Composite 必须 Bind 不同状态类型。单链嵌套（每层一个 GraphComposite）可用。
- 不做通用表达式条件、与 EventManager 自动桥接（状态内可手动 Broadcast）。
- 代码生成不写业务 `OnEnter` 逻辑；手写请放 `*.User.cs`。
