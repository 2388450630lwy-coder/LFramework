# UI 框架

业务只调用 `UIManager` 的注册、打开和关闭。框架先算出下一份导航栈，再加载或复用模块，最后刷新遮罩、输入和显隐事件。浮层不进返回栈。

源码在 `Assets/Scripts/HotPatch/Core/UI/`。对外入口是 `UIManager.Instance`。提示入口 `ToastHelper` 在业务层 `Assets/Scripts/HotPatch/GamePlay/UI/Toast/`，命名空间 `Game.GamePlay.UI`。

## 调用方向

业务、`ToastHelper` 和跳转处理走 `UIManager` 的公开方法。导航、浮层、请求分发、模块和池都是 `UIManager` 的分部实现，不再反过来查找 `UIManager.Instance`。

`UIModuleRegistry.RegisterAll(this)` 由 `Load` 自上而下传入管理器，不是模块自己去取单例。

仍保留三处反向读取：

- `BaseUIModule.Hide` 调用 `UIManager.Close(this)`，`HideImmediately` 调用 `Close(this, shouldPlayExitAnim: false)`。
- `BaseUIModule.AutoDestroyTime` 读取 `UIManager.DefaultAutoDestroyTime`。
- `MatchScreen` 读取 `UIManager.RootUiLayer`。

## 启动与释放

`OnInit` 调用 `Load`。`IsReady` 已经为真时直接完成回调。

1. 用地址 `UIRoot` 同步实例化根节点，失败则打错误日志并回调。成功后 `DontDestroyOnLoad`。
2. `UILayers.BindUiRoot` 绑定各层。缺层时回退到 `MiddleLayer`；没有 `UIPoolLayer` 时创建一个全屏、默认关闭的容器。
3. `InitializeNavigation` 换一份新的导航栈和表现协调器，并初始化浮层槽。不清理模块注册表，也不把入栈 Id 归零。
4. `UIModuleRegistry.RegisterAll` 登记全部业务模块。重复界面名只打警告，不覆盖。
5. 置 `IsReady`，创建 `ResourceComponent`，并在根上挂 `SpriteAtlasLoader`。

`OnRelease` 先丢掉资源条，再 `ReleaseNavigation`：标记导航已释放、释放表现协调器、清空模块注册表、释放浮层槽、清空并丢掉导航栈、入栈 Id 归零。然后取消全部池定时器，销毁仍登记着的模块，清空空闲列表和单例占用，解绑层级并释放 `UIRoot`。

导航已释放之后，栈内显隐不再广播。浮层的 `OnFreeChanged` 不看这个标记。

## 打开

`Open` / `OpenAsync` 进入 `NavigateAsync`。`Pop` 不查模块注册表。`PopTo` 带了返回目标 Id 时也不查模块注册表。其余模式先按界面名查找模块注册记录；带数据时还要求模块类型实现 `IShowHandler<TData>`，否则打警告并返回 `null`。

未指定模式时用注册时指定的默认 `NavigationMode`。

```mermaid
flowchart TD
    open["Open / OpenAsync"] --> mode{"有效模式"}
    mode -->|Pop| pop["有遮罩浮层则失败，否则退栈"]
    mode -->|PopTo| popTo["退到同名或指定 Id，可刷新数据"]
    mode -->|Free| free["浮层槽"]
    mode -->|Push Replace Reset Switch| plan["BuildOpen 生成计划"]
    plan --> need{"目标还没有模块?"}
    need -->|是| reserve["Reserve 后 LoadAsync"]
    need -->|否| enter["打开路径上 TryEnter"]
    reserve --> trans["过渡：挂起、显示、刷新"]
    enter --> trans
    trans --> hide["关掉 Closed，广播显隐"]
```

计划由 `NavigationRequest` 在执行前按当前栈算出来。计划为 `null` 表示这次没有栈变化，直接失败。

