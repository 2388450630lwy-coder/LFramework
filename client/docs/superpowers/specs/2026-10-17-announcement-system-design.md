# 公告系统（Announcement）设计规格

> 日期：2026-10-17  
> 状态：已审阅  
> 关联计划：`docs/superpowers/plans/2026-10-17-announcement-system.md`  
> 外部协议：`D:\webblog\UNITY-NOTICE-INTEGRATION.md`（2026-10-13）

---

## 1. 设计原因

### 1.1 背景与目标

客户端需从 CDN 只读拉取 `manifest.json` 与环境公告 JSON（schema v2），校验原始字节 SHA-256 后展示页签/列表/详情，并支持离线缓存与失败降级。工程已有 `AnnouncementGUI` Prefab 与 `GameManagerName.AnnouncementManager` 预留位（`GameContext` 第 52 行仍注释），尚无运行时逻辑。

**Phase 1 目标：** 在 **editor** 环境对接真实测试公告；实现分层 Internal 模块（命名统一 `Announcement*`）；在 **公告 UI Load（`DoLoad`）** 时执行 CDN 与本地版本对比、拉取/降级，并按业务规则决定是否 **Show** 面板；绑定三语（协议 `cht/en/kr`）与 TMP 富文本白名单。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 模块命名 | 全部 `Announcement*`，不用 `Notice*` | 与 `AnnouncementManager` / `AnnouncementGUI` 及 L4 枚举一致 |
| 内部分层 | Manager 门面 + **单个** Internal 协作类（CDN/磁盘/图片/已读） | 逻辑仍按集成文档 §7 划分，但**尽量少文件**，不拆 Transport/Repository 等多文件 |
| 文件数量 | Phase 1 **新增 4 个 .cs** + 改 `GameContext` | 用户要求：尽量少的添加、不过度拆分 |
| 环境配置 Phase 1 | 硬编码 **editor** CDN 根 URL；pre/prod 常量占位 | 用户确认；构建注入留 Phase 2 |
| 语言映射 | `ZhCN`→`cht`；字段回退：当前语言→`cht`→`en`→`kr`→空 | 协议无简中字段；与 `LocalizationManager` 并存 |
| 已读存储 | `LocalDataPrefs.Global`（env + 公告 id） | 用户选择；Phase 2 可改 Player 账号维度 |
| 红点 | Phase 1 仅 UI 层（列表/入口），不接 `RedDotManager` | 用户选择；RedDot 路径生成留后 |
| 刷新触发 | **Announcement UI `DoLoad` 路径**（非全局限时轮询） | 用户指定「Announcement Load 的时候」 |
| CDN 对比与弹出 | 见 §3.4 状态机 | 用户自定义：3 次失败读本地；无本地不弹；有则弹；成功则 version 相同用本地，不同则拉取保存再弹 |
| 网络栈 | `HttpManager.GetAsync` + `DownloadManager`（图片/大文件落盘） | 已有 UniTask、超时/重试配置；不引入第二套 HTTP |
| JSON | Newtonsoft.Json | 清单含 `Dictionary`；工程已用 |
| 时间 | `startAt <= now < endAt`（UTC Unix 秒）；无服务器时间则 `DateTimeOffset.UtcNow` | 集成文档 §3；后续可接 NetWorkManager |

### 1.3 边界（负责 / 不负责）

| 负责 | 不负责 |
|------|--------|
| manifest/公告 JSON 下载、哈希与 size 校验、按 env 磁盘快照 | GitHub API、发布 Token |
| 过滤非法条目、排序、语言回退、TMP 富文本 sanitize | 协议外标签、HTML、文本内嵌资源加载 |
| 图片按 manifest `fileName` 按需下载、哈希文件缓存、LRU 预算 | 一次加载全部图片 |
| `AnnouncementUIModule` Load 时同步/异步准备数据并控制是否 Show | 登录流程全局自动弹窗（除非业务显式 Open 模块） |
| Editor 调试窗（可选）：强制 env、清缓存、看 version | Pre/Prod 真机验收（Phase 1 清单可为空，不视为致命错误） |

### 1.4 参考

- 本项目：`Assets/Scripts/HotPatch/Core/Common/GameContext.cs`、`HttpManager`、`DownloadManager`、`LocalizationManager`、`LocalDataPrefs`、`AnnouncementGUI`、`BaseUIModule.DoLoad`
- 协议：`D:\webblog\UNITY-NOTICE-INTEGRATION.md`
- DevRecord：`DevRecord/FrameWork.md`（L4 AnnouncementManager）

---

## 2. 问答记录

### 2.1 流程与架构

