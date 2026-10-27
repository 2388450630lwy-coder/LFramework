# Announcement System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现 HotPatch 公告系统：CDN manifest v2 + 公告 JSON、磁盘快照、Load 时 CDN/本地对比与弹出策略，并绑定现有 `AnnouncementGUI`。

**Architecture:** **少文件**：`AnnouncementTypes` + `Internal/AnnouncementBackend` + `AnnouncementManager` + `AnnouncementUIModule`；Manager 承担业务与 UI 无关的编排，Backend 承担 IO；UI 逻辑全部在 UIModule。

**Tech Stack:** Unity 2022.3, C#, UniTask, HttpManager, DownloadManager, Newtonsoft.Json, TMP, SimpleListView

## Global Constraints

- 修改/新增 `.cs` 前读取并遵循 `.agents/skills/csharp-code-style/SKILL.md`
- 协议：`D:\webblog\UNITY-NOTICE-INTEGRATION.md`；设计 spec：`docs/superpowers/specs/2026-10-17-announcement-system-design.md`
- 命名：**Announcement***；**Phase 1 仅新增 4 个 .cs**，禁止再拆 Transport/Repository/Presenter 等独立文件
- Phase 1 env：硬编码 editor URL；pre/prod 仅占位常量
- 已读：`LocalDataPrefs.Global`；红点不接 RedDotManager
- Phase 1 **不做** Editor 调试窗（除非实现中确有必要，须先收窄 scope）
- Internal 命名空间：`Game.Core.Internal`（仅 `AnnouncementBackend.cs`）
- 完成每任务后 `git diff --check`；不主动 git commit

---

## File Map（仅这些）

| 文件 | 职责 |
|------|------|
| `Core/Announcement/AnnouncementTypes.cs` | Manifest/Data DTO、`AnnouncementPrepareResult`、editor baseUrl / 公告键常量 |
| `Core/Announcement/Internal/AnnouncementBackend.cs` | 路径与 URL 安全、SHA-256、Http 下载（3 次/15s）、快照读写、图片 `.bin` 缓存、已读 Global 存储 |
| `Core/Announcement/AnnouncementManager.cs` | `GameSingleObject`、Prepare 状态机、过滤/排序/语言、Sprite/富文本、对外 API |
| `GamePlay/UI/Announcement/AnnouncementUIModule.cs` | `DoLoad` + 条件 Show + 列表/详情/图片绑定 |
| `Core/Common/GameContext.cs` | 注册 `AnnouncementManager` |
| `DevRecord/AnnouncementManager.md` | 实现完成后简短模块说明（可选，1 文件） |

---

### Task 1: 类型与 Backend（IO 一体）

**Files:**
- Create: `AnnouncementTypes.cs`, `Internal/AnnouncementBackend.cs`

- [ ] **Step 1:** DTO 与 JSON 字段名一致；`AnnouncementPrepareResult` 同文件。
- [ ] **Step 2:** 环境常量：`https://www.lwyzyc.com/game-notices/editor/`，键 `editor_notice_data.json`。
- [ ] **Step 3:** Backend：`GetCacheRoot(env)`、`DownloadBytesAsync`（HttpManager + 重试）、manifest 拉取与 version 对比、公告 JSON 下载与 hash/size 校验、快照 temp→active、404 时 manifest 重刷一次。
- [ ] **Step 4:** Backend：已读 id 集合读写（Global prefs 或 `read-state.json` 二选一，实现内统一即可）。
- [ ] **Step 5:** 编译；`git diff --check`。

---

### Task 2: AnnouncementManager

**Files:**
- Create: `AnnouncementManager.cs`
- Modify: `GameContext.cs`

- [ ] **Step 1:** 实现 spec §3.4 Prepare 状态机，委托 Backend 做 IO。
- [ ] **Step 2:** 过滤/排序/语言回退（ZhCN→cht）；`DataChanged`；监听 `LanguageChangedEvent`。
- [ ] **Step 3:** 图片：Backend 取字节 → Manager 主线程建 Sprite；并发上限 3；Hide 时 `CancelUiRequests`。
- [ ] **Step 4:** 富文本白名单（Manager 内 private 方法即可，不单独文件）。
- [ ] **Step 5:** `GameContext` 注册 Manager；编译；`git diff --check`。

---

### Task 3: AnnouncementUIModule（含 UI 绑定）

**Files:**
- Create: `AnnouncementUIModule.cs`
- Modify: UIModule 注册点（与 Login 一致）

- [ ] **Step 1:** Override `DoLoad`：`await PrepareForUiLoadAsync`；无数据且不应弹则不 Show。
- [ ] **Step 2:** 绑定 `AnnouncementGUI` 的 Tab/List/详情/TMP；页签与选中逻辑；语言变更刷新。
- [ ] **Step 3:** 详情展示成功 `MarkRead`；列表项 UI 红点（不接 RedDotManager）。
- [ ] **Step 4:** Editor 拉 editor CDN 手工验收；`git diff --check`。

---

### Task 4: 验收与 DevRecord

- [ ] 对照 spec §3.7 与集成文档 §8 手工清单
- [ ] 可选：写 `DevRecord/AnnouncementManager.md`（API + Load 弹出规则 + Phase 2）

---

## 执行顺序

Task 1 → 2 → 3 → 4

## 下一步

用户批准后按 Task 实现；完成前 **verification-before-completion**。
