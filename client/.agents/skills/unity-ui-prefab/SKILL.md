---
name: unity-ui-prefab
description: 为当前 Unity 项目生成或修改弹窗、全屏 UGUI prefab，遵循全拉伸根与 Main、弹窗中心 Root、背景适配、列表组件选型、大驼峰命名、TextMeshPro 及 GuiScriptGenerator 绑定规范。不用于网页 UI、UI Toolkit 或单纯业务逻辑开发。
---

# Unity UI Prefab

依据项目现有资源生成可继续编辑的 prefab。以下生成规则优先于历史样例；样例用于复用资源和了解绑定，不把其布局、旧组件或命名作为新界面的固定规范。

## 项目定位

从工作目录定位有 Assets 和 ProjectSettings 的 Unity 根目录。本项目为 `D:/Fork/Main/Trunk/client`，本文 Assets 路径均相对此目录。先读适用的 AGENTS.md；需要写 C# 时读项目要求的代码风格技能。离开本项目后重新定位资源，不直接套用绝对路径。

模板位于 `Assets/GameRes/Art/Prefabs/UI/GUI/`。`AnnouncementGUI` 和 `LoadingGUI` 分别提供弹窗和全屏参考，`AcheivementGUI` 提供循环网格参考，`ChatGUI` 提供循环消息列表和数据化页签参考。修改前读取相应 Prefab、同名 BaseGUI 和 UIModule，以当前资源和运行时绑定为准。

## 让用户选择

改造已有 Prefab 时，从现有层级、挂载入口和运行时行为确认界面类型与布局。只有新建方案仍有歧义且会影响交付时，才确认弹窗或全屏等选项。

| 界面类型 | 必须采用的结构 | 可选内容参考 |
| --- | --- | --- |
| 弹窗 | 根和 Main 全拉伸，Main/Root 中心锚点 | [公告面板](references/announcement.md) 或自定义 |
| 全屏 | 根和 Main 全拉伸；可选 Bg 与 Main 同级，其余节点在 Main 下 | [加载界面](references/loading.md) 或自定义 |

把剩余选项合并为简短选择表，允许用户逐项修改，不重复询问已知答案：

- **范围**：仅 prefab（默认）；prefab + BaseGUI 绑定；仅层级与绑定方案。同步更新受层级、组件或模板变化影响的现有 UIModule 调用，沿用原有行为。
- **节点**：按内容需求选择背景、标题、关闭按钮、列表、Banner、滚动区、动画、进度条、百分比等。
- **重复元素**：确认是否表格配置驱动，以及预期总量和是否需要循环复用；按下文规则选列表组件，不人为设定统一数量阈值。
- **美术与布局**：默认复用样例资源和公共 prefab，可指定替换资源、尺寸、锚点及间距。
- **名称和路径**：实际生成前确定一个目标 XxxGUI 名称。默认新建 `Assets/GameRes/Art/Prefabs/UI/GUI/XxxGUI.prefab`；修改已有资源时采用用户指定路径。

“先给方案/让我选择”时先交付具体层级和选项；不擅自决定尚未选择的类型。“先生成初稿”则按已选方案产出可编辑资源。

## 必须遵循的生成规则

### 弹窗与全屏结构

两类界面的 prefab 根和 Main 都用 RectTransform 全拉伸：anchorMin=(0,0)、anchorMax=(1,1)、offsetMin=(0,0)、offsetMax=(0,0)，localScale=(1,1,1)。全拉伸不能只设置锚点而留下非零边距。

```text
PopupGUI                       FullScreenGUI
├─ PopupBack（可选）            ├─ Bg（可选）
└─ Main                        └─ Main
   └─ Root                        ├─ Top
      ├─ Bg                       ├─ Content
      ├─ Title                    └─ Bottom
      └─ Content
```

- **全屏**：有背景时 Bg 必须在 Main 外，与 Main 同级；除这个背景外，其余节点均放在 Main 下。无背景不创建空 Bg。需要按图片比例覆盖父区域时，在 Bg 上添加 AspectRatioFitter 组件，Aspect Mode 选择 Envelope Parent；aspectRatio 根据实际图片宽高设置。这里指组件，不另建名为 AspectRatioFitter 的空物体。让该组件驱动 Bg 尺寸，避免再用其他布局组件同时控制同一尺寸。
- **弹窗**：`Main/Root` 使用中心锚点和 pivot，默认偏移为零，尺寸按面板内容确定。迁移时保留面板现有视觉偏移和遮罩的关闭行为。项目的可点击遮罩放在 Prefab 根的 `PopupBack`，并排在 `Main` 之前，供 `BaseGUI.BtnPopupBack` 绑定。

### 重复元素与表格配置

- 固定少量的页签、奖励、统计卡片用 `SimpleListView`，可扩展且需要滚动复用的单列列表用 `LoopListView2`，固定行数或列数的循环网格用 `LoopGridView`。根据数据规模、布局和可见数量选择组件。
- 每组只保留一个可复用项模板。相同布局共享节点，差异由数据驱动。需要不同布局时，在同一个模板中按状态切换必要的子节点。保留现有展示数据、图标、顺序和按钮行为。
- 循环列表按 `列表根/Viewport/Content/Item` 组织，循环组件与 ScrollRect 同节点。`Content` 的尺寸及条目位置由循环组件管理。页签模板、空状态、回收绑定、验证步骤见 [lists.md](references/lists.md)。

### 按钮组件

