---
name: unity-ui-prefab
description: 为当前 Unity 项目生成或修改弹窗、全屏 UGUI prefab，遵循全拉伸根与 Main、弹窗中心 Root、背景适配、列表组件选型、大驼峰命名、TextMeshPro 及 GuiScriptGenerator 绑定规范。不用于网页 UI、UI Toolkit 或单纯业务逻辑开发。
---

# Unity UI Prefab

依据项目现有资源生成可继续编辑的 prefab。以下生成规则优先于历史样例；样例用于复用资源和了解绑定，不把其布局、旧组件或命名作为新界面的固定规范。

## 项目定位

从工作目录定位有 Assets 和 ProjectSettings 的 Unity 根目录。本项目为 `D:/Fork/Main/Trunk/client`，本文 Assets 路径均相对此目录。先读适用的 AGENTS.md；需要写 C# 时读项目要求的代码风格技能。离开本项目后重新定位资源，不直接套用绝对路径。

源 prefab：`Assets/GameRes/Art/Prefabs/UI/GUI/AnnouncementGUI.prefab`、同目录 `LoadingGUI.prefab`。绑定类：`Assets/Scripts/HotPatch/GamePlay/UI/GUI/` 下同名 `.cs`。当前资源是事实来源，生成前重读所选样例，reference 仅用于导航和解释。

## 让用户选择

用户已指定的选项直接采用；界面类型不明确时先让用户选择弹窗或全屏，等待选择后再生成具体 prefab，期间可继续读取资源。公告、加载等是内容参考，不是与弹窗、全屏并列的类型。

| 界面类型 | 必须采用的结构 | 可选内容参考 |
| --- | --- | --- |
| 弹窗 | 根和 Main 全拉伸，Main/Root 中心锚点 | [公告面板](references/announcement.md) 或自定义 |
| 全屏 | 根和 Main 全拉伸；可选 Bg 与 Main 同级，其余节点在 Main 下 | [加载界面](references/loading.md) 或自定义 |

把剩余选项合并为简短选择表，允许用户逐项修改，不重复询问已知答案：

- **范围**：仅 prefab（默认）；prefab + BaseGUI 绑定；仅层级与绑定方案。业务 UIModule 仅在明确要求时生成。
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
└─ Main                        ├─ Bg       # 可选，背景绘制顺序在 Main 前
   └─ Root                     └─ Main
      ├─ Bg                       ├─ Title
      ├─ Title                    └─ Content
      └─ Content
