# 配置驱动重复元素

少量配置驱动重复元素用 SimpleListComponent，大量用 LoopList。此规则来自用户要求，优先于历史 AnnouncementGUI 的组件选择。数量边界根据实际总量与复用需求判断，不固定为某个数字。

## 当前项目映射（2026-11-13）

| 规则名称 | 当前源码检索结果 | 生成处理 |
| --- | --- | --- |
| SimpleListComponent | 当前未找到同名类；有 Game.Core.UI.SimpleListView.SimpleListView | 生成前重查；若仍缺失，确认用户指定组件的位置或是否允许映射到现有 SimpleListView，不静默替代 |
| LoopList | 存在 SuperScrollView.LoopListView2 | 大量列表可使用此现有循环列表；绑定标签写 LoopListView2，不写不存在的 LoopList |

## 少量列表

若找到了 SimpleListComponent，读取其实际序列化字段与使用样例，连接内容容器、项模板及布局参数。只有真实挂载该类时才使用如 `[SimpleListComponent]RewardList` 的绑定名称。

若用户确认映射到现有 SimpleListView，读取 `Assets/Scripts/HotPatch/Core/UI/SimpleListView/SimpleListView.cs`。其 `_contentParent` 指向内容容器，`_itemPrefab` 指向项模板，缺模板会导致 Awake 失败；需要滚动时核对 ScrollRect、Viewport、Content 及 CanScroll 实际行为。此时标签应为 `[SimpleListView]RewardList`。

## 大量循环列表

读取 `Assets/Scripts/ThirdParty/SuperScrollView/Scripts/ListView/LoopListView2.cs` 与选用的现有 prefab 示例。实际组件为 SuperScrollView.LoopListView2，条目组件为 LoopListViewItem2。

- 核对同节点 ScrollRect 及其 Viewport、Content；方向与 ArrangeType 保持一致。
- 配置 `mItemPrefabDataList` 中的项模板、间距、初始创建数等，项模板使用所需的 LoopListViewItem2；具体参数按需求和当前组件实现设置。
- 内容条目由循环列表回收复用，不一次性为整个数据表实例化所有项，也不额外使用会争夺条目位置控制权的布局组件。
- prefab 提供结构与模板引用；初始化回调、表格数据读取和条目刷新属于运行时接入。只生成 prefab 时注明这些接入点尚未实现，不宣称能直接显示配置数据。
