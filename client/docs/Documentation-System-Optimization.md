# 文档体系优化建议

> 状态：提案  
> 盘点日期：2026-08-18  
> 适用范围：Unity 客户端仓库（Unity 2022.3.17f1c1）  
> 重点背景：Editor Common 已完成组合式 `Session / Command` 重构，FSM 已接入

## 1. 目标与结论

本文档基于 `AGENTS.md`、`.agents/skills/`、`README*`、`DevRecord/`、
`Assets/Scripts/`、`*.asmdef`、Unity 生成的 `*.csproj`、`Packages/` 和
`ProjectSettings/` 的当前状态盘点。

当前仓库已有较丰富的“单模块说明”，短板不是文档数量，而是文档类型混杂、
缺少全局导航和跨模块的可执行流程。建议将文档分成四层：

1. 根 `README` 只负责项目定位、最短启动路径和文档入口。
2. `Docs/` 作为当前可信的架构、指南、规范和决策集。
3. `DevRecord/` 仅保留按时间追记的开发日志，不再充当架构文档主目录。
4. `.agents/skills/` 只保留 Agent 的强制执行规则，不与面向开发者的设计文档互相复制。

## 2. 项目架构与模块边界

### 2.1 运行时主链路

```text
Player 启动
  └─ Patch（AOT，Patch.asmdef）
       └─ ProcedureProcess / ProcedureSession
            ├─ 初始化 Res / Table / DLL 三个 YooAsset Package
            ├─ 版本、Manifest、下载与缓存流程
            ├─ HybridCLR AOT 元数据与热更 DLL 加载
            └─ 加载 GameApp 场景
                 └─ HotPatch / Assembly-CSharp
                      └─ GameInit → GameCenter → GameContext
                           ├─ L0：EventManager、FsmManager
                           ├─ L2：ConfigDataManager
                           └─ GameLoadCtrl / WorkQueue 启动任务
```

### 2.2 主要边界

| 边界 | 主要路径 | 责任 | 边界约束 |
|---|---|---|---|
| Patch / AOT | `Assets/Scripts/Patch` | 启动、资源更新、热更程序集加载、进场景 | 由 `Patch.asmdef` 分组；变更通常需重打母包 |
| HotPatch Core | `Assets/Scripts/HotPatch/Core` | Manager 生命周期、事件、FSM、配表访问 | 当前落在 `Assembly-CSharp`；通过 HybridCLR 更新 |
| Gameplay | `Assets/Scripts/HotPatch/GamePlay` | 业务玩法与 FSM 生成/用户扩展代码 | 存在生成代码与手写 partial 代码边界，需明确“勿手改”范围 |
| Tables | `Tables/` → `HotPatch/Tables` + `GameRes/Table` | Luban 源表、代码生成、JSON 数据 | 源表是输入，C# / JSON 是生成物；运行时依赖 Table Package |
| Editor Common | `Assets/Scripts/Editor/Common` | IMGUI 壳、Pane/Splitter/Toolbar/StatusBar、Session/Command | 不引用 Event/Luban/FSM 业务类型；能力优先组合，不继续膨胀基类 |
| Editor 工具 | `Assets/Scripts/Editor/{Event,Fsm,Luban}` | 事件调试、FSM 图、配表编辑 | 共用 Common 的视觉和交互壳；GraphView 只占主内容区 |
| ThirdParty | `Assets/Scripts/ThirdParty` | GameLogger、GameDebugger | 目前与主工程的编译隔离不完整，应记录上游来源和本地修改策略 |
| 资源 | `Assets/GameRes` | Res / Table / DLL 三包的源资源 | Collector 配置与 `PatchResourcesConfig` 的包名、顺序必须一致 |

### 2.3 编译与依赖现状

- Unity 版本为 `2022.3.17f1c1`，C# 项目目标为 `netstandard2.1` / C# 9。
- 自建 asmdef 仅见 `Patch.asmdef`；Editor、HotPatch Core、Gameplay 和两个 ThirdParty
  主要仍落在 Unity 默认程序集中。
- `*.csproj` 是 Unity 生成物，可用于快速核对编译文件集，但不应作为架构真实源。
- 核心包括 HybridCLR、Luban、UniTask、YooAsset 2.3.18、UGUI 和 Test Framework；
  目前未发现项目自有测试集或 CI 配置。
- `ProjectSettings` 保存构建目标、脚本后端、API 兼容级别、场景、HybridCLR 等环境真实源；
  文档应引用关键配置名，不要复制整份 YAML。

## 3. 现有文档覆盖与缺口

### 3.1 覆盖较好

