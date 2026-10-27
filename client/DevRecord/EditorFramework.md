# Editor 薄框架（IMGUI Chrome）

日期：2026-08-14  
状态：v2 演进中（组合式 Session / Command 已落地，FSM 已接入）

## v2 决策：组合优先、布局减法

v1 保留为兼容层，不再通过增加 `HasXxx`、`DrawXxx` 或窗口专属开关扩张基类。
新增窗口能力优先组合以下对象：

- `IEditorSession`：状态、上下文、脏标记、校验错误
- `IEditorCommand`：命令名称、可执行状态、执行入口
- 内容实现：IMGUI、UI Toolkit 或 GraphView，按窗口需求选择

`GameEditorWindow` 仍是纯 IMGUI 宿主；GraphView 窗口继续直接继承 `EditorWindow`，但通过
Session / Command 和 Common 视觉组件接入统一框架。Common 不引用 Event、Luban、FSM 等业务类型。

布局遵循“一个区域只表达一层信息”：

- 常态只有一条主 Toolbar；Play 等临时上下文才显示附加条
- 资源选择属于主 Toolbar；低频配置进入侧栏
- 页签文字已经表达页面含义时，不再重复绘制同名栏头
- 画布层级在画布提示中表达，通过“上层”返回，不常驻第二条路径栏
- 侧栏使用无边框内边距内容区；`HelpBox` 只表示提示、警告或真正分组

统一项目内自定义 `EditorWindow` 的**布局风格**和**壳代码**。壳用 IMGUI；GraphView 仅允许作为图画布。配套项目 skill 强制后续窗口走同一套风格。

## 问题

现有窗口（Luban / FSM / 事件 / Logger）布局和底层写法不一致：顶栏样式、分栏、状态栏、空态、菜单路径各自一套。只写 skill 无法消掉已复制的壳代码。

## 目标

- 同一视觉骨架：顶栏 → 主体（左栏 / 主区 / 侧栏可选）→ 底栏
- 同一套壳 API：`Assets/Scripts/Editor/Common/`
- 新窗口必须用这套壳；旧窗口逐步迁移
- Skill 把布局风格写死，避免 Agent 再发明第二套 UI

非目标（v1）：Odin / Toolbox / Dear ImGui；通用表格 / TreeView；一次改完所有旧窗；FSM Graph 基类。

## 架构

```
Skill（风格 + 强制使用）          框架（实现）
.cursor/skills/unity-editor-layout/   Assets/Scripts/Editor/Common/
                                      GameEditorWindow.cs
                                      EditorToolbar.cs
                                      EditorSplitter.cs
                                      EditorPane.cs
                                      EditorStatusBar.cs
```

窗口分区（必须一眼能分开）：

```
┌─ 顶栏 Toolbar ─────────────────────────────────┐
│  保存 / 刷新 / 新增（左）          次要操作（右） │
├─ 左栏 ──┬─ 主区 ────────────────┬─ 右栏(可选) ─┤
│  栏头    │  空态 HelpBox / 内容   │  栏头        │
│  内容盒  │                       │  内容盒      │
├─────────┴──────────────────────┴──────────────┤
│  底栏条：状态     extra         [未保存]  错误  │
└────────────────────────────────────────────────┘
```

命名空间：`Game.Editor.Common`  
不新建 asmdef。

### 槽位

| 槽位 | 谁画 | 默认 |
|------|------|------|
| Toolbar | 框架 + 业务填按钮 | 必有 |
| LeftPane | 业务 | 可选，宽 240，可拖 180–360 |
| Content | 业务 | 必有 |
| RightPane | 业务 | 可选，宽 280，可拖 220–400 |
| StatusBar | 框架 + 业务填文案 | 必有（调试窗可极简但仍走 API） |

三种窗：

| 类型 | 左 | 主 | 右 |
|------|----|----|----|
| 配表 / 资源 | 列表 | 表格 / 详情 | 无 |
| 图编辑（FSM） | 无 | GraphView | 属性 Tab |
| 调试 | 无 | Foldout 列表 | 无 |

### API（v1）