目标还没有模块时：`Reserve`，失败则返回；再 `LoadAsync` 到 `UIPool`。加载失败时 `Discard`，栈不变。目标已有模块且这次是打开路径时，再走一次 `TryEnter`，失败同样不改栈。`Pop`、`PopTo` 和关闭不走这第二次 `TryEnter`。

加载完成之后才构造 `UINavigationTransition`。过渡在同步阶段提交；提交前抛异常会回滚显示并重新刷新遮罩，栈字段仍是旧列表。提交成功后 `_navigationEntries` 换成计划里的 `Next`。

带数据的打开把 `OnShowData` 收成 `ApplyArgs`。新建界面在 `Show` 时应用。已经显示的目标不进 `Revealed`，由 `RefreshTargetIfNeeded` 调 `ReShow`，提交成功后写回 `ApplyArgs`。

## 谁被显示

可见集只从下一份栈计算，不改栈本身。

1. 取最近的 `Base`，以及它之后最近的 `Middle`。更早的 Base、Middle 不显示。
2. 从这两者中较晚的那条之后，一直到栈顶，全部算进可见集。这些通常是 `Popup`。
3. 可见列表里若有 `HidePrevious`，只保留该条及其后面的界面，它前面的全部拿掉。多个 `HidePrevious` 时以最后一条为准。

例如栈是 `大厅(Base) / 任务(Middle) / 背包(Middle, HidePrevious) / 详情(Popup)`：最近 Base 是大厅，最近 Middle 是背包，详情在边界之后。背包是 `HidePrevious`，所以可见集只剩背包和详情。任务留在栈里，但是被挂起。

`Root`、`Top`、`Guide`、`Loading` 不参与这条 Base/Middle 规则。注册成这些层、又走栈内模式的界面，会从最近 Base/Middle 之后整段算进可见集。加载、重连和提示实际注册的是 `Free`，不进这条栈。

## 一次过渡里的三份列表

构造过渡时按当前栈和计划各筛一份，顺序与原列表一致。

| 列表 | 条件 | 随后做什么 |
|---|---|---|
| `Hidden` | 当前正在显示，且不在下一份可见集 | 只用于广播 `UIModuleHiddenEvent` |
| `Suspended` | 属于 `Hidden`，但还留在下一份栈 | `Suspend`，提交时把捕获的状态写到 `SavedState` |
| `Revealed` | 在下一份可见集里，且当前没显示 | 新加载的走 `Show`，原来挂起的走 `Resume(SavedState)` |

已经显示、并且仍然可见的界面三份都不进，保持原状。将被关掉且正在显示的界面只进 `Hidden`，不进 `Suspended`：它们稍后 `HideView`，不挂起。

`Closed` 在计划里单独计算：当前栈有、下一份栈没有的记录，再反转，所以上层先关。只关一个且调用方要求退场时才播退场，并把正在播的视图放到同层最后。关多个或显式不要动画时不播。

回滚时：刚 `ReShow` 过的目标恢复旧参数和旧导航状态；`Revealed` 里除本次新加载项以外、已经显示的重新 `Suspend`；`Suspended` 里已经隐藏的按捕获状态 `Resume`。

这三份列表每次过渡新建。`Show`、`Suspend`、`Resume`、`HideView` 会进业务回调，回调里可以再 `Open` / `Close`。目标已经加载好时，新的过渡会在外层还在遍历这些列表时同步建出来，所以不能共用一份草稿。目标已显示又要刷新数据时，`CollectShownEntries` 还会再复制一份 `Revealed` 并把目标补进去。`Next` 是另一份新列表，提交后成为当前栈，不能和这三份混用。

## 关闭

```mermaid
flowchart TD
    close["Close"] --> nav{"导航栈有这项?"}
    nav -->|有| plan["BuildRemove 去掉该记录"]
    plan --> hideNav["HideView，按规则播退场"]
    nav -->|没有| free{"浮层槽有这项?"}
    free -->|有| hideFree["可见则 HideView，还在加载则 Discard"]
    free -->|没有| miss["返回 false"]
    hideNav --> pool["进模块池或销毁"]
    hideFree --> pool
```