```

- **全屏**：有背景时 Bg 必须在 Main 外，与 Main 同级；除这个背景外，其余节点均放在 Main 下。无背景不创建空 Bg。需要按图片比例覆盖父区域时，在 Bg 上添加 AspectRatioFitter 组件，Aspect Mode 选择 Envelope Parent；aspectRatio 根据实际图片宽高设置。这里指组件，不另建名为 AspectRatioFitter 的空物体。让该组件驱动 Bg 尺寸，避免再用其他布局组件同时控制同一尺寸。
- **弹窗**：必须创建 Main/Root，Root 的 anchorMin 和 anchorMax 都为 (0.5,0.5)，默认 pivot=(0.5,0.5)、anchoredPosition=(0,0)，尺寸按弹窗需求确定。弹窗面板背景与内容放在 Root 下；需要独立全屏遮罩时放在 Main 下、Root 前，遮罩作为可选项。Root 不强制拉伸，也不强制使用样例的自动布局。

### 重复元素与表格配置

存在相同元素且需要表格配置时，少量用 **SimpleListComponent**，大量用 **LoopList** 循环列表。选择依据是预期总量、屏幕可见数量和是否需要回收复用；不凭空定义“超过 N 个”的硬阈值。需求不明确且影响选型时向用户确认。仅保留项模板和必要引用，不为每行配置手工复制整组节点。

实际组件映射、可用性与序列化要求见 [lists.md](references/lists.md)，用到列表时再读。用户指定的是生成规则，不能因为旧公告用了 SimpleListView 就默认继续照抄。缺少目标组件时明确说明缺失并确认映射，不伪造类、GUID 或标签，也不自行扩展任务实现列表框架。

### 命名与文本

- 普通节点名和绑定标签后的语义名均为大驼峰（PascalCase），如 Main、Root、DetailScroll、RewardItem、`[Button]Close`、`[Text]Progress`。保留约定的 GUI 缩写；避免空格、下划线、短横线、纯数字名或默认名称 Text (TMP)。
- 需要绑定的节点必须满足 GuiScriptGenerator 及其 GuiPrefabBindingParser 规则：`[真实组件标签]PascalCase语义名`，生成合法且不重名的 C# 字段，绑定路径相对 prefab 根。
- UGUI 文本统一使用 **TextMeshProUGUI**（TextMeshPro 的 UI 组件），需要绑定时采用 `[Text]Title` 等命名。新建界面不使用 UnityEngine.UI.Text，也不用 3D TextMeshPro 代替 UGUI 文本。复用 TMP 字体、材质及回退字体，核对实际文案的字符覆盖、换行与溢出。

## 构建与绑定

1. 读取所选 reference、源 prefab 与实际用到的嵌套 prefab，整理最终层级和相对根的字段路径。
2. 优先使用可用的 Unity 编辑器能力及 PrefabUtility、AssetDatabase 复制/新建再修改，保留公共 prefab 的嵌套关系。只有文本编辑能力时，限定为已读懂的 YAML 变化；新资产的 .meta 必须有独立 GUID，所有内部 fileID 和外部引用必须可解析。不能把嵌套实例当作扁平层级批量替换。
3. 按上述弹窗或全屏结构构建。BaseGUI 是普通 C# 类，通过 Bind(Transform) 绑定，不作为 MonoBehaviour 挂到根上。两个样例根都没有 Canvas，沿用项目承载方式，不默认添加 Canvas 或 EventSystem。
4. 复用实际资源的 TMP 字体、Sprite、材质、切片及动画引用。删除节点时同步修正 ScrollRect、Slider、列表模板及其他序列化引用。布局数值是起点，不是强制规则。
5. 只有代码需要访问的节点才用 `[组件标签]语义名`，装饰保留普通语义名。标签必须匹配真实组件；路径不含 prefab 根名称。

| 节点示例 | 实际组件 / 字段 |
| --- | --- |
| `[Button]Close` | Button / BtnClose |
| `[Text]Progress` | TextMeshProUGUI / TxtProgress |
| `[Slider]Progress` | Slider / SliderProgress |
| `[LoopListView2]RewardList` | 当前项目大量列表实现 LoopListView2 / LoopListView2RewardList |
| `[ImageFitterSprite]Banner` | ImageFitterSprite / ImageFitterSpriteBanner |

绑定规则以 `Assets/Scripts/Editor/UI/Gui/GuiPrefabBindingParser.cs` 为准：Text 标签按实际组件解析，因此生成后要核对字段类型确为 TextMeshProUGUI；连续标签只取最后一个，优先使用单个标签。避免依赖重名字段的数字后缀。列表标签必须写真实组件类型，不能仅用概念名称 LoopList。

需要绑定时复用 `Assets/Scripts/Editor/UI/Gui/GuiScriptGenerator.cs`。Unity 菜单 `Assets/生成 GUI 脚本` 或 `GameObject/生成 GUI 脚本` 支持所选 prefab。输出由 prefab **直接父目录名**决定：`Assets/Scripts/HotPatch/GamePlay/UI/<父目录>/<Prefab名>.cs`，命名空间 Game.GamePlay.UI。保留 auto-generated fields / find 标记及用户自写内容。现有命令行入口只针对 LoginGUI，不将它误作任意 prefab 的 CLI。

## 检查与交付

- 输出选择、生成路径、层级概要、可选节点取舍和绑定字段。
- 静态检查新增 GUID 不重复、内部引用存在、外部资源可定位、标签组件和绑定路径匹配；对任务改动运行 git diff --check。
- 检查根和 Main 的四边零偏移、全屏 Bg 层级与 Envelope Parent（需要比例适配时）、弹窗 Root 中心锚点、大驼峰节点名、全部文本类型，以及配置驱动重复元素的列表选型与项模板引用。
- 有 Unity 环境时检查能打开 prefab、无 Missing Script，并查看布局、遮罩、文本溢出、射线目标、列表模板与进度填充。仅完成静态检查时明确说明尚未在 Unity 导入和预览。
- 默认不添加公告下载、场景加载、网络请求、模块注册等业务逻辑。
