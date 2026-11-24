# RedDotManager

L4 红点树。父节点计数由子节点汇总。源码位于 `Assets/Scripts/HotPatch/Core/RedDot`。对外入口：`RedDotManager.Instance`。`OnInit` 时调用 `RedDotPathsRegistration.RegisterAll`。

## 职责概览

- **静态节点**：`RegisterNode`、`SetRedDot`、`GetRedDot`、`GetSelfRedDot`、`GetState`。
- **动态节点**：`RegisterDynamicNode(parentHash, childId)`，用父路径和子 Id 定位叶子。
- **监听**：`AddListener` / `RemoveListener`。状态变化时回调 `RedDotState`。
- **清理**：`ClearNode`、`ClearNodeRecursive`、`RemoveDynamicLeafNode`。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/RedDot/RedDotManager.cs` | 对外入口 |
| `Core/RedDot/Internal/RedDotTrie.cs` | 树结构 |
| `Core/RedDot/Internal/RedDotDataStore.cs` | 计数与类型 |
| `Core/RedDot/Generated/RedDotPathRegistration.cs` | 启动时注册静态路径 |
