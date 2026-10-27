# MVSC + ECS 业务架构（设计）

HotPatch 层业务与场景仿真的分层约定：**应用层**采用 MVSC + Helper；**场景内实体**采用 ECS。二者通过 **Controller**、**Command**、**Event** 与 **Model 快照** 衔接，可与现有 GameCore（EventManager、InputManager、ControllerManager、UIManager 等）共存并逐步落地。

> **缩写注意**：ECS 的 **C = Component（实体数据）**、**S = System**；MVSC 的 **M = Model**、**S = Service**。下文用 **EntityComponent / EntitySystem** 与 **AppModel / AppService** 区分时可读性更好，文档中仍按团队惯用 MVSC / ECS 表述。

## 职责一览

| 层 | 名称 | 职责 | 禁止 |
|----|------|------|------|
| 应用 | **Helper** | 配表解析、协议/DTO 反序列化、错误码映射、Model ↔ DTO 转换 | 玩法分支、UI、每帧 Update |
| 应用 | **Model** | 业务数据、可持久/跨界面状态、纯规则（如摆放合法性） | 绑 Transform、直接 Open UI、直接改 Entity |
| 应用 | **View** | GUI / UIModule：显示、动画、点击 **仅转发** Event | HTTP、ECS、复杂业务 |
| 应用 | **Service** | 服务器协议、请求/推送入口 | Open 面板、写 Component |
| 应用 | **Controller** | 玩法/模式 **生命周期**（Enter/Exit）、编排 MVSC ↔ ECS、投 Command、启停 SystemGroup | 替代 System 做每帧实体逻辑 |
| 场景 | **Entity** | 场景内逻辑对象标识 | — |
| 场景 | **Component** | 实体数据（位置、预览态、Agent 等） | — |
| 场景 | **System** | **只**驱动 Entity/Component（移动、建造、同步表现） | UIManager、HTTP、Open UI |

## 三条硬规则

1. **System 不得引用 UIManager / View。**
2. **Service 不得引用 Entity / World。**
3. **Controller 不写实体每帧逻辑**；改世界走 **Command → System**；持久/规则优先 **Model**，执行在 **System**（规则实现可放在 Model，由 System 调用）。

## MVS 与 MVSC 选用

| 场景 | 架构 | 说明 |
|------|------|------|
| 系统界面（背包、设置、邮件、商店浏览） | **MVS**（+ UIModule） | 无场景玩法 Ctrl，或仅 UIManager 管面板生命周期 |
| 玩法模式（家园建造、编辑摆放、关卡内特殊操作） | **MVSC + ECS** | 场景级 Ctrl（如 `BuildCtrl`）+ SystemGroup；**仅在有需要的场景/模式 Create** |
| 参观他人家园 | **MVS + 场景 GameplayCtrl** | 无 `BuildCtrl`；Movement 等 System 可运行，BuildGroup 关闭 |

判定：关闭 UI 后是否仍占用 Input / 改场景 / 每帧 Update → 是则 MVSC（+ ECS）。

## UI 拆分：GUI 与 UIModule

| 部分 | 职责 |
|------|------|
| **GUI（View）** | Prefab 绑定、列表项、动效；点击 `BroadcastEvent` |
| **UIModule** | 单面板打开/关闭、读 Model 刷新、调 Service；**无**射线/场景实体 |
| **玩法 HUD** | 仍属 View；业务由 **Controller + System** 处理，UIModule 不膨胀为 Ctrl |

## 数据权威（SoT）

推荐默认：

- **Model**：需持久化、配表校验、给 UI 的聚合数据（如 `HomeLayoutModel`）。
- **ECS**：场景内大量实例、每帧更新、预览 Ghost 等运行时表现。
- **服务器确认后**：Service → Helper → 更新 Model → SyncSystem / BuildSystem 刷 Component。

可选演进：场景 SoT 在 ECS、Model 仅为 UI 投影时，推送统一走 **Service → Helper → ApplyNetworkSystem**，文档化单一写入路径即可。

## 总架构

```mermaid
flowchart TB
    subgraph MVSC["MVSC + Helper（应用 / 业务层）"]
        H[Helper<br/>配表解析 · DTO/协议反序列化 · 数据转换]
        M[Model<br/>业务数据 · 规则 · 会话/存档视图]
        V[View / GUI · UIModule<br/>界面展示 · 用户操作转发]
        Svc[Service<br/>服务器协议 · 请求/推送处理]
        C[Controller<br/>玩法/模式生命周期 · 编排 MVSC ↔ ECS]
    end

    subgraph ECS["ECS（场景仿真层）"]
        E[Entity 实体]
        Comp[Component 实体数据]
        Sys[System 只驱动实体]
        E --- Comp
        Sys --> Comp
        Sys --> E
    end

    H --> M
    H --> Comp
    Svc --> H
    Svc --> M
    M --> V
    V -->|Event / 回调| C
    C -->|Open/Close / 刷新| V
    C -->|读写的业务意图| M
    C -->|Request / 监听推送| Svc
    M -->|差分 / 快照| C
    C -->|Command / 启停 System 组| Sys
    M -.->|Spawn/同步依据| Sys
    Sys -.->|运行时状态 可选回写| M
```

