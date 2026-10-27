# Debugger（GameDebugger）

第三方调试器框架，源码位于 `Assets/ThirdParty/GameDebugger`。程序集定义：`GameDebugger.asmdef`（运行时）、`GameDebugger.Editor.asmdef`（编辑器）。

## 职责概览

- 提供可扩展的**调试窗口树**（路径分隔 `/`），支持运行时浮窗叠加与编辑器独立窗口两种入口。
- 内置常用调试面板：控制台（Console）、场景层级（Hierarchy）、系统信息（Information/*）、内存分析（Profiler/Memory/*）、GM 命令等。
- 通过 `DebuggerRootGui` 统一运行时与编辑器的 IMGUI 绘制逻辑。

## 入口

| 入口 | 类 | 说明 |
|------|----|------|
| 运行时 | `WhosyourDaddy`（MonoBehaviour 单例） | 浮动图标（显示 FPS），按 `` ` `` 键切换全窗口；基于设计分辨率（1920×1080）缩放 |
| 编辑器 | `GameDebuggerEditorWindow` | **游戏框架 > 调试器** 或 **Ctrl+G**；独立 `DebuggerManager` 实例，不依赖运行时 |

## 关键路径

| 文件 | 说明 |
|------|------|
| `Interface/IDebuggerManager.cs` | 顶层管理器接口：窗口注册/选择/释放 |
| `Interface/IDebuggerWindow.cs` | 窗口生命周期接口：`Init → Enter → Update → Draw → Leave → Dispose` |
| `Interface/IDebuggerGroupWindow.cs` | 窗口组接口，含子窗口管理 |
| `Framework/DebuggerManager.cs` | 核心实现，构造窗口树 |
| `Framework/DebuggerManager.Register.cs` | 所有子窗口的注册（路径字符串）与 Dispose |
| `Framework/DebuggerWindowGroup.cs` | 层级窗口组，支持 `/` 分隔的路径递归嵌套 |
| `Framework/DebuggerWindowBase.cs` | 窗口抽象基类（模板方法），含 `DrawItem` / `GetByteLengthString` 工具方法 |
| `Framework/DebuggerRootGui.cs` | 共享 IMGUI 绘制：根标签页网格 + 递归组标签 |
| `Framework/WhosyourDaddy.cs` | 运行时入口：图标、缩放、拖拽、剪贴板 |
| `Framework/DebuggerActiveWindowType.cs` | 激活策略枚举：AlwaysOpen / OnlyOpenWhenDevelopment / OnlyOpenInEditor / AlwaysClose |
| `Framework/DebuggerClipboard.cs` | 剪贴板（编辑器/运行时双路径） |
| `Editor/GameDebuggerEditorWindow.cs` | 编辑器窗口入口 |
| `Operate/FpsCounter.cs` | FPS 计数器 |

## 窗口树

```
Console
GM
Hierarchy
Information/
  System
  Environment
  Screen
  Graphics
  Input/Summary, Touch, Location, Acceleration, Gyroscope, Compass
  Other/Scene, Path, Time, Quality, Web Player
Profiler/
  Summary
  Memory/Summary, All, Texture, Mesh, Material, Shader, AnimationClip, AudioClip, Font, TextAsset, ScriptableObject
Other/
  Settings（运行时窗口布局配置）
  Operations（占位，大部分已注释 //TODO）
```

## 架构简图

```
IDebuggerManager
  └─ DebuggerManager ── DebuggerWindowGroup (root)
       └─ DebuggerWindowGroup (子组, '/' 分隔)
            └─ DebuggerWindowBase → 叶子窗口 (Console, Hierarchy, ...)

入口: WhosyourDaddy (运行时) / GameDebuggerEditorWindow (编辑器)
共享绘制: DebuggerRootGui (static)
```

## 窗口开发要点

- 继承 `DebuggerWindowBase`，实现 `OnInit/OnEnter/OnUpdate/OnDrawScrollableWindow/OnLeave/OnDispose` 模板方法。
- 在 `DebuggerManager.Register.cs` 中用路径字符串注册（如 `"Information/System"`），含 `/` 则自动创建嵌套 `DebuggerWindowGroup`。
- `ConsoleWindow` 按 `Channel` 过滤日志，通过 `Application.logMessageReceived` 收集，解析格式化字符串中的 `[ChannelName]`。
- `HierarchyWindow` 注意编辑器下 DontDestroyOnLoad 场景的频繁请求问题（历史修复）。

## GM 命令系统

GM 窗口（`SubDebuggerWindows/GMWindow.cs`）是独立于 `DebuggerWindowBase` 的轻量子系统，不走标准窗口生命周期。

### 关键路径

| 文件 | 说明 |
|------|------|
| `SubDebuggerWindows/GMWindow.cs` | GM 主面板：文本输入 + 子窗口管理 |
| `SubDebuggerWindows/GMSubWindow/GMSubWindowBase.cs` | GM 子窗口抽象基类 |
| `SubDebuggerWindows/GMSubWindow/GameSettingWindow.cs` | 示例 GM 子窗口（占位） |
| `Operate/GameMasterCtrl.cs` | F1–F12 快捷键控制器（骨架） |

### 架构特点

- **GM 子窗口不走 `DebuggerWindowBase` 生命周期**，使用独立的三方法契约：`OnInit()` → `Show()`（每帧） → `OnRelease()`。
- `GMWindow` 两模式切换：
  - **主面板模式**：显示文本输入框 + "发送"按钮
  - **子窗口模式**：显示 "返回" 按钮 + 子窗口 `Show()` 内容
- `ShowSubWindow<T>()` 泛型方法创建并切换子窗口，`"返回"` 按钮释放并回到主面板。

### 当前实现状态

| 功能 | 状态 | 说明 |
|------|------|------|
| 文本输入框 + 发送按钮 | **桩代码** | "发送"仅调用 `Logger.Log("Send")`，未读取 `_inputText` |
| 子窗口切换 | 已完成 | `GameSettingWindow` 已接线 |
| `GameSettingWindow` | **桩代码** | 仅一个 "Test" 按钮，日志输出 "hhh" |
| `GameMasterCtrl` 快捷键 | **骨架** | `_keyCodeList` 含 F1–F12，`Update()` 为空，无轮询/分发 |
| 命令解析与执行管线 | **未搭建** | 无命令注册、无快捷键映射、无文本输入解析 |

### 待开发

- GM 命令注册/解析/分发管线
- `GameMasterCtrl` 中 F1–F12 快捷键轮询与命令映射
- `GMWindow` 文本输入解析与命令执行
- 实际业务 GM 命令（如设置窗口、资源管理、场景跳转等）

## 已知注意点

- `WhosyourDaddy` 类名沿用上游风格，未做本地化命名。
- `ObjectPoolInformationWindow` 已对接 `ObjectPoolManager.GetPoolSnapshot()`（路径：**Profiler/Object Pool**）。
- `QualityInformationWindow` 已对接 `QualityManager.GetCurrentTierInfo()`（路径：**Information/Other/Quality**），支持 Auto/手动切档与目标 FPS 调试。
- `OperationsWindow` 内大部分功能代码已注释（//TODO），暂不可用。
- `GameMasterCtrl` 的 `Update()` 为空，F1–F12 GM 快捷键逻辑尚未实现。
- `Other/Settings` 窗口依赖 `WhosyourDaddy.Instance`，仅在运行时可用。

## 参考

- 导入路径：`Assets/ThirdParty/GameDebugger/`