`GameEditorWindow`：纯 IMGUI 兼容宿主。`OnGUI` 固定顺序：Toolbar → Body → AfterBody（可选，如配表日志）→ StatusBar。简单窗口可继续覆盖各槽位；复杂能力通过 Session / Command 组合，不再扩张基类槽位。

静态 API（IMGUI 窗与 Graph 窗共用）：

- `EditorToolbar.Draw(drawLeft, drawRight)`
- `EditorToolbar.Button` / `Toggle`
- `EditorSplitter.DrawHorizontal(ref width, min, max, left, right)`
- `EditorPane.DrawHeader` / `EditorPane.BeginBox`
- `EditorStatusBar.Draw(status, isDirty, errorCount, extra)`
- `EditorStatusBar.Draw(IEditorSession)`
- `EditorToolbar.Command(IEditorCommand, width)`

打开窗口：`GetWindow<T>()` + 中文 `titleContent` + `minSize` + 菜单 `游戏框架/<模块>/<窗口名>`。

### FSM 接入（v1）

不做 `GameGraphEditorWindow`。`CreateGUI` 里用 `IMGUIContainer` 调同一套 Toolbar / Status / 侧栏静态 API；中间仍是 GraphView。

### 迁移顺序

1. 实现 Common  
2. 写 skill（布局风格是重点）  
3. 迁 `EventManagerDebugWindow` 验证  
4. Luban 壳已迁（日志仍在 `DrawAfterBody`，不进 Common）  
5. FSM 壳已迁：`IMGUIContainer` + Common 顶栏/侧栏/底栏，画布仍是 GraphView  
6. Logger 壳已迁：`GameLoggerEditor` 继承 `GameEditorWindow`

---

## Skill：布局风格统一（必须写进 SKILL.md）

Skill 路径：`.cursor/skills/unity-editor-layout/SKILL.md`  
触发：新建/修改 `Assets/Scripts/Editor/**`、`EditorWindow`、编辑器窗口、IMGUI 工具窗。

**Skill 的核心不是「怎么调用 API」，而是「画出来必须长得一样」。** 框架解决代码分叉，skill 解决视觉分叉。

### 总骨架（不可改）

```
┌─────────────────────────────────────────────┐
│ Tab 标题（中文短名）                          │
├─────────────────────────────────────────────┤
│ Toolbar  高频左 │ FlexibleSpace │ 低频右      │
├──────────┬──────────────────────┬───────────┤
│ LeftPane │ Content              │ RightPane │
│ （可选）  │                      │ （可选）   │
├──────────┴──────────────────────┴───────────┤
│ StatusBar  一行 miniLabel                    │
└─────────────────────────────────────────────┘
```

禁止：

- 顶栏不在最上、底栏不在最下
- 主区里再做一条「假顶栏」（除搜索条等二级 toolbar）
- 自定义深色背景色块冒充 Unity 原生窗（FSM 现状里手写 Color 顶栏，迁移后去掉）
- 新 UITK 壳（Toolbar / 侧栏 / 底栏）；GraphView 仅 Content
- 再手写一套 `HorizontalScope(EditorStyles.toolbar)`，必须走 `EditorToolbar`

### 顶栏

- 容器：`EditorStyles.toolbar`，贴窗口上沿，不要 `Space` 把顶栏顶下去
- 按钮：`EditorStyles.toolbarButton`，不要裸 `GUILayout.Button`
- Toggle：同样用 `toolbarButton` 风格
- 分组：相关操作挨在一起，组与组之间 `GUILayout.Space(8f)`
- 对齐：保存 / 刷新 / 新增 / 删除 **靠左**；打开目录 / 搜索 / 次要 **靠右**
- 宽度：短文案按钮 50–80；不要一排巨大按钮
- 文案：动词，中文，「保存」「刷新」「校验」，不要 `Save` / `OK1`
- 忙碌时整栏 `DisabledScope`，不要只禁一个按钮却留下可点的破坏性操作

### 左栏 / 右栏

- 左栏默认 240，右栏默认 280；用 `EditorSplitter`，禁止写死不可调宽
- 栏头：`EditorStyles.boldLabel` 一行标题，下面才是搜索 / 列表
- 列表搜索：`EditorStyles.toolbarSearchField`
- 选中项：`EditorStyles.helpBox`；未选中：`EditorStyles.label`
- 右栏多页：用 Toolbar 上的 Toggle 组或窗口内 Tab，不要自绘彩色 Tab 条
- 栏内滚动：`BeginScrollView`，不要把整窗撑爆

