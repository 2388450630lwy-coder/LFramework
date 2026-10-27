# EventManager

客户端全局事件系统，用于模块间解耦通信。源码位于 `Assets/Scripts/HotPatch/Core/Event`。对外唯一入口：`EventManager.Instance`（继承 `GameSingleObject<EventManager>`）。

## 职责概览

- 提供 **RegisterEvent / UnregisterEvent / BroadcastEvent** 统一 API。
- **双通道**：强类型 `TEvent`（业务/UI）+ 整型 `GameEventId`（L0/L1 系统）。
- **Middleware 管道**：广播前后拦截（Editor/Dev 默认启用日志与零订阅告警）。
- **生命周期**：L0 第一个 Init，Release 逆序时最后 Clear；支持 Handler 单条注销与 Owner 批量注销。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Event/EventManager.cs` | 对外唯一入口 |
| `Core/Event/Internal/TypedEventBus.cs` | 强类型事件总线（internal） |
| `Core/Event/Internal/IntEventBus.cs` | 整型事件总线（internal） |
| `Core/Event/Internal/EventDebugRecorder.cs` | 订阅与广播记录 |
| `Core/Event/GameEventId.cs` | L0/L1 系统事件 ID |
| `Core/Event/GameEventArgs.cs` | 整型通道通用参数 |
| `Core/Event/Events/*.cs` | 业务事件定义（按模块拆分） |
| `Core/Event/Middleware/*.cs` | 内置与自定义中间件 |
| `Editor/Event/EventManagerDebugWindow.cs` | Editor 调试窗口 |

## 架构简图

```
发送方 ──BroadcastEvent──▶ EventManager
                              ├─ TypedEventBus（TEvent）
                              └─ IntEventBus（GameEventId）
                                    │
                                    ▼
                              Middleware 管道
                                    │
                                    ▼
                              订阅方 Handler
```

## 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` 中 **L0 第一个**：
  `AddGameManager<EventManager>(GameManagerName.EventManager)`
- Init 顺序：EventManager 最先就绪，后续 Manager 可在 `OnInit` 中安全 `RegisterEvent`。
- Release 顺序：各 Manager 先 `UnregisterEvent(this)`，EventManager 最后 Clear 全部残留。
- 安全访问：`EventManager.TryGetInstance(out var mgr)`（Init 前 / Release 后 Instance 会报错）。

## 对外 API

### 强类型事件（L2～L4，推荐）

```csharp
// 注册
EventManager.Instance.RegisterEvent<TEvent>(Action<TEvent> handler, int priority = 0);
EventManager.Instance.RegisterEvent<TEvent>(object owner, Action<TEvent> handler, int priority = 0);
EventManager.Instance.RegisterEventOnce<TEvent>(Action<TEvent> handler, int priority = 0);

// 注销
EventManager.Instance.UnregisterEvent<TEvent>(Action<TEvent> handler);
EventManager.Instance.UnregisterEvent(object owner);

// 广播
EventManager.Instance.BroadcastEvent<TEvent>(TEvent eventData);
EventManager.Instance.BroadcastEventDeferred<TEvent>(TEvent eventData);
```

### 整型事件（L0～L1，系统层）

```csharp
EventManager.Instance.RegisterEvent(GameEventId eventId, Action handler, int priority = 0);
EventManager.Instance.RegisterEvent(GameEventId eventId, Action<GameEventArgs> handler, int priority = 0);
EventManager.Instance.RegisterEvent(object owner, GameEventId eventId, Action handler, int priority = 0);
EventManager.Instance.RegisterEventOnce(GameEventId eventId, Action handler, int priority = 0);

EventManager.Instance.UnregisterEvent(GameEventId eventId, Action handler);
EventManager.Instance.UnregisterEvent(object owner);

EventManager.Instance.BroadcastEvent(GameEventId eventId);
EventManager.Instance.BroadcastEvent(GameEventId eventId, GameEventArgs args);
```

### Middleware

```csharp
void AddMiddleware(IEventMiddleware middleware);
void RemoveMiddleware(IEventMiddleware middleware);
```

## 注册与注销规范

| 路径 | 适用 | 示例 |
|------|------|------|
| **Handler** | 单条监听 | `RegisterEvent<T>(OnXxx)` → `UnregisterEvent<T>(OnXxx)` |
| **Owner** | Manager / UI 多条监听 | `RegisterEvent(this, OnXxx)` → `UnregisterEvent(this)` |
| **Once** | 一次性 | `RegisterEventOnce<T>(OnXxx)`，广播后自动移除 |

对称原则：`OnInit`/`OnShow` 注册 ↔ `OnRelease`/`OnHide` 注销。

## 双通道纪律

| 通道 | 适用层 | 约定 |
|------|--------|------|
| 强类型 `TEvent` | L2～L4 | `readonly struct` + 构造函数；命名 `名词+Event`；只含数据 |
| 整型 `GameEventId` | L0～L1 | ID 分段：1xxx 系统、2xxx 引擎；业务禁止 3xxx+ |

当前已定义 `GameEventId`：

| ID | 名称 | 说明 |
|----|------|------|
| 1001 | ApplicationFocusChanged | 应用焦点变化（预留） |
| 1002 | ConfigLoadComplete | 配置表加载完成 |

## 已有试点

`ConfigDataManager` 加载成功后广播：

- 强类型：`ConfigLoadedEvent(itemCount, rewardCount)`
- 整型：`GameEventId.ConfigLoadComplete`

## 扩展能力

| 能力 | 说明 |
|------|------|
| Priority | 数值越大越先执行，默认 0 |
| RegisterEventOnce | 广播一次后自动注销 |
| BroadcastEventDeferred | Update 中 flush，避免迭代中改订阅列表 |
| 重复注册 | 同 handler 第二次忽略，Dev 下 WARN |
| 循环检测 | 同事件嵌套深度 > 8 中断并 LogError |
| 异常隔离 | 单个 Handler 异常不影响其他订阅者 |

### 内置 Middleware（Editor / Development）

| 类 | 作用 |
|----|------|
| EventLogMiddleware | 广播开始/结束日志 |
| ZeroSubscriberWarnMiddleware | 零订阅 WARN |

## 调试工具

- 菜单：**游戏框架 → 事件 → 事件管理器**
- Play Mode 下查看订阅列表与广播历史
- API：`GetSubscriptionSnapshot()` / `GetBroadcastHistory()`

## 使用规范

### 适用

- 一对多广播、跨层通知、模块边界清晰的解耦

### 不适用

| 场景 | 应使用 |
|------|--------|
| 同步调用、需返回值 | 直接方法 / 接口 |
| 每帧高频 | 直接引用 / 数据驱动 |
| 强顺序流程 | FSM / async |

### 反模式（禁止）

1. 自建静态事件字典绕过 EventManager
2. 只 Register 不 Unregister
3. 匿名 lambda 注册（无法正确注销）
4. payload 携带 `UnityEngine.Object` 强引用
5. Handler 内同步 Broadcast 同类型事件（可能成环）

## 新增事件 Checklist

1. 在 `Core/Event/Events/` 新增 `readonly struct`
2. 发送方 `BroadcastEvent`
3. 接收方成对 Register / Unregister
4. Play Mode 下用「事件管理器」窗口验证

## 已知注意点

- 事件 struct 使用构造函数，**不支持 C# 9 `init`**（与项目语言版本一致）。
- `EventDebugRecorder` 依赖 `UnityEngine.Time`（仅运行时统计用）。
- 零订阅 WARN 在 Development 下为预期行为（如 Config 广播时尚无监听者）。