| 主题 | 现有文档 | 评价 |
|---|---|---|
| 项目概览 | `README.md` / `README.en.md` | 已覆盖技术栈、目录、快速开始和 FAQ，但部分链接和实际现状有偏差 |
| Patch / YooAsset / HybridCLR | `DevRecord/Patch.md`、`YooAsset.md`、`HybridCLR.md` | 模块责任、运行链路和日常操作较完整，交叉内容略多 |
| 运行时 Core | `GameCore.md`、`EventManager.md`、`FsmManager.md`、`ConfigDataManager.md` | 关键 API、约定、Checklist 和相互链接较完整 |
| Editor 壳 | `EditorFramework.md` | 已记录组合式 Session/Command 方向、布局与迁移状态 |
| 第三方调试与日志 | `Debugger.md`、`Logger.md` | 有入口、路径、API 和已知问题 |
| Agent 规则 | `AGENTS.md` + `.agents/skills/` | 触发条件清晰，已覆盖 C#、Editor 布局和 DevRecord |

### 3.2 主要缺口

1. **没有单一文档首页**：`FrameWork.md` 是模块列表，但位于 DevRecord，
   不包含“我应该读哪一份”的路由。
2. **缺少程序集/热更边界文档**：Patch 是 AOT，HotPatch 落在
   `Assembly-CSharp`，但修改哪些代码需重打母包、asmdef 如何演进没有集中说明。
3. **缺少端到端构建/发布 Runbook**：相关步骤分散在 Patch、YooAsset、HybridCLR
   和 ConfigDataManager，容易漏掉母包、AOT 元数据、三包构建与 CDN 验证顺序。
4. **缺少测试和验证矩阵**：已引入 Test Framework，但未见自有测试；
   Session/Command、事件、FSM、Patch 各自需哪些 EditMode/PlayMode/真机验证没有约定。
5. **Editor 文档职责混杂**：`EditorFramework.md` 同时是当前架构、v1/v2 迁移纪录、
   布局规范和 Skill 草案；与 `.agents/skills/unity-editor-layout/SKILL.md` 重复。
6. **缺少生成物策略**：Luban C# / JSON、FSM `Generated/Gen` / `Generated/User`、
   HybridCLR `.bytes`、`Bundles/`、`*.csproj` 的所有者、是否提交和再生成命令应统一记录。
7. **缺少贡献与变更检查清单**：`AGENTS.md` 对 Agent 有约束，但人类开发者没有
   对等的分支、生成、编译、文档同步和提交前检查入口。
8. **缺少可追溯的架构决策**：Session/Command 的“组合优先”是长期边界，
   但目前嵌在模块文档中，没有 ADR 状态、决策与后果的完整记录。
9. **README 存在漂移**：代码规范链接指向不存在的
   `.cursor/skills/csharp-code-style.mdc`；项目结构未体现 `Editor/Common`、`Editor/Fsm`
   和 Session/Command；“Unity 2022.3+”也应区分精确锁定版本与可兼容范围。
10. **英文 README 的维护成本未定义**：两份 README 完整镜像，但没有说明
    中文是主文档、谁负责同步、什么变更必须双语更新。

## 4. 建议文档清单

“维护责任”建议先使用角色而不是个人名称；团队稳定后可通过
`CODEOWNERS` 映射到具体人员。

### P0：立即建立可用的文档主干

| 文档 | 目标读者 | 核心章节 | 维护责任 / 触发更新条件 |
|---|---|---|---|
| `Docs/README.md` 文档地图 | 所有开发者、Agent | 按任务导航、文档分类、真实源、状态标记 | 架构维护者；新增/移动/归档文档时 |
| `Docs/Architecture/Overview.md` 架构总览 | 新成员、模块负责人 | 系统上下文、Patch→HotPatch 启动链、模块边界、依赖方向、关键真实源 | 架构维护者；模块新增/删除、启动链、Package 或程序集边界变更时 |
| `Docs/Architecture/Assembly-and-Hotfix-Boundaries.md` | 框架、构建、热更开发者 | AOT/HotPatch/Editor 矩阵、asmdef 依赖、可热更范围、重打母包规则、生成 csproj 的定位 | 框架+构建负责人；增删 asmdef、HybridCLR 程序集列表或编译宏时 |
| `Docs/Guides/Build-and-Release.md` | 客户端、构建/发布人员 | 环境前置、母包、AOT 元数据、热更 DLL、Res/Table/DLL 三包、CDN、回滚和验收 Checklist | 构建负责人；版本、菜单、输出路径、包结构、CDN 或发布流程变更时 |
| `Docs/Editor/Editor-Framework.md` | Editor 工具开发者 | Common 边界、Session 状态模型、Command 执行模型、IMGUI/GraphView 接入模式、三种示例窗口、扩展 Checklist | Editor 框架负责人；Common 公开 API、Session/Command 协议或示例窗口变更时 |
| `Docs/Decisions/0001-editor-session-command-composition.md` | 架构与 Editor 开发者 | 上下文、决策、备选方案、后果、迁移状态 | Editor 框架负责人；决策被取代或约束发生实质变化时，原 ADR 不改写，新建 superseding ADR |

