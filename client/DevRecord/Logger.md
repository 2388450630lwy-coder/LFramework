# Logger（GameLogger）

第三方日志封装，源码位于 `Assets/Scripts/ThirdParty/GameLogger`（无独立 asmdef）。

## 职责概览

- 按 **通道（Channel）** 过滤日志；按 **优先级（Priority）** 映射到 `Debug.Log` / `LogWarning` / `LogError`。
- 支持富文本着色（通道色 + 优先级色），并暴露 `OnLog` 事件供自定义收集。
- **仅编辑器**下 `FatalError` 会弹出对话框并可选择 `Debug.Break()`（依赖 `UNITY_DIALOGS` 与 `UNITY_EDITOR`）。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Assets/Scripts/ThirdParty/GameLogger/Core/GameLogger.cs` | 运行时 API、通道与着色、`OnLog` |
| `Assets/Scripts/ThirdParty/GameLogger/Editor/GameLoggerEditor.cs` | 编辑器窗口：通道开关（`GameEditorWindow` 壳） |

## 对外 API（运行时）

- **日志**：`Logger.Log` / `LogWarning` / `LogError` / `LogFatalError`  
  - 参数：`(string message, Channel logChannel = Channel.Default, params object[] args)`，内部 `string.Format`，需注意占位符与参数个数一致。
- **通道**：`ResetChannels`、`AddChannel`、`RemoveChannel`、`ToggleChannel`、`IsChannelActive`、`SetChannels`；`Logger.AllChannels` 为全掩码。
- **事件**：`Logger.OnLog` → `(Channel, Priority, string finalMessage)`，在通过通道过滤且已输出到 `Debug` 后触发。

## 通道与扩展

- `Channel` 为 `[Flags]` 枚举，当前含 `Default` / `Patch` / `Resource` / `NetWork` / `UI` / `Localisation` / `Audio`。新增业务通道时：
  1. 在 `Channel` 中增加枚举值（2 的幂）。
  2. 在 `Logger.channelToColour` 中为该通道配置 Unity 富文本颜色名；未配置会在运行时 `Debug.LogError` 提示并回退为 `white`。
- 注释块内保留了多通道配色示例，可按需恢复并扩展。

## 优先级

| 枚举 | 行为概要 |
|------|-----------|
| `Info` | `Debug.Log` |
| `Warning` | `Debug.LogWarning` |
| `Error` | `Debug.LogError` |
| `FatalError` | 先按规则构造字符串；编辑器下弹窗后仍以 `LogError` 输出；可打断执行 |

## 编辑器窗口

- 菜单：**游戏框架 → 日志 → 日志窗口**。
- 继承 `GameEditorWindow`：顶栏「全部清除 / 全部选中」，主区 `EditorPane` 通道列表，底栏显示启用数。
- 列表中用 Toggle 切换通道；**仅在 Play 模式且 GUI 变更时** 调用 `GameLogger.SetChannels` 同步到运行时单例。
- `OnEnable` 时会执行一次 `GameLogger.SetChannels(_loggerChannels)`。
- 非 Play 时底栏为「未进入 Play」，仍可预勾通道。

## 已知注意点

- 类名 `Logger` 位于全局命名空间，与 Unity 或项目内其他 `Logger` 并存时需避免命名冲突（必要时可考虑 asmdef + 内部包装类，属后续重构范畴）。
- `FinalLog` 内方法名为 `ContructFinalString`（拼写与源码一致），修改源码时全局搜索即可。

## 参考

- 上游项目常见来源：[Unity-Logger (Semaeopus)](https://github.com/Semaeopus/Unity-Logger)（导入后路径与本仓库一致即可）。
