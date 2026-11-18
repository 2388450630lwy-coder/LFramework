# UGUI 列表与页签

源 Prefab 和同名 UIModule 位于项目的 GUI 资源与脚本目录。先读实际使用的组件和对应样例。

| 场景 | 组件 | 项目参考 |
| --- | --- | --- |
| 少量固定页签、签到奖励、统计卡片 | `Game.Core.UI.SimpleListView.SimpleListView` | `ChatGUI` 的页签 |
| 单列或单行滚动，条目需要复用 | `SuperScrollView.LoopListView2` | `ChatGUI` 的消息列表 |
| 固定列或固定行的循环网格 | `SuperScrollView.LoopGridView` | `AcheivementGUI` 的成就列表 |

## SimpleListView

- 序列化 `_contentParent` 和 `_itemPrefab`，内容容器预留一个模板。保留适合设计的 HorizontalLayoutGroup、VerticalLayoutGroup 或 GridLayoutGroup。固定长度展示组使用 `CanScroll = false`。
- 页签复用 `[UITabControl][SimpleListView]Tabs` 的双组件绑定。模板挂一个 UITab，通过数据设置 `Selected/Label` 和 `Normal/Label` 的本地化 Key，并刷新红点等状态。创建条目后调用 `UITabControl.RefreshTabs(false)` 收集活动实例，再按原默认页签索引选中，保留原切换事件。
- `SimpleListView.Clear()` 保留模板并清理内容容器里的其他子节点。固定标题、背景和独立奖励放在内容容器之外。

## 循环列表

- 层级使用 `[LoopListView2]MessageList/Viewport/Content/MessageItem` 或相应 `LoopGridView` 标签。列表根挂 ScrollRect 和循环组件，Viewport 负责裁剪，Content 作条目容器。确保 ScrollRect 的 Viewport、Content 引用与方向正确。
- 在循环组件的 `mItemPrefabDataList` 注册一个模板，单列项挂 `LoopListViewItem2`，网格项挂 `LoopGridViewItem`。按设计设置尺寸、列数和项间距。移除 Content 上会与循环组件争夺尺寸或位置的 LayoutGroup、ContentSizeFitter。条目内部可使用布局组件。
- 条目及 Content 上保持可用的图形射线与裁剪，同时让从条目命中的拖拽找到根 ScrollRect。多余的子级循环组件实现了 `IDragHandler`，会优先接收拖拽并使根 ScrollRect 收不到事件。列表根或视口也应覆盖空白区域的射线。
- 有空状态时，将 `[GameObject]EmptyState` 放在列表同级、覆盖相同区域，按数据数量显示，并关闭装饰文字的 Raycast Target。
- 每次取出复用项都更新文案、图标、进度和可见状态。一次性注册该实例的按钮监听，绑定时使用条目相对路径。动态高度项在返回前完成布局重建，让循环组件读取实际高度。
- 在界面挂到 Canvas 且可见后刷新视口。若 `InitListView` 在父节点就位前执行，在 `OnShow` 调用 `ResetListView` 后再定位首项。页签和重开沿用同一入口，保留原有滚动方向和默认位置。
- 把现有静态示例迁成展示数据时，保留数量、顺序、样式和按钮反馈。运行时接入业务数据后，由对应 UIModule 使用正式数据来源。

## 验证

核对模板引用、组件归属和生成路径。Play Mode 检查首次显示填满视口、页签切换与重开、从行内发起拖动、不同样式回收切换及按钮响应。滚动方向和内容尺寸须与当前屏幕下的实际布局一致。
