# 共享资源栏

## 职责

| 模块 | 职责 |
| --- | --- |
| `ItemModel` | 保存余额，通过 `GetItemCount(itemId)` 提供查询，通过 `ItemDataChangedEvent` 通知界面刷新。 |
| `ResourceComponent` | 管理一个共享实例，根据可见界面的申请、绘制顺序和模态遮罩决定父节点、显示内容和交互。 |
| `ResourceBarItemRenderer` | 渲染图标、余额和加号。条目复用或回收时解除旧的余额订阅。 |
| `SimpleListView` | 根据资源请求创建、复用和移除条目。 |
| `BaseUIModule` 与 `UIModuleManager` | 在模块显示、重新显示、隐藏和销毁时通知共享栏。普通栈、场景 UI 和自由 UI 都参与计算。 |

购买、领奖和强化由各自的业务模块处理，确认后的余额统一进入 Model。业务逻辑读取实际余额判断能否操作。

## 界面层级

共享栏挂在申请界面中。默认使用该界面的 `Main`，没有 `Main` 时使用模块根节点。也可以在请求中指定已有节点。

```text
大厅显示       UIRoot/MiddleLayer/LobbyGUI/Main/ResourceBar(Clone)
宝箱详情接管   UIRoot/PopupLayer/PopupChestInfoGUI/Main/ResourceBar(Clone)
暂无显示申请   UIRoot/UIPoolLayer/ResourceBar(Clone)（隐藏）
```

运行时通过 YooAsset 地址 `ResourceBar` 加载共享 Prefab。需要显示余额的 GUI 由模块声明请求。接管用的节点应位于所属弹窗遮罩之上，资源栏仍随该模块在 UI 层中的绘制顺序显示。

## 模块接入

模块通过 `IResourceBarOwner.ResourceBar` 声明请求，可通过 `Open`、`OpenAbove`、`OpenScene` 或 `OpenFree` 打开。每条 `ResourceBarEntry` 指定道具 ID 和是否启用加号，列表顺序决定横向排列。模块显示期间修改请求后，调用 `RefreshPresentation()` 立即生效。

`ResourceBar.prefab` 使用一个 `ResourceBarItem` 模板，条目宽度统一，模板内只有一个道具图标节点。`ResourceBarItemRenderer` 按道具 ID 读取 `Item.Icon` 的资源路径，通过现有图集加载接口显示。图标字段为空时隐藏图标，余额照常更新。条目复用时会释放旧图标并使未完成的旧加载失效。

| 请求或场景 | 行为 |
| --- | --- |
| `ResourceBarRequest.ShowWallet()` | 显示金币和钻石，复用界面的 `Main` 或根节点。大厅和宝箱详情使用此配置。 |
| `new ResourceBarRequest(anchor, entries)` | 将指定条目挂在界面内已有的节点。 |
| `ResourceBarRequest.Hidden` | 当该模块的请求顺序最高时隐藏共享栏。 |
| 模态弹窗未声明请求 | 共享栏保留在下层界面，遮罩覆盖它并使它不可交互。绘制在该弹窗上层的申请仍可正常显示。 |
| 非模态界面未声明请求 | 共享栏按其余可见界面的申请继续显示。 |
| 所有申请均关闭 | 隐藏共享实例并移到 `UIPoolLayer`。 |

多个界面申请时，以 `UIRoot` 下的实际层级顺序和同层兄弟节点顺序选取最上层申请。框架默认将带启用中 `PopupBack` 的模块视为模态，使用自定义遮罩的模块可覆盖 `IsModal`。关闭、隐藏或回收模块时，先解除该模块对共享栏的占用，再恢复剩余界面的状态。

顶部栏的加号可按条目启用，点击时发送带模块名和资源 ID 的 `ResourceBarAddClickedEvent`。充值或获取入口由业务模块处理。

## 代码与资源

- [共享栏实现](../Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceComponent.cs)
- [配置和点击事件](../Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceBarRequest.cs)
- [列表条目渲染](../Assets/Scripts/HotPatch/GamePlay/UI/Component/ResourceBarItemRenderer.cs)
- [道具配表](../../Tables/Excel/Data/Item.xlsx)
- [共享栏 Prefab](../Assets/GameRes/Art/Prefabs/UI/Common/UI_Etc/ResourceBar.prefab)
- [UIManager 框架](UIManager.md)

## 验证

Unity Play Mode 自动测试覆盖大厅、弹窗、场景 UI 和自由 UI 的挂载切换，以及列表条目复用、数量缩减、图标切换、加号事件、余额更新、遮挡和回收后的恢复。Game 视图的视觉布局和实际鼠标点击仍待人工验收。
