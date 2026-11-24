# InputManager

L1 输入。基于 Unity Input System。源码位于 `Assets/Scripts/HotPatch/Core/Input`。对外入口：`InputManager.Instance`。启动队列中的任务名是 `LoadInput`。

## 职责概览

- **读取**：`GetVector2`、`GetAxis1D`、`IsPressed`、`WasPressedThisFrame`、`WasReleasedThisFrame`、`GetHoldDuration`、`GetSnapshot`。
- **上下文**：`PushContext` / `PopContext` / `ReplaceTopContext`，按优先级决定当前输入上下文。
- **屏蔽**：`PushBlocker` / `PopBlocker`，以及 `SetGlobalInputEnabled`。
- **设备**：键盘鼠标、手柄和移动端方案；`SetMobileControlUIVisible` 控制虚拟摇杆。
- **回调**：`RegisterAction` / `UnregisterAction`。`MatchInputSequence` 匹配按键序列。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Input/InputManager.cs` | 对外入口 |
| `Core/Input/Internal/InputContextStack.cs` | 上下文栈 |
| `Core/Input/Internal/InputBlockerRegistry.cs` | 输入屏蔽 |
| `Core/Input/Internal/InputDeviceDetector.cs` | 当前设备与方案 |
| `Core/Input/Internal/MobileControlHUDController.cs` | 移动端虚拟控件 |