| 步骤 | 问题/摘要 | 用户选择 |
|------|-----------|----------|
| Superpowers | 下一步怎么走？ | Superpowers 完整流程 |
| 架构 | 分层 + 命名 | 推荐分层，**命名全部 Announcement** |
| 环境 Phase 1 | editor/pre/prod 来源 | 硬编码 editor URL，Pre/Prod 占位 |

### 2.2 细节澄清

| # | 问题 | 用户选择 |
|---|------|----------|
| 1 | ZhCN 与 cht/en/kr | ZhCN→cht；回退链 当前→cht→en→kr→空 |
| 2 | 已读存储 | `LocalDataPrefs.Global` |
| 3 | 刷新/弹出 | 自定义：先对比 CDN；失败 3 次→本地，无本地不弹，有本地则弹；成功且 version 同→本地，不同→拉取保存再弹 |
| 4 | 触发时机 | **Announcement Load 时** |
| 5 | RedDotManager | Phase 1 仅 UI 红点，不接 RedDotManager |

### 2.3 文档确认

| 问题 | 用户选择 |
|------|----------|
| 认可方案并写入 spec + plans | 认可，写入 design spec + plans 文件 |
| 文件粒度 | 尽量少的添加、少拆文件 → **4 个新 .cs**，Backend 单文件，UI 不拆 Presenter，Editor 窗 Phase 1 不做 |

---

## 3. 设计规格

### 3.1 架构

```text
AnnouncementUIModule.DoLoad
    → AnnouncementManager.PrepareForUiLoadAsync(cancelToken)
        → AnnouncementBackend（Internal 单文件：HTTP、快照、图片磁盘、已读）
        → Manager 内：过滤/排序/语言/Prepare 状态机/图片 Sprite/富文本 sanitize
    → 根据 PrepareResult 决定是否 Show；列表/详情绑定写在 UIModule 内

AnnouncementManager : GameSingleObject<AnnouncementManager>  // L4 门面
```

数据流（Load 时）：

1. 读本地 active 快照（若有）。
2. GET `{baseUrl}manifest.json?ts={utcSeconds}`，最多 **3 次**尝试（15s 超时，间隔 1s/3s + 抖动，可配置）。
3. **失败**：无本地完整快照 → `ShouldShow=false`；有本地 → 用本地数据，`ShouldShow=true`（有有效公告条目时）。
4. **成功**：`manifest.version` 与本地 active 相同且快照文件完整 → 不重复下载 JSON，用本地；否则下载 `{env}_notice_data.json` 对应 `fileName`，校验 size+SHA256，解析过滤，原子切换快照。
5. UI Show 后 UIModule 拉取当前选中项 banner/content 图（并发上限 3）。

### 3.2 文件布局（精简）

**新增 4 个运行时脚本**（+ 修改 `GameContext.cs`）。协议与行为不变，仅合并物理文件；类内用 `#region` 或 partial 保持可读即可。

```text
Assets/Scripts/HotPatch/Core/Announcement/
  AnnouncementTypes.cs          // DTO + AnnouncementPrepareResult + 环境/baseUrl 常量（editor 硬编码）
  Internal/
    AnnouncementBackend.cs      // 唯一 Internal：路径/哈希校验、HTTP 下载、manifest 对比、快照读写、图片文件缓存、Global 已读持久化
  AnnouncementManager.cs        // GameSingleObject：Prepare 状态机、业务过滤/排序/语言、Sprite 与富文本、对外 API

Assets/Scripts/HotPatch/GamePlay/UI/Announcement/
  AnnouncementUIModule.cs       // DoLoad/Show 条件 + SimpleListView 绑定（不单独 Presenter 文件）

Assets/Scripts/HotPatch/Core/Common/GameContext.cs   // 取消注释注册
```

**Phase 1 不新增：** `AnnouncementDebugWindow`、独立 Presenter、TabItemView、多个 Hash/Transport 小文件。需要清缓存时用 PersistentData 目录或 Phase 2 再加 Editor 窗。

磁盘缓存（与协议一致，env 隔离）：

```text
{ persistentDataPath }/AnnouncementCache/{env}/
  active.json
  snapshots/{version}/manifest.json
  snapshots/{version}/announcement.json
  images/{FileHash}.bin
  read-state.json                           // Global prefs 亦可镜像到此，以实现为准
```

Phase 1 常量：

- `editor` base：`https://www.lwyzyc.com/game-notices/editor/`
- 公告键：`editor_notice_data.json`
- pre/prod：URL 与键名常量占位，Repository 支持切换但默认 editor

### 3.3 对外 API（AnnouncementManager）

