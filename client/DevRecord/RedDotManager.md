# RedDotManager

L4 红点树。父节点计数由子节点汇总。源码位于 `Assets/Scripts/HotPatch/Core/RedDot`。对外入口：`RedDotCtrl.Instance`（`GameController`，由 `ControllerManager` 注册）。`OnInit` 时调用 `RedDotPathsRegistration.RegisterAll(this)` 注册静态路径。业务红点由 `GamePlay/Model/RedDot/RedDotModel` 下的子模块（如 `AnnouncementRedDotModule`）驱动。

## 职责概览

- **静态节点**：`RegisterNode`、`SetRedDot`、`GetRedDot`、`GetSelfRedDot`、`GetState`。
- **动态节点**：`RegisterDynamicNode(parentHash, childId)`，节点 hash 为 `RedDotHash.ComputeDynamic(parentHash, childId)`，直接按 hash 查找。
- **监听**：`AddListener`（注册成功返回 `true`）/ `RemoveListener`。状态变化时回调 `RedDotState`。
- **清理**：`ClearNode`、`ClearNodeRecursive`、`RemoveDynamicLeafNode`。

## 设计约定

- **计数**：`TotalCount` 汇总子树全部计数，决定是否显示；`NumberCount` 只汇总 `Number` 类型，数字红点只显示它。
- **类型**：每个节点按类型位记录子节点类型计数，父节点类型增量更新；计数和类型都没变时不向上传播。
- **节点回收**：删除的动态叶子节点空位进入空闲栈，新节点优先复用。`RedDotTrie.NodeCount` 含空位（`PathHash == 0`），遍历时需跳过。
- **父节点先注册**：Trie 找不到父节点时会把子节点挂到根节点且不会再改挂。动态子节点需先注册父节点，公告条目通过 `AnnouncementRedDotModule.RegisterTabNode` 保证。
- **通知**：遍历监听快照，回调中注销的监听不再收到通知。
- **RedDotBinder**：`Awake` 隐藏全部红点子物体；`ClearDynamicNode` 恢复 Inspector 配置的静态路径；只在 `AddListener` 成功时标记已绑定。

## 关键路径

| 文件 | 说明 |
|------|------|
| `Core/RedDot/RedDotCtrl.cs` | 对外入口 |
| `Core/RedDot/RedDotBinder.cs` | UI 绑定组件 |
| `Core/RedDot/Internal/RedDotTrie.cs` | 树结构与空位复用 |
| `Core/RedDot/Internal/RedDotDataStore.cs` | 计数、类型与监听 |
| `Core/RedDot/Generated/RedDotPathRegistration.cs` | 启动时注册静态路径（由 `RedDotPathEditor` 生成） |
| `GamePlay/Model/RedDot/AnnouncementRedDotModule.cs` | 公告红点与 key 生成 |

## 已知问题

- Binder 在 `RedDotCtrl` 重建（Dispose 后重新 Init）期间保持激活时不会自动重新绑定，需要禁用再启用。