`Close(界面名)` 先关栈里同名的最后一条，没有再关浮层里同名的最后一条。`Close(模块)` 按实例找，打开过程中的栈顶记录也能对上。

`CloseAll()` 清空导航栈，默认不关浮层。`shouldIncludeFree` 为真时再关全部浮层。`CloseAll(界面名)` 同时关掉该界面在栈里和浮层里的全部实例，都不播退场。

`Pop` 在有带遮罩的可见浮层时直接失败。计划函数里还会再查一次，因为请求在执行前同步求值。栈里不足两条时 `BuildBack` 返回 `null`。栈顶记了 `ReturnEntryId` 且该 Id 还在更下层时，退到那一条；否则退到倒数第二条。

`CreateCloseCallback` 抓住的是这一次入栈记录。回调触发时关的是那条记录，不是当时栈顶或同名的新实例。找不到记录时返回 `null`。

## 浮层

`Free` 不建导航计划。每次打开分配新的入栈 Id，放进 `FreeSlot`。

单例再次打开时，找到同名的最后一个槽，等它打开结束，`TryEnter` 后 `ReShow`，并把槽移到列表末尾。不重新 `Reserve`。多次实例每次都新建槽。

加载使用调用前抓住的槽列表。加载完如果槽已被移出，返回 `null`。显示成功后标记可见并广播 `UIModuleShownEvent`。`finally` 里若仍不可见且槽还在列表中，则 `Discard`。正在打开时被关掉，会等到 `OpeningCompleted`，然后移出槽：还没显示就 `Discard`，已经显示就 `HideView` 并广播隐藏。

浮层变化后用当前导航栈和可见浮层重新刷新遮罩与输入。

## 遮罩、顺序和输入

`UIPresentationCoordinator.Refresh` 先收集正在显示的栈界面，再收集可见浮层。收集时把每个视图 `SetAsLastSibling`，然后按绘制顺序排序：同一父节点比兄弟索引，父节点不同则比父节点的兄弟索引。

从最前向后走。还没遇到带遮罩的界面时，输入打开；遇到之后，更靠后的界面输入关闭。若当前选中物体落在被关掉输入的界面里，清掉选中。带遮罩的最前一条是遮罩主人。其中最前的一条浮层记为 `BlockingFree`，用来挡住 `Pop`。遮罩主人自己仍可接收输入，因为它被记下来之前输入还开着。

遮罩是一个名为 `BackMask` 的全屏 `Image` + `Button`，没有颜色过渡。放到遮罩主人的同级、主人前面。遮罩已经在主人前面时，移走自己会让主人的兄弟索引减 1，摆放时补上这一位。颜色是固定深色；模块声明没有遮罩时用透明。点击调用模块的 `BackMaskClick`。`BaseUIModule` 默认没有遮罩；子类打开 `HasBackMask` 且 `ShouldCloseOnMaskClick` 时，点击就是 `Hide`。

`Release` 只清空列表并丢掉遮罩引用，不销毁那个 `GameObject`。

## 导航模式

| 模式 | 栈怎么变 | 单例已在栈中 |
|---|---|---|
| `Push` | 压到栈顶 | 切到该记录，丢掉它上面的界面，不新建 |
| `Replace` | 替换栈顶。新记录没有返回目标时继承原栈顶的 `ReturnEntryId` | 与 `Push` 相同，切回已有记录 |
| `Pop` | 关掉栈顶，或退到 `ReturnEntryId` | 不查模块注册表 |
| `PopTo` | 退到同名界面在栈中的最后一条记录，或退到指定入栈 Id | 不新建。可带刷新参数 |
| `Reset` | 清空栈。目标不是 Base 时保留最近的 Base | 复用已有记录，否则用这次候选 |
| `Switch` | 仅当目标层是 Middle 时与 `Reset` 相同 | 与 `Reset` 相同 |
| `Free` | 不进导航栈 | 刷新已有槽，不 `Reserve` |

