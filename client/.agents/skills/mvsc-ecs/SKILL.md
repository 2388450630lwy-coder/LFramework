---
name: mvsc-ecs
description: >-
  HotPatch 业务与场景的 MVSC + ECS 架构约束。编写、修改、重构或审查 Model、View、Service、Controller、Helper、UIModule、GUI、Entity、Component、System、Command、玩法模式时必须先读取并遵循。Service只有Model能调用。触发：MVSC、MVS、ECS、Model、Service、Controller、System、UIModule、Helper、Command、玩法架构、家园建造、HotPatch 业务分层。
---

# MVSC + ECS

应用层用 MVSC + Helper，场景实体用 ECS。完整图、阶段和 GameCore 对应关系见 [DevRecord/MVSC-ECS.md](../../../DevRecord/MVSC-ECS.md)。该设计稿里 UIModule、Controller、System 直接调用 Service 的路径不要照做，以本 skill 的调用规则为准。

缩写：ECS 的 C 是 Component，S 是 System；MVSC 的 M 是 Model，S 是 Service。容易混淆时写成 EntityComponent / EntitySystem 与 AppModel / AppService。

## Service只有Model能调用

业务代码里，只有 Model 可以调用 Service。

- View、GUI、UIModule、Controller、System、Helper 都不调用 Service。
- 界面操作：View 只转发 Event；UIModule 读 Model 并调用 Model 的业务方法。
- 玩法操作：Controller 把业务意图交给 Model，把改世界的意图放进 Command。需要请求服务器时由 Model 调用 Service。
- System 只驱动 Entity / Component，可以调用 Model 上的纯规则。需要协议时不直接调用 Service。
- 网络推送仍由 Service 作为收包入口，经 Helper 写回 Model。这不是其它层在调用 Service。
- Service 不打开面板，不写 Component，不引用 Entity / World。

```csharp
// UIModule：只调用 Model
if (await LoginModel.Instance.LoginAsync(account))
    RefreshUI();

// Model：唯一可以调用 Service 的层
public async UniTask<bool> LoginAsync(string account)
{
    bool isSuccess = await LoginService.Instance.LoginAsync(account);
    if (isSuccess)
        SetAccount(account);
    return isSuccess;
}
```

本次改动里新写的调用必须经 Model。不要为了这条规则顺手改无关的旧调用。

## 职责

| 层 | 做什么 | 不做 |
|----|--------|------|
| Helper | 配表解析、协议/DTO 反序列化、错误码映射、Model 与 DTO 转换 | 玩法分支、UI、每帧 Update、调用 Service |
| Model | 业务数据、跨界面状态、纯规则，并调用 Service | 绑 Transform、直接 Open UI、直接改 Entity |
| View / GUI | 显示、动画；点击只 `BroadcastEvent` | HTTP、ECS、复杂业务、调用 Service |
| UIModule | 单面板开关、读 Model 刷新、把操作交给 Model | 射线、场景实体、调用 Service |
| Service | 服务器协议、请求与推送入口 | 被 Model 以外的层调用、Open 面板、写 Component、引用 Entity / World |
| Controller | 玩法生命周期 Enter/Exit、编排 MVSC 与 ECS、投 Command、启停 SystemGroup | 每帧实体逻辑、调用 Service、直接 Spawn |
| System | 只驱动 Entity / Component | UIManager、View、HTTP、Open UI、调用 Service |

## 硬规则

1. System 不得引用 UIManager / View。
2. Service 不得引用 Entity / World。
3. Controller 不写实体每帧逻辑。改世界走 Command → System。持久数据和规则放 Model，执行放 System。
4. Service只有Model能调用。

## 选用

关闭 UI 后仍占用 Input、改场景或每帧 Update，用 MVSC + ECS。否则用 MVS。

| 场景 | 架构 |
|------|------|
| 背包、设置、邮件、商店浏览 | MVS。无场景玩法 Controller |
| 家园建造、编辑摆放、关卡内特殊操作 | MVSC + ECS。只在进入该模式时创建 Controller，如 `BuildCtrl` |
| 参观他人家园 | MVS + 场景 `HomeGameplayCtrl`。不创建 `BuildCtrl`，关闭 BuildGroup |

玩法 HUD 仍是 View。业务放 Controller + System，不要把 UIModule 写成 Controller。

## 数据怎么走

- Model 保存要持久化、要配表校验、要给 UI 的聚合数据。
- ECS 保存场景内大量实例、每帧状态和预览 Ghost。
- 服务器确认后：Model 调用 Service，Helper 解析，Model 更新，再由 SyncSystem / BuildSystem 刷 Component。
- UI 刷新认 Model 的 Event。场景表现认 System 写的 Component。
- 推送只进 Service → Helper → Model。场景增量用 Command 交给 ApplyNetworkSystem。

系统界面：

```text
View Event → UIModule → Model → Service → Helper → Model → Event → UIModule 刷新
```

玩法确认：

```text
View Event → Controller → Command
System 每帧取 Command，调用 Model 规则
需要服务器时：Model → Service → Helper → Model
System 再按 Model 结果 Spawn / Update Component
Model Event 刷新 View
```

## 放置与 Command

```text
Assets/Scripts/HotPatch/
  Game/Helper/
  Game/Model/
  Game/Service/
  Game/UI/System/          # MVS：UIModule + GUI
  Game/UI/Gameplay/        # 玩法 View
  Game/Gameplay/Ctrl/
  Game/Gameplay/Ecs/
  Game/Gameplay/Commands/
```

- 改世界的意图进 `World.CommandBuffer`。Controller 和 View Event 只入队。
- World 跟场景或家园实例走。切场景时 Destroy World，并 Exit 场景 Controller。不要做全局单例 World。
- `HomeGameplayCtrl` 在进入家园时创建 World。`BuildCtrl` 只在自家建造模式创建。

## 改完对照

- 新的 Service 调用点是否只来自 Model。
- System 是否没有 UI、HTTP、Service。
- Controller 是否只投 Command 和切换 SystemGroup，没有每帧改实体。
- View 是否只展示和转发，刷新是否来自 Model Event。