- 所有 Button 节点必须挂载项目的 **UIComponents.UIButton** 组件（菜单 `UIComponents/UIButton`，源码 `Assets/Scripts/ThirdParty/UIComponents/UI/UIButton.cs`）。UIButton 继承 UnityEngine.UI.Button，不能仅挂原生 Button，也不要在同一节点重复挂载 Button 和 UIButton。复用公共或嵌套 prefab 时同样检查，并保留原有点击事件、导航和 Target Graphic 引用。

### 命名与文本

- 普通节点名和绑定标签后的语义名均为大驼峰（PascalCase），如 Main、Root、DetailScroll、RewardItem、`[Button]Close`、`[Text]Progress`。保留约定的 GUI 缩写；避免空格、下划线、短横线、纯数字名或默认名称 Text (TMP)。
- 需要绑定的节点必须满足 GuiScriptGenerator 及其 GuiPrefabBindingParser 规则：`[真实组件标签]PascalCase语义名`，生成合法且不重名的 C# 字段，绑定路径相对 prefab 根。
- UGUI 文本统一使用 **TextMeshProUGUI**（TextMeshPro 的 UI 组件），需要绑定时采用 `[Text]Title` 等命名。节点上有 `Game.Core.LocalizeText` 时生成该类型，否则生成 `TMP_Text`。新建界面不使用 UnityEngine.UI.Text，也不用 3D TextMeshPro 代替 UGUI 文本。复用 TMP 字体、材质及回退字体，核对实际文案的字符覆盖、换行与溢出。
- 按钮文案、标题、提示和占位文字等固定界面文本挂载 `Game.Core.LocalizeText` 并配置有效 Key。优先复用 `Tables/Excel/Data/Localization.xlsx` 已有条目，新增条目经 Luban 导出。玩家名、时间、计数等动态内容由渲染器填充，LocalizeText 的 Key 可留空以使用其字体切换功能。

## 构建与绑定

1. 读取所选 reference、源 prefab 与实际用到的嵌套 prefab，整理最终层级和相对根的字段路径。
2. 优先使用可用的 Unity 编辑器能力及 PrefabUtility、AssetDatabase 复制/新建再修改，保留公共 prefab 的嵌套关系。只有文本编辑能力时，限定为已读懂的 YAML 变化；新资产的 .meta 必须有独立 GUID，所有内部 fileID 和外部引用必须可解析。不能把嵌套实例当作扁平层级批量替换。
3. 按上述弹窗或全屏结构构建。BaseGUI 是普通 C# 类，通过 Bind(Transform) 绑定，不作为 MonoBehaviour 挂到根上。两个样例根都没有 Canvas，沿用项目承载方式，不默认添加 Canvas 或 EventSystem。
4. 复用实际资源的 TMP 字体、Sprite、材质、切片及动画引用。删除节点时同步修正 ScrollRect、Slider、列表模板及其他序列化引用。布局数值是起点，不是强制规则。
5. 只有代码需要访问的节点才用 `[组件标签]语义名`，装饰保留普通语义名。标签必须匹配真实组件；路径不含 prefab 根名称。

| 节点示例 | 实际组件 / 字段 |
| --- | --- |
| `[Button]Close` | UIComponents.UIButton（继承 Button，按 Button 类型绑定） / BtnClose |
| `[Text]Progress` | 有 LocalizeText 时为 Game.Core.LocalizeText，否则为 TMP_Text / TxtProgress |
| `[Slider]Progress` | Slider / SliderProgress |
| `[LoopListView2]RewardList` | 当前项目大量列表实现 LoopListView2 / LoopListView2RewardList |
| `[ImageFitterSprite]Banner` | ImageFitterSprite / ImageFitterSpriteBanner |

绑定规则以 `Assets/Scripts/Editor/UI/Gui/GuiPrefabBindingParser.cs` 为准。一个节点需要绑定两个组件时可以使用 `[UITabControl][SimpleListView]Tabs`，分别生成对应字段。可复用条目内的按钮、文本和进度条用语义名称，由渲染器或列表回调按实例绑定，GUI 根仅绑定列表入口和界面级控件。

需要绑定时复用 `Assets/Scripts/Editor/UI/Gui/GuiScriptGenerator.cs`。Unity 菜单 `Assets/生成 GUI 脚本` 或 `GameObject/生成 GUI 脚本` 支持所选 prefab。输出由 prefab **直接父目录名**决定：`Assets/Scripts/HotPatch/GamePlay/UI/<父目录>/<Prefab名>.cs`，命名空间 Game.GamePlay.UI。保留 auto-generated fields / find 标记及用户自写内容。批量处理时可从 Unity 编辑器调用 `GuiScriptGenerator.GenerateForPrefab(assetPath)`。检查生成字段的调用方并同步更新，尤其是已迁到条目内部的按钮。

## 检查与交付

- 输出选择、生成路径、层级概要、可选节点取舍和绑定字段。
- 静态检查新增 GUID 不重复、内部引用存在、外部资源可定位、标签组件和绑定路径匹配；对任务改动运行 git diff --check。
- 检查按钮挂载 UIButton，文本节点使用 TextMeshProUGUI。`[Text]` 有 LocalizeText 时绑定它，否则绑定 TMP_Text。核对固定文案的 LocalizeText Key 及导出内容。
- 检查根和 Main 的四边零偏移、全屏 Bg 层级与 Envelope Parent（需要比例适配时）、弹窗 Root 中心锚点、大驼峰节点名、全部文本类型，以及配置驱动重复元素的列表选型与项模板引用。
- 在 Unity 中检查 Prefab 可打开、脚本与序列化引用完整，并核对布局、遮罩、射线与文本。Play Mode 验证首次打开、重新打开、页签切换、从列表项发起拖动、回收后重新绑定和条目按钮。报告实际通过的检查。
- 默认不添加公告下载、场景加载、网络请求、模块注册等业务逻辑。