## 启动与场景进入

```mermaid
sequenceDiagram
    participant GC as GameCore / 场景加载
    participant H as Helper
    participant Svc as Service
    participant M as Model
    participant C as Controller
    participant ECS as World + Systems
    participant V as View

    GC->>H: 加载配表 / 解析初始 DTO
    H->>M: 构建/填充 Model
    GC->>C: Enter(SceneGameplayCtrl)
    C->>ECS: Create World · Register Systems · 默认 SystemGroup
    C->>M: 读场景所需 Model 快照
    C->>ECS: SyncModelToEntities（或 SyncSystem 首帧）
    alt 系统界面 MVS
        V->>M: UIModule 绑定刷新
        V->>Svc: 用户操作 → UIModule → Service
        Svc->>H: 解析响应
        H->>M: 更新 Model
        M-->>V: Event → Refresh
    else 玩法模式 MVSC
        C->>V: Open 玩法 HUD
        C->>ECS: Enable(BuildGroup) 等
    end
```

## 系统界面流（MVS）

```mermaid
flowchart LR
    subgraph 用户
        U[点击 / 输入]
    end

    U --> V
    V -->|Event| UM[UIModule]
    UM -->|校验可选| M
    UM --> Svc[Service]
    Svc -->|bytes/json| H[Helper 解析]
    H -->|DTO → Model| M
    M -->|DataChanged Event| UM
    UM --> V
    H -->|错误码 → 文案| V
```

## 玩法流（MVSC + ECS：确认摆放）

```mermaid
sequenceDiagram
    participant V as View BuildToolbar
    participant C as BuildCtrl
    participant M as HomeLayoutModel
    participant Buf as CommandBuffer
    participant Sys as BuildSystem
    participant Svc as HomeBuildService
    participant H as Helper

    V->>C: Event 选家具 / 点格子
    C->>Buf: Enqueue PlaceCommand
    Sys->>Buf: Dequeue（每帧）
    Sys->>M: TryPlace 规则
    alt 预览
        Sys->>Sys: 更新 Preview Component
    else 确认
        Sys->>Svc: RequestPlace
        Svc->>H: 解析 S2C
        H->>M: ApplyPlace（权威结果）
        Sys->>Sys: Spawn/Update Entity + Component
        M-->>V: LayoutChanged Event → 可选刷新
    end
```

## 服务器推送

```mermaid
flowchart TB
    Net[网络层] --> Svc[Service 收包]
    Svc --> H[Helper 反序列化 + 映射]
    H --> M[Model 更新]
    H -->|可选| Cmd[注入 NetworkCommand]
    Cmd --> Sys[ApplyNetworkSystem]
    Sys --> Comp[Component 增量同步]
    M -->|Event| V[View / UIModule 刷新]
    Comp --> V2[World 内表现 血条/模型等]
```

推送只进 **Service → Helper**；UI 刷新认 **Model + Event**；场景表现认 **System 写 Component**（或 SyncSystem 读 Model 差分）。

## 模式互斥（Controller + SystemGroup）

```mermaid
stateDiagram-v2
    [*] --> HomeExplore: Enter HomeGameplayCtrl
    HomeExplore: GameplayGroup ON\nBuildGroup OFF\nMovementSystem 运行
    HomeExplore --> HomeBuild: Enter BuildCtrl
    HomeBuild: BuildGroup ON\nGameplayGroup OFF/Paused\nBuildSystem 运行
    HomeBuild --> HomeExplore: Exit BuildCtrl
    HomeExplore --> [*]: Exit HomeGameplayCtrl\nDestroy World
```

`BuildCtrl.OnEnter`：`Enable(BuildGroup)`、`PushContext`、Open 建造 HUD；`OnExit`：清 Command、关 Group、Unregister Event。

## 数据与控制汇总

