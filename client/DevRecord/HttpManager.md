# HttpManager

HotPatch 运行时通用 HTTP 管理器，基于 `UnityWebRequest + UniTask`，负责 REST/短连接请求。源码位于 `Assets/Scripts/HotPatch/Core/Http`。对外唯一入口：`HttpManager.Instance`（继承 `GameSingleObject<HttpManager>`）。

## 职责概览

- **REST 请求**：`GetAsync` / `PostAsync` / `PostJsonAsync` / `PutAsync` / `DeleteAsync`。
- **回调模式**：`Get` / `Post` / `PostJson`，兼容 WorkQueue 风格异步回调。
- **并发控制**：全局默认最多 6 路并行（`DefaultMaxConcurrentRequests`），超出部分排队；`OnUpdate` 驱动队列调度。
- **取消**：`Cancel(requestId)` / `CancelAll()`，Release 时自动 CancelAll。
- **全局配置**：`SetBaseUrl`、默认 Header（`SetDefaultHeader` / `RemoveDefaultHeader`）。
- **运行时统计**：`ActiveRequestCount` / `PendingRequestCount`。

## 职责边界

| 模块 | 职责 |
|------|------|
| Patch + YooAsset | 热更资源包下载 |
| **HttpManager（L0）** | REST API：公告、登录网关、CDN 配置、埋点等 |
| NetWorkManager（L3，已实现） | Gate 长连接与登录 RPC，见 [NetWorkManager.md](NetWorkManager.md) |

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Http/HttpManager.cs` | 对外唯一入口 |
| `Core/Http/HttpMethod.cs` | GET / POST / PUT / DELETE |
| `Core/Http/HttpRequestConfig.cs` | 超时、Header、ContentType |
| `Core/Http/HttpResponse.cs` | 响应 DTO（Success / Failure 工厂） |
| `Core/Http/HttpRequestHandle.cs` | 请求 ID，用于 Cancel |
| `Core/Http/Internal/UnityWebRequestHandler.cs` | UWR 封装 + UniTask |
| `Core/Http/Internal/HttpRequestQueue.cs` | 并发队列 + HttpWorkItem |
| `Core/Http/Internal/IHttpRequestInternal.cs` | 单次请求 Abort 契约 |

## 架构简图

```
业务代码
   ├─ GetAsync/PostJsonAsync ──▶ HttpRequestQueue ──▶ UnityWebRequestHandler
   └─ Get/PostJson(callback) ──▶ HttpWorkItem ──▶ HttpResponse
              │
              ▼
         HttpManager
              │
              ├─ 默认 Header / BaseUrl
              └─ MaxConcurrentRequests（默认 6）
```

## 与 GameContext 集成

- 注册位置：`GameContext.RegisterGameManagers()` 中 L0：
  `AddGameManager<HttpManager>(GameManagerName.HttpManager)`
- Init 顺序：EventManager → FsmManager → ObjectPoolManager → **HttpManager** → ...
- Update：`HttpManager.OnUpdate` 驱动 `HttpRequestQueue.Update()` 调度 pending 请求。
- Release 顺序：逆序释放，自动 `CancelAll()` 并清空默认 Header / BaseUrl。
- 安全访问：`HttpManager.TryGetInstance(out var mgr)`。
- 启动任务：无 WorkQueue 预热，Init 后立即可用。

## 对外 API

### 异步（推荐）

```csharp
HttpManager.Instance.SetBaseUrl("https://api.example.com");

HttpResponse response = await HttpManager.Instance.GetAsync("/ping");
if (response.IsSuccess)
    GameLogger.Log(response.Body);

HttpResponse loginResponse = await HttpManager.Instance.PostJsonAsync("/user/login", "{\"name\":\"test\"}");
```

### 回调

```csharp
HttpRequestHandle handle = HttpManager.Instance.Get("/ping", response =>
{
    if (response.IsSuccess)
        GameLogger.Log(response.Body);
});

HttpManager.Instance.Cancel(handle.Id);
```

### 全局配置

```csharp
HttpManager.Instance.SetBaseUrl("https://api.example.com");
HttpManager.Instance.SetDefaultHeader("Authorization", "Bearer token");
HttpManager.Instance.RemoveDefaultHeader("Authorization");
HttpManager.Instance.SetMaxConcurrentRequests(6);
```

## HttpRequestConfig 默认值

| 字段 | 默认 | 说明 |
|------|------|------|
| TimeoutSeconds | 30 | 映射为 `UnityWebRequest.timeout` |
| MaxRetryCount | 0 | 首版预留，未启用重试 |
| ContentType | application/json | POST/PUT 默认 Content-Type |

## HttpResponse 字段

| 字段 | 说明 |
|------|------|
| IsSuccess | UWR 结果为 Success |
| StatusCode | HTTP 状态码 |
| Body | 文本响应 |
| RawData | 二进制响应 |
| ErrorMessage | 网络/协议/取消错误信息 |
| ResponseHeaders | 响应头只读字典 |

## 日志

- 通道：`Game.Logger.Channel.NetWork`（源码中写全名，避免与 `Cysharp.Threading.Tasks.Channel` 歧义）。
- 内容：URL、Method、StatusCode、耗时、异常信息。

## 已知限制（首版）

- 不含自动重试、HTTPS 证书 Pinning、multipart 上传、大文件断点续传。
- 不与 Patch Procedure 混用；资源下载继续走 YooAsset。
- 长连接协议由 NetWorkManager 负责（待建设）。

## 后续扩展（未实现）

- 自动重试（指数退避）
- Luban 配置表驱动 BaseUrl / Timeout
- EventManager 广播请求完成事件
- Editor 调试窗口

## 参考

- 启动与 Manager 生命周期：[GameCore.md](GameCore.md)
- 框架索引：[FrameWork.md](FrameWork.md)
