# 公告面板参考

2026-11-13 从 AnnouncementGUI.prefab、同名绑定类和 AnnouncementUIModule 提炼。路径见 SKILL.md；生成时重读实际文件。

这是历史内容参考。新建公告通常选择弹窗结构，根和 Main 全拉伸、Main/Root 中心锚点；重复配置元素按 SKILL.md 和 [lists.md](lists.md) 选择 SimpleListComponent 或 LoopList，不默认沿用下面的 SimpleListView。节点名用大驼峰，文本统一 TextMeshProUGUI。修改现有公告时同步评估旧 UIModule 对组件类型与字段的依赖。

## 层级

```text
AnnouncementGUI
├─ Bg
└─ Main
   └─ Root
      ├─ Bg
      │  ├─ BgFrame
      │  ├─ Title
      │  └─ DecoLine
      ├─ [Button]Close
      │  └─ Icon
      ├─ [SimpleListView]TabClass
      │  └─ Tab
      │     ├─ Label
      │     └─ SelectedBorder
      └─ Content
         ├─ [SimpleListView]TabList
         │  └─ Viewport
         │     └─ Content
         │        └─ TabItem
         │           ├─ Label
         │           └─ Select
         ├─ Divider
         └─ DetailBackground
            └─ DetailScroll
               └─ Viewport
                  └─ Content
                     ├─ [ImageFitterSprite]Banner
                     └─ [Text]Content
```

分类栏、左侧列表、Banner、详情滚动、关闭按钮均可选。删除左侧列表时调整 Divider 与详情区；删除 Banner 后由布局重新计算文本位置。复用列表 renderer 时，先检查其对 Label、Select、SelectedBorder 的路径查找。

## 组件与布局

- 根和 Main 全拉伸；Root 中心锚点，宽 950，高度由 VerticalLayoutGroup 和 ContentSizeFitter（垂直 PreferredSize）参与计算。布局上边距 120、下 30、间距 10。数值仅作样例。
- Root 下 Bg、关闭按钮带 LayoutElement；调整布局前检查 ignoreLayout，避免装饰参与内容排版。
- TabClass：HorizontalLayoutGroup + SimpleListView，`_contentParent` 指向自身，`_itemPrefab` 指向 Tab。
- TabList：ScrollRect + SimpleListView + Image；Viewport 有 RectMask2D，Content 有 VerticalLayoutGroup。`_contentParent` 指向 Viewport/Content，`_itemPrefab` 指向 TabItem。
- 样例两个 SimpleListView 的 CanScroll 都为 false；TabList 的 ScrollRect 为垂直滚动。不要凭字段名自行改变 CanScroll，先读组件行为。
- DetailScroll 为垂直 ScrollRect，正确连接 Viewport、Content；详情 Content 使用 VerticalLayoutGroup 与 ContentSizeFitter（垂直 PreferredSize）。
- Banner：Image + LayoutElement + ImageFitterSprite。image 引用同节点 Image，enableFitWidth=true、maxFitWidth=320、enableFitHeight=false。组件保持比例、仅缩小，并更新 LayoutElement preferred size；新布局按实际宽度选择上限。
- 文本使用 TMP，复用源字体和材质。

## 原绑定

| 字段 / 类型 | 相对 prefab 根路径 |
| --- | --- |
| BtnClose / Button | `Main/Root/[Button]Close` |
| SimpleListViewTabClass / SimpleListView | `Main/Root/[SimpleListView]TabClass` |
| SimpleListViewTabList / SimpleListView | `Main/Root/Content/[SimpleListView]TabList` |
| ImageFitterSpriteBanner / ImageFitterSprite | `Main/Root/Content/DetailBackground/DetailScroll/Viewport/Content/[ImageFitterSprite]Banner` |
| TxtContent / TextMeshProUGUI | `Main/Root/Content/DetailBackground/DetailScroll/Viewport/Content/[Text]Content` |

现有 AnnouncementUIModule 在 `Assets/Scripts/HotPatch/GamePlay/UI/UIModule/`，负责关闭、分类选择、列表 renderer、数据刷新及 Banner 加载。新 UI 不默认复制这些业务；修改原 UI 时要核对现有调用。