### 主区

- 空态：`EditorGUILayout.HelpBox(..., MessageType.Info/Warning)`，说明下一步；不要只写一个灰 Label
- 分组：`Foldout` / `helpBox` / `Space(8f)`；不要一长列无结构控件
- Inspector 式字段：`EditorGUILayout.PropertyField` 或 Label+Field 横排；左标签右值
- 主区顶部允许一条 **二级 toolbar**（例如查找栏），仍用 `EditorStyles.toolbar`，不得做成第二套主顶栏
- Play 依赖：非 Play 用 Warning HelpBox 提前 return，不要空白窗

### 底栏

- 永远一行，`EditorStyles.miniLabel`
- 固定顺序：`状态 | extra | [未保存] | 校验错误 N`
- 状态短词：`就绪` / `已保存` / `加载失败` / 进行中带秒数
- 脏：标题加 ` *`，底栏出现 `[未保存]`，必要时 `hasUnsavedChanges`
- 不要在底栏放按钮（复制日志等放主区或日志条）

### 尺寸与间距

| 项 | 值 |
|----|----|
| 标准窗 `minSize` | ≥ 640×360 |
| 复杂工具窗 `minSize` | ≥ 960×600 |
| 图编辑窗 `minSize` | ≥ 1024×640 |
| 左栏 | 240（180–360） |
| 右栏 | 280（220–400） |
| 组间距 | 8 |
| 顶栏与主体 | 不要大段空白；最多 `Space(4)` |
| 日志条高度（仅配表） | 约 140，可收起；不进 Common |

### 颜色与皮肤

- 只用 `EditorStyles` / `EditorGUIUtility.isProSkin` 能适配的原生样式
- 禁止窗口里写死 `new Color(0.19f, ...)` 当顶栏背景
- 错误文字可用轻度 redden `GUI.contentColor`，用完立刻还原
- 不引入 USS / 自定义 GUISkin（v1）

### 菜单与标题

- 菜单：`游戏框架/<模块>/<窗口名>`，不要 `Window/` / `Tools/` 新根
- 窗口标题：中文短名，与菜单最后一段一致
- 快捷键：与系统冲突时写在 MenuItem 第二参数；保存统一 Ctrl/Cmd+S（若该窗有保存）

### 数据操作（风格的一部分）

- 改资产：`Undo.RecordObject` + dirty；底栏能看出未保存
- 可编辑控件包在 `BeginChangeCheck` / `EndChangeCheck`
- 长任务：`DisplayProgressBar` 或底栏 `进行中 xs`，结束必须 Clear

### 反例（Skill 里要写死）

- FSM 式手绘深色顶栏 + 自定义 Button 颜色
- 事件窗顶栏用普通 `BeginHorizontal` + 裸 Button，无 toolbar 样式
- 有保存逻辑但标题/底栏看不出脏
- 左栏宽度写死 240 且不能拖
- 同一窗口混用 UITK 顶栏和 IMGUI 底栏（Graph 例外：仅 Content 为 GraphView）

### 参考实现

- 布局样本：`LubanEditorWindow`（顶栏 / 左列表 / 主表 / 底栏）
- 迁移后新样本：`EventManagerDebugWindow`（无左栏调试窗）
- 实现源：`Game.Editor.Common`
- 图编辑样本：`FsmGraphWindow`（IMGUI 壳 + GraphView 画布）
- 日志窗样本：`GameLoggerEditor`

---

## 风险

- FSM 壳已用 `IMGUIContainer`；GraphView 只占主区，侧栏可拖宽（220–400）
- Luban 仍有日志条，属于配表特有，不要强行塞进所有窗
- `GameDebuggerEditorWindow` 是第三方调试器入口，v1 不迁

## 验收

- 新 EditorWindow 不经 Common 壳 API 即视为不合格
- 三个模板窗（调试 / 配表 / 图）顶栏、底栏、HelpBox、菜单路径视觉一致
- Skill 触发改 Editor 代码时，Agent 不再发明自定义 Color 顶栏