### P1：补齐高频开发与质量保障

| 文档 | 目标读者 | 核心章节 | 维护责任 / 触发更新条件 |
|---|---|---|---|
| `Docs/Getting-Started.md` | 新成员 | 精确 Unity/.NET 版本、首次打开、必需工具、配表生成、Editor Simulate 首跑、常见故障 | 客户端基础设施负责人；锁定版本、包、初始资源、菜单或首跑流程变更时 |
| `Docs/Guides/Testing-and-Verification.md` | 所有代码贡献者 | 编译矩阵、EditMode/PlayMode/真机分层、模块最小验证、生成文件检查、发布回归 | 测试/框架负责人；新测试集、CI、平台、关键链路或验收标准变更时 |
| `Docs/Guides/Generated-Artifacts.md` | 配表、FSM、构建开发者 | 源/生成物矩阵、勿手改路径、再生成命令、提交策略、差异审查 | 各生成器负责人；生成路径、模板、菜单、命令或提交策略变更时 |
| `CONTRIBUTING.md` | 人类开发者 | 分支/提交约定、代码风格入口、资产变更注意、最小验证、文档更新矩阵 | 仓库维护者；工作流、验收门槛、工具或贡献策略变更时 |
| `Docs/Modules/Third-Party-Inventory.md` | 框架、升级和合规负责人 | 依赖版本、来源、用途、本地修改、License、升级验证、退出方案 | 依赖负责人；`manifest.json`、内嵌第三方源码或本地补丁变更时 |

### P2：降低长期漂移和运维成本

| 文档 | 目标读者 | 核心章节 | 维护责任 / 触发更新条件 |
|---|---|---|---|
| `Docs/Operations/Troubleshooting.md` | 开发、构建、QA | 按现象索引；HybridCLR、Luban、YooAsset、Patch、Editor 工具的定位和恢复 | 当班维护者；同类问题重复发生或恢复步骤变更时 |
| `Docs/Operations/Configuration-Matrix.md` | 构建、QA、运维 | Editor/Intranet/Extranet/Formal、平台、脚本后端、Package/CDN 的非敏感配置矩阵 | 构建/发布负责人；环境、平台或配置字段变更时；不写入密钥 |
| `Docs/Glossary.md` | 新成员、跨职能团队 | Patch/HotPatch/AOT、Package、Session/Command、FSM/HFSM 等术语 | 架构维护者；新增核心术语或命名改变时 |
| `Docs/Decisions/README.md` + ADR 模板 | 做架构决策的开发者 | 状态、编号、不可变原则、取代关系、模板 | 架构维护者；出现跨模块、长期或高成本决策时 |

## 5. 现有文档的合并、拆分、归档与改名

| 现有文档 | 建议动作 | 目标位置 / 理由 |
|---|---|---|
| `DevRecord/FrameWork.md` | **改名并重构** | 迁为 `Docs/README.md`；从“已实现/待建设列表”升级为任务导航。同时修正 `FrameWork` 的非标准拼写 |
| `DevRecord/EditorFramework.md` | **拆分** | 当前架构/API 迁到 `Docs/Editor/Editor-Framework.md`；Session/Command 决策迁 ADR；历史迁移清单移到 Archive 或转为 issue；布局强制规则只保留在 Skill |
| `DevRecord/{Patch,YooAsset,HybridCLR}.md` | **保留分立，抽取重复** | 迁到 `Docs/Modules/`；共同的完整发布顺序只放 `Build-and-Release.md`，模块文档保留本模块细节并链接 Runbook |
| `DevRecord/ConfigDataManager.md` + `Tables/README.md` | **保留两层并减重** | `Tables/README.md` 仅作为目录就地快速命令；完整配表架构迁 `Docs/Modules/Config-Data.md`，避免两处越写越重 |
| `DevRecord/{GameCore,EventManager,FsmManager}.md` | **迁移并规范命名** | 迁 `Docs/Modules/`，保留模块级深度；文件名统一 PascalCase 或 kebab-case，不混用 |
| `DevRecord/{Debugger,Logger}.md` | **合并为第三方集成章或保留短文** | 若本地扩展继续增长则分立；否则收敛到 `Third-Party-Inventory.md` 的集成说明，减少过度文档化 |
| `DevRecord/DevRecord.md` | **保留但改名** | 建议为 `DevRecord/Development-Log.md`，只记时间性事实；旧内容按年拆到 `DevRecord/Archive/YYYY.md` |
| `README.md` | **缩减并修正** | 保留中文主入口；更新目录和 Skill 链接；详细模块内容改链接 `Docs/` |
| `README.en.md` | **保留或改为摘要，需明确策略** | 若无固定英文维护者，建议只保留项目摘要和指向中文 Docs，避免两份完整文档漂移 |
| `.cursor/skills/` | **确认兼容需求后归档** | 当前 `.agents/skills/` 是 `AGENTS.md` 声明的真实源。若 Cursor 仍在使用，应自动同步而非手工维护两份；否则归档旧副本 |