`Switch` 的目标不是 Middle 时，`BuildOpen` 返回 `null`，这次打开失败。

## 公开接口

| 方法 | 作用 |
|---|---|
| `RegisterModule<TModule>` | 登记模块，包含界面名、层级、实例模式、默认导航模式、遮挡模式。重复名字只警告 |
| `Open` / `OpenAsync` | 按界面名打开。可传数据、导航模式和返回目标 Id。异步方法返回模块，失败为 `null` |
| `Close` / `CloseAsync` | 按界面名或模块实例关闭。先栈后浮层。返回是否关到了 |
| `CloseAll` / `CloseAllAsync` | 清空导航栈。`shouldIncludeFree` 连浮层一起关。传入界面名时关掉该界面的全部实例 |
| `CreateCloseCallback` | 生成只关闭这一次访问的回调 |
| `IsShowing` | 导航栈或可见浮层里，该界面名是否正在显示 |
| `GetLayer` | 取某一层的 `RectTransform`。层没绑上时返回根 |
| `Load` | 加载 `UIRoot`、绑定层级、初始化导航并注册全部模块 |
| `EnumerateVisibleModules` | 先栈内正在显示的模块，再可见浮层。给框架内部用 |

不需要等待结果时用同步包装，内部 `Forget`。需要结果时用 `*Async`。带数据的打开要求模块实现 `IShowHandler<TData>`。

显隐提交后广播 `UIModuleShownEvent` / `UIModuleHiddenEvent`，字段是 `GUIName`。栈内先广播隐藏，再广播显示。浮层按这一次是显示还是隐藏只广播一条。

## 类

### `UIManager` 分部

六份文件都在 `Assets/Scripts/HotPatch/Core/UI/UI/`。

| 文件 | 作用 |
|---|---|
| `UIManager` | 门面。持有 `UIRoot` 和层级，公开打开、关闭、注册。释放时拆导航、定时器和模块 |
| `UIManager.Dispatch` | 按界面名查询 `UIModuleRegistration`，校验可选的 `IShowHandler`，再按模式分发 |
| `UIManager.Navigation` | 导航栈、`NavigationRequest`、计划执行、过渡提交、回滚和显隐广播 |
| `UIManager.Free` | 栈外浮层槽。打开、刷新、关闭，以及打开过程中被关掉时的等待 |
| `UIManager.Module` | `Reserve`、`LoadAsync`、`Show`、`HideView`、`Discard`。单例用名字占位 |
| `UIManager.Pool` | 按界面名存放空闲模块，并用 `TimerManager` 到期销毁 |

### 导航数据

位于 `Assets/Scripts/HotPatch/Core/UI/Navigation/`。

| 类型 | 作用 |
|---|---|
| `UIModuleRegistration` | 模块注册记录，包含界面名、模块类型、层级、实例模式、默认导航模式、遮挡模式 |
| `UINavigationEntry` | 一次打开：递增 Id、模块注册记录、返回目标、模块、显示参数、挂起时的状态 |
| `UINavigationPlan` | 纯计算。给出 `Next`、`Visible`、`Closed` 和栈顶 `Target`。不加载、不改当前栈 |
| `UINavigationTransition` | 从计划和当前栈筛出 `Hidden`、`Suspended`、`Revealed`。提交前记状态，失败时回滚 |
| `UIPresentationCoordinator` | 排可见界面，控制输入和全屏遮罩，记录挡住返回的浮层 |
| `NavigationRequest` | `UIManager` 内的只读结构。带着计划函数、刷新参数，以及是否 `TryEnter`、是否播退场 |
| `UIModuleOptions.cs` | 定义 `UIInstanceMode`、`UINavigationMode` 和 `UICoverMode` |
| `UINavigationMode` | `Push`、`Replace`、`Pop`、`PopTo`、`Reset`、`Switch`、`Free` |
| `UICoverMode` | `None` 或 `HidePrevious` |
| `UIInstanceMode` | `Singleton` 或 `Multiple` |

