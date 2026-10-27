---
name: superpowers-workflow
description: 复杂需求的标准 Superpowers 工作流。启用前必须先询问用户；用户同意后按三阶段执行：设计原因确认 → AskQuestion 多选题 → 设计文档（含原因/问答/规格）→ writing-plans → 实现。触发场景：新功能、较大改动、多步任务、需先设计再实现、跨模块架构。
---

# Superpowers 工作流（本项目）

默认使用简体中文与用户沟通。复杂需求**不要自行启用** superpowers；必须先询问用户是否走本流程。

## 何时启用

| 适用 | 不适用 |
|------|--------|
| 新模块 / 新功能 | 单文件小改、一行修复 |
| 跨多文件、多 Manager 的架构改动 | 纯问答、查代码 |
| 需先对齐方案再写代码 | 用户已给出完整 spec 且仅要求照做 |
| 多 Phase / 跨会话任务 | 用户明确说「直接实现、跳过设计」 |

## 启用询问（必须）

使用 **AskQuestion** 让用户选择，不要要求手输 A/B/C/D：

- Superpowers 完整流程（推荐）
- 仅 brainstorming（只产出设计，不写代码）
- 跳过，直接实现

用户未明确同意前：**不要**读取 superpowers 插件 skill，**不要**创建 `docs/superpowers/` 下文档，**不要**写实现代码。

---

## 三阶段流程（核心）

用户同意完整流程后，严格按顺序执行：

```
阶段 1：上下文 + 设计方向（含原因） → 用户确认
    ↓
阶段 2：AskQuestion 多选题澄清细节 → 方案确定
    ↓
阶段 3：写入设计文档 → writing-plans → executing-plans / subagent-driven-development
```

### 阶段 1 — 梳理上下文 & 设计方向

**目标：** 让用户理解「为什么要这样设计」，而不是直接给实现细节。

1. 探索项目上下文（相关源码、DevRecord、已有 Manager / 第三方依赖）。
2. 结合市面常见做法与**本项目现状**，给出：
   - 推荐的设计方向（1 个主推荐 + 简要对比）
   - **设计原因**：每条关键决策写清「为什么」（对齐现有框架、边界划分、Init 顺序、与 Patch/YooAsset 等衔接等）。
3. 使用 **AskQuestion** 请用户确认是否认可该方向：
   - 选项示例：`认可，进入细节澄清` / `需要调整（我会在下一条说明）`

**阶段 1 禁止：**
- 不要在此阶段写代码或创建 `docs/superpowers/plans/` 实现计划。
- 不要用纯文字 A/B/C/D 让用户手输；确认与后续选择题一律用 **AskQuestion**。
- 不要跳过「设计原因」直接列 API 或文件清单。

### 阶段 2 — 多选题澄清细节

**目标：** 在方向已确认的前提下，用结构化选择题锁定方案细节。

1. **一次一题**（或逻辑上强相关的一小组），使用 **AskQuestion** 提供 2–4 个选项；需要时标注 `(推荐)`。
2. 典型议题：Phase 1 范围、释放策略、包范围、调试工具、与相邻 Manager 边界、是否迁移现有调用等。
3. 必要时再给出 **2–3 种架构方案** 供选择（仍用 AskQuestion），并说明 trade-off。
4. 全部问题结束后，用简短文字汇总「已确定方案」，再用 AskQuestion 做最终确认。

**阶段 2 禁止：**
- 不要一次抛出多个未结构化问题让用户自由发挥回答（除非用户主动选择「其他」并补充）。

### 阶段 3 — 设计文档 & 实现

**目标：** 将阶段 1–2 的结论沉淀为可执行的 spec，再进入实现。

1. **写入设计文档**（路径：`docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md`）。
2. 文档**必须包含以下三节**（顺序固定）：

#### §1 设计原因

- 背景与目标（1 段）
- 关键决策表：`决策 | 选择 | 原因`
- 与现有模块的边界（负责 / 不负责）
- 参考的本项目文件或 DevRecord 链接

#### §2 问答记录

- 按时间顺序记录阶段 1 确认 + 阶段 2 每道 AskQuestion：
  - `问题摘要`
  - `选项与用户的选中项`
- 便于后续复盘「为什么当时这样选」

#### §3 设计规格

- 架构、文件布局、对外 API、生命周期、错误处理、验收标准、Phase 1 不做项、Phase 2 预留
- 技术细节放这里；**不要在 §1 重复堆 API**

3. **Spec 自检**：无 TBD、无自相矛盾、Scope 适合单次实现计划。
4. **AskQuestion** 请用户审阅设计文档：`通过，进入 writing-plans` / `需要修改`。
5. 用户通过后，读取并执行 superpowers 插件 **writing-plans** → **executing-plans** 或 **subagent-driven-development**。
6. 实现过程中遵循项目 skill：`csharp-code-style`、Editor 改动加 `unity-editor-layout`、DevRecord 用 `dev-record`。
7. 声称完成前使用 **verification-before-completion**；遇到 bug 用 **systematic-debugging**。

**设计文档模板：** `docs/superpowers/specs/_template-design.md`

---

## 与 superpowers 插件 skill 的关系

| 步骤 | 使用 |
|------|------|
| 阶段 1–2 | **本 skill**（覆盖插件 brainstorming 中的提问顺序与 AskQuestion 要求） |
| 写 spec | **本 skill** § 文档三节结构 + 插件 brainstorming 的 HARD-GATE（未批准不写代码） |
| 写实现计划 | 插件 **writing-plans** → `docs/superpowers/plans/` |
| 执行 | 插件 **executing-plans** 或 **subagent-driven-development** |
| 完成验证 | 插件 **verification-before-completion** |

读取插件 `brainstorming` 时：**流程顺序以本 skill 为准**；插件中的「Ask clarifying questions one at a time」在本项目中**必须**通过 **AskQuestion** 实现。

---

## 产物路径

| 产物 | 路径 |
|------|------|
| 设计文档 | `docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md` |
| 实现计划 | `docs/superpowers/plans/YYYY-MM-DD-<topic>.md` |
| 模块文档（实现后） | `DevRecord/<Module>.md`（按 dev-record skill） |

---

## 反模式（禁止）

1. 复杂需求未询问用户是否启用 superpowers 就直接出 plan / 写代码。
2. 阶段 1 只给 API 清单，不写设计原因。
3. 用「请回复 A/B/C/D」代替 AskQuestion。
4. 设计文档缺少「设计原因」或「问答记录」任一一节。
5. 用户未批准 spec 就开始实现。
6. 未经用户要求 git commit 设计文档（可写入工作区，commit 由用户决定）。

---

## Checklist（Agent 自用）

- [ ] 已 AskQuestion 询问是否启用 superpowers
- [ ] 阶段 1：上下文 + 设计原因 + 方向确认
- [ ] 阶段 2：全部细节 AskQuestion + 方案最终确认
- [ ] 设计文档含 §1 设计原因、§2 问答记录、§3 设计规格
- [ ] 用户批准 spec
- [ ] writing-plans → 实现 → verification-before-completion