迁移期内不建议一次性删除旧文档。可在旧文档顶部加“已迁移”提示和新链接，
经过一个发布周期后再移入 Archive。

## 6. 推荐目录结构

```text
README.md
README.en.md                         # 可选：英文摘要或明确同步策略
CONTRIBUTING.md
Docs/
├─ README.md                          # 文档地图与状态索引
├─ Getting-Started.md
├─ Glossary.md
├─ Architecture/
│  ├─ Overview.md
│  └─ Assembly-and-Hotfix-Boundaries.md
├─ Editor/
│  └─ Editor-Framework.md
├─ Modules/
│  ├─ Game-Core.md
│  ├─ Event-Manager.md
│  ├─ FSM.md
│  ├─ Config-Data.md
│  ├─ Patch.md
│  ├─ YooAsset.md
│  ├─ HybridCLR.md
│  └─ Third-Party-Inventory.md
├─ Guides/
│  ├─ Build-and-Release.md
│  ├─ Testing-and-Verification.md
│  └─ Generated-Artifacts.md
├─ Operations/
│  ├─ Configuration-Matrix.md
│  └─ Troubleshooting.md
├─ Decisions/
│  ├─ README.md
│  ├─ 0001-editor-session-command-composition.md
│  └─ template.md
└─ Archive/                         # 已被取代的静态文档
DevRecord/
├─ Development-Log.md                # 最新日期在前
└─ Archive/
   └─ YYYY.md
.agents/skills/                      # Agent 执行规则，不作为人类架构文档主入口
```

## 7. 文档维护机制

### 7.1 文档类型与真实源

| 文档类型 | 应回答的问题 | 真实源 |
|---|---|---|
| README / Getting Started | 如何理解并跑起项目？ | 精确的 Unity 版本、Packages、可执行的菜单/命令 |
| Architecture | 系统为什么这样分，依赖如何流动？ | asmdef、启动入口、注册表、关键配置 |
| Module | 某模块如何使用和扩展？ | 公开 API、配置、用例和测试 |
| Guide / Runbook | 如何可重复地完成一项任务？ | 实际命令、输入/输出、失败恢复、验收结果 |
| ADR | 为什么选这个方案？ | 当时上下文、备选方案、决策和后果 |
| DevRecord | 某日实际完成了什么？ | 可验证的对话、差异、测试和提交 |
| Skill | Agent 执行任务时必须遵守什么？ | `AGENTS.md` 声明的 `.agents/skills/` |

### 7.2 Pull Request / 变更检查

建议为代码评审添加以下问题：

- 是否改变了模块责任、依赖方向、公开 API 或启动顺序？若是，更新 Architecture/Module。
- 是否改变了菜单、命令、路径、配置或发布步骤？若是，更新 Guide/Runbook。
- 是否改变了 asmdef、HybridCLR 程序集或 Patch/HotPatch 边界？若是，更新边界文档并评估 ADR。
- 是否改变了生成器、模板或输出路径？若是，更新 Generated Artifacts。
- 文档中的文件路径、菜单名、版本和命令是否仍可验证？

## 8. 实施顺序

1. **第一批（P0 导航与边界）**：建 `Docs/README.md`、架构总览、程序集/热更边界、
   Editor Framework 和 Session/Command ADR；修正根 README 断链。
2. **第二批（P0 可执行流程）**：从 Patch/YooAsset/HybridCLR/Config 文档抽取
   `Build-and-Release.md`，用一次 Editor Simulate 和一次真机发布演练验证。
3. **第三批（P1 迁移和减重）**：将现有模块文档迁到 `Docs/Modules`，
   留临时跳转页；同时补 Getting Started、Testing 和 Generated Artifacts。
4. **第四批（P2 治理）**：拆分 DevRecord 年度归档，决定中英文 README 策略，
   处理 `.cursor/skills` 副本，引入链接/路径检查。

## 9. 本提案的验收标准

- 新成员从根 README 出发，两次链接内能找到架构、配表、Editor 工具和发布流程。
- 任意模块文档都能回答责任、边界、入口、扩展方式、验证方式和维护责任。
- Session/Command 的“组合优先”同时有当前 API 文档和独立 ADR，不再与 Skill 全文重复。
- 发布人员只需一份 Runbook 即可完成母包、DLL、三包、CDN 和验收全链路。
- `DevRecord/` 中不再新增长期架构真实源；历史记录与当前文档可明确区分。