```mermaid
flowchart TB
    Config[(配表 / 协议定义)]
    Server[(服务器)]

    Config --> H
    Server <--> Svc

    H --> M
    Svc --> H

    M <--> C
    C <--> V
    C --> Svc

    C -->|Enable/Disable| SysGate[SystemGroup 开关]
    C -->|ICommand| Q[CommandQueue]

    subgraph ECSWorld[ECS World]
        SysGate --> Sys1[Gameplay Systems]
        SysGate --> Sys2[Build Systems]
        Q --> Sys2
        Sys1 --> EC[(Entity + Components)]
        Sys2 --> EC
    end

    M -->|布局/单位快照| Sys3[Sync Systems]
    Sys3 --> EC
    EC -.->|可选运行时回写| M

    M -->|Bind / Event| V
```

## 与 GameCore 的对应

```mermaid
flowchart LR
    subgraph L0_L3["GameCore 已有 / 规划"]
        EM[EventManager]
        IM[InputManager]
        CM[ControllerManager]
        UIM[UIManager]
        RES[ResourceManager]
        CFG[ConfigDataManager]
    end

    CFG --> H[Helper 可封装 Tb* 访问]
    UIM --> V[View]
    CM --> C[Controller]
    EM --> V
    EM --> C
    IM --> C
    IM --> Sys[System 经 Snapshot/Command]
    RES --> V
    RES --> Sys
```

| GameCore 模块 | 在本架构中的角色 |
|---------------|------------------|
| EventManager | View ↔ UIModule ↔ Controller；Model 变更广播 |
| InputManager | Controller 推 Context；System 读 `GetSnapshot()` / Command |
| ControllerManager | 仅 **场景/模式 Controller**（如 `HomeGameplayCtrl`、`BuildCtrl`），不注册 UIModule |
| UIManager | 系统 MVS 主入口；MVCS 中 Ctrl 打开玩法 HUD |
| ConfigDataManager | Helper 的数据源之一（Luban Tb*） |
| FsmManager | 可选：UIModule 内多步 UI 流，或 SceneFlow 由 Scene Controller 持有 |
| ScenesManager（规划） | 加载完成 → `Enter<HomeGameplayCtrl>`；离开 → `Exit` + Destroy World |

## 建议目录（HotPatch）

```text
Assets/Scripts/HotPatch/
  Core/Controller/          # ControllerManager、IGameController（规划）
  Game/
    Helper/                 # 协议/配表转换
    Model/
    Service/
    UI/
      System/               # MVS：BagUIModule + BagPanelGUI
      Gameplay/             # MVCS 的 View 部分
    Gameplay/
      Ctrl/                 # HomeGameplayCtrl、BuildCtrl
      Ecs/                  # World、Systems、Components
      Commands/
```

## Command 约定（衔接 MVSC 与 ECS）

- 所有 **改世界** 的意图：`IHomeCommand` / `IGameplayCommand` 入 **World.CommandBuffer**。
- **Controller** 与 **View Event** 只 Enqueue，不直接 `Spawn` GameObject（除非尚未 ECS 化的过渡期，也应集中在单一 Adapter）。
- **Phase 0**：Command 由普通 C# `Logic` 消费；**Phase 1+** 改为 `IHomeSystem` 消费。

## ECS 渐进落地

| 阶段 | 内容 |
|------|------|
| Phase 0 | MVSC 边界 + Helper；玩法可先无 ECS |
| Phase 1 | CommandBuffer + 场景 World；System 列表 + Group 开关 |
| Phase 2 | Model 差分驱动 Spawn/Despawn；Build / Movement System |
| Phase 3 | Service 推送 → Helper → Model + ApplyNetworkSystem |
| Phase 4 | 按需 Job 化 / Unity Entities（需评估 HybridCLR 兼容） |

**World 生命周期**：与场景或 `HomeInstance` 绑定；切场景 `Destroy World` + `Exit` 所有 Scene Controller；避免全局单例 World。

## Controller 示例职责（家园）

| 类型 | 创建时机 | 职责 |
|------|----------|------|
| `HomeGameplayCtrl` | 进入家园场景 | Create World、驱动 `SystemRunner.Update`、Enter/Exit 子 Ctrl |
| `BuildCtrl` | 仅 **自家** 且进入建造模式 | Enable BuildGroup、Open 建造条、Enqueue PlaceCommand |
| 无 `BuildCtrl` | 他人家园 / 参观 | 仅 Gameplay System + MVS 参观 UI |

## 相关文档

- [GameCore.md](GameCore.md) — Manager 生命周期与 L0～L4
- [FrameWork.md](FrameWork.md) — 模块索引
- [EventManager.md](EventManager.md) — 事件订阅约定（owner 注销）

## 状态

- **设计稿**（2026-09-26）：尚未在代码中全面实现；UIManager、NetWorkManager、ControllerManager、ECS World 均待建设或与规划对齐。
