# TimerManager

L0 计时器。由 `OnUpdate` 推进，不使用协程。源码位于 `Assets/Scripts/HotPatch/Core/Timer`。对外入口：`TimerManager.Instance`。

## 职责概览

- **延时**：`AddDelay`，可选不受 `timeScale` 影响。
- **循环**：`AddLoop`，`repeatCount < 0` 时一直重复。
- **按帧**：`AddFrameDelay`。
- **取消**：`Remove(timerId)`、`RemoveByOwner(owner)`、`RemoveAll`。Release 时清空。

带 `owner` 的计时器可按持有者一次取消。界面池销毁模块时用这个收回延时销毁。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/Timer/TimerManager.cs` | 对外入口 |
| `Core/Timer/Internal/TimerScheduler.cs` | 调度与快照 |