### 模块、层级和视图

| 类型 | 作用 |
|---|---|
| `IUIModule` | 进入、加载、显示、挂起、恢复、隐藏、销毁，以及遮罩和输入 |
| `IShowHandler<TData>` | 打开时接收业务参数 |
| `BaseUIModule<T>` | 加载预制体、播放进出场、管理输入。`Hide` 请求 `UIManager` 关闭 |
| `UIViewModule<T>` | 事件注册、子界面、监听生命周期 |
| `SubUIModule<T>` | 挂在主界面下的子界面，不单独占导航记录 |
| `UIModuleRegistry` | `Load` 时把具体业务模块登记到模块注册表 |
| `UIModuleName` | 界面名常量，与预制体名一致 |
| `BaseGUI` | 绑定预制体根，并找到名为 `Main` 的子节点 |
| `UILayers` | 绑定 `UIRoot` 下的各层。缺少 `UIPoolLayer` 时创建全屏容器并关掉 |
| `UILayerType` | `Root`、`Base`、`Middle`、`Popup`、`Top`、`Guide`、`Loading`、`UIPool` |
| `MatchScreen` | 按屏幕适配根画布，读取 `UIManager.RootUiLayer` |
| `UIAssetLoader` / `SpriteAtlas*` | 界面资源与图集加载 |
| `SimpleListView` | 列表渲染，不参与导航 |
| `ToastHelper` | 业务提示。`Info` / `Warning` / `Error` / `FatalError` 及其 `*Key`，内部 `Open` 提示模块 |

`UIPool` 是加载和空闲实例的停放层，不参与导航可见集。显示时 `Show` 把模块父节点改到模块注册时指定的层。

## 模块池

编辑器和独立播放器的默认销毁等待是 15 秒，其他平台是 20 秒。模块可以覆盖 `AutoDestroyTime`。

| `AutoDestroyTime` | 关闭后 |
|---|---|
| `0` | 立刻 `Dispose`，不进池 |
| 大于 `0` | 进空闲列表，到时销毁 |
| 小于 `0` | 进池。同名界面只剩一份时不排销毁；多出来的用默认等待时间。到期时若仍只剩一份，也不销毁 |

从池里取出时先探测，不马上移出。`TryEnter` 成功后才移出空闲列表并取消定时器，避免进入失败把实例重新入池并重置等待。单例可以复用正在播退场的实例，多次实例跳过仍在退场的实例。池里已销毁的实例在探测时剔除。

`Reserve` 对单例先占名字。占用失败直接返回 `null`。新实例用注册记录里的模块类型和界面名构造。进入失败时释放单例占用；若是新建的，再 `Dispose`。

`HideView` 隐藏视图、释放单例占用，然后入池。`Discard` 释放占用并直接销毁，不入池。加载失败和加载中被关掉的浮层走 `Discard`。

## 取舍

这样拆的好处：

- 计划先于副作用。栈要不要变，在加载视图之前就定了。
- 过渡提交和回滚成对。异常不会把半更新的栈留在字段上。
- 浮层和导航栈分开。提示、重连、加载不参与返回。
- 模块实例按界面名复用，单例还有占用标记，避免同名界面叠两份。
- 关闭回调绑定具体入栈记录，池里换了下一次访问也不会关错。

当前的代价：

- `UIManager` 仍是一个类型上的六块实现，门面和执行细节还在同一类里。
- 一次栈操作会新建计划、下一栈、关闭列表、可见列表、过渡对象，以及 `Hidden`、`Suspended`、`Revealed`。加载和显示回调都可以重入，这些列表不能做成共享草稿。
- 表现协调器释放时只丢掉遮罩引用，不销毁那个 `GameObject`。
- 模块注册表由 `UIModuleRegistry.RegisterAll` 手写。新增界面要改这一处，并在 `UIModuleName` 增加名字。
- `BaseUIModule` 和 `MatchScreen` 仍直接读 `UIManager`。这是保留的耦合，不是业务调用。