```csharp
// Load 前/DoLoad 内调用；合并并发，同一时刻仅一次进行中的 Prepare
UniTask<AnnouncementPrepareResult> PrepareForUiLoadAsync(CancellationToken cancellationToken = default);

// 供 UIModule / 入口按钮
IReadOnlyList<AnnouncementTabViewModel> GetVisibleTabs();
IReadOnlyList<AnnouncementItemViewModel> GetItems(int tabId);
void SelectItem(string itemId);
UniTask<Sprite> GetBannerSpriteAsync(string itemId, CancellationToken ct);
UniTask<Sprite> GetContentSpriteAsync(string itemId, CancellationToken ct);
void MarkRead(string itemId);

event Action DataChanged;

// 生命周期
void CancelUiRequests();  // Hide/Dispose 时取消视图 generation token
```

`AnnouncementPrepareResult` 字段语义：

- `Success` / `UsedLocalFallback` / `HasDisplayableData`
- `ShouldOpenPanel`：有可展示数据且满足产品「弹出」条件（Load 流程用）
- `ActiveVersion`：manifest.version 字符串

### 3.4 Load 弹出状态机（Phase 1）

| 步骤 | 条件 | 行为 |
|------|------|------|
| A | manifest 请求 3 次均失败 | 若本地快照有效 → 加载本地，`ShouldOpenPanel = HasDisplayableData`；否则 `ShouldOpenPanel = false` |
| B | manifest 成功，version == 本地且文件齐全 | 使用本地快照，不下载 JSON；`ShouldOpenPanel = HasDisplayableData` |
| C | manifest 成功，version 不同或本地缺失 | 下载并校验公告 JSON → 原子写快照 → `ShouldOpenPanel = HasDisplayableData` |
| D | schemaVersion != 2 | 记录错误，保留最近有效缓存，走 A 的本地分支逻辑 |
| E | JSON/图片 404 | manifest 刷新一次（防发布窗口）；仍失败则降级本地/占位图 |

**说明：** 「弹出」指 `AnnouncementUIModule` 在 Prepare 完成后若 `ShouldOpenPanel` 为 true 则进入 Show；若业务希望「仅手动打开不自动 Show」，可通过 `InitData` 传入 flags（Phase 1 默认 Load 即按上表）。

### 3.5 集成点

- **GameContext**：在 L4 注册 `AnnouncementManager`（依赖 L0 `HttpManager`、`DownloadManager`、L2 `LocalizationManager`）。
- **UIModule**：新建 `AnnouncementUIModule : BaseUIModule<AnnouncementGUI>`，override `DoLoad`：await Prepare → 条件 Show；列表/详情绑定均在本文件内；语言变更通过 `DataChanged` 刷新。
- **富文本**：`TxtContent.richText = true`，仅允许 `<b>`、`<color=#RRGGBB>`、`<size=N>`（size Clamp）。
- **已读**：详情正文成功渲染后 `MarkRead`；红点 UI：`showRedDot && !read && 时间有效`。

### 3.6 Phase 1 范围外 & Phase 2 预留

| Phase 1 不做 | Phase 2 预留 |
|--------------|--------------|
| Pre/Prod 构建注入 env、非 editor 验收 | ScriptableObject / CI 注入 `AnnouncementEnvironmentConfig` |
| RedDotManager 路径注册 | `RedDotPaths` 生成 + Binder |
| 已读按账号（Player prefs） | `SetPlayerId` 切换命名空间 |
| 5 分钟前台轮询、登录成功全局刷新 | `OnLaunchOver` 轻量 prefetch（不阻塞登录） |
| 游戏服务器时间 | `IServerTimeProvider` |
| 自动化 NUnit（工程暂无 Test Framework） | EditMode 协议测试程序集 |
| itemVersion / 内容变更重红点 | 内容 hash 或协议字段 |

### 3.7 验收标准

- [ ] Editor CDN 真实公告：页签、列表、详情、三语切换、TMP 富文本
- [ ] Pre/Prod 空 `files={}` manifest 不致命错误，UI 空状态
- [ ] manifest version 不变且不重复下载 JSON；变则仅拉必要文件
- [ ] SHA-256 / size 错误不覆盖旧快照
- [ ] manifest 3 次失败：无本地不 Show；有本地可 Show
- [ ] 中文文件名 URL、UTF-8 JSON 正常
- [ ] 快速切换公告/关闭 UI 时取消 token，迟到回调不覆盖
- [ ] 图片失败占位，不阻塞正文
- [ ] 日志含 env、version、revision、路径、HTTP 状态、校验失败原因（无 Token）
