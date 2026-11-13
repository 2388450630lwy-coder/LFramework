# 加载界面参考

2026-11-13 从 LoadingGUI.prefab、同名绑定类和 LoadingUIModule 提炼。路径见 SKILL.md；生成时重读实际文件。

这是历史内容参考。新建加载界面采用 SKILL.md 的全屏规则：根和 Main 全拉伸，Bg 在 Main 外，其余节点在 Main 内；背景需要比例适配时使用 AspectRatioFitter / Envelope Parent。新节点用大驼峰，文本统一 TextMeshProUGUI；嵌套资源中的旧名 Text (TMP) 在新实例中按生成规则覆盖。

## 外层结构

```text
LoadingGUI
├─ Bg
└─ Main
   ├─ Title                       # 公共标题 prefab 实例，内部还有源资源节点
   │  └─ TitleIcon                # 本实例额外添加
   ├─ [Slider]Progress            # 公共进度条 prefab 实例
   │  ├─ [Text]Progress           # 源资源的 TMP 子节点改名
   │  └─ …                       # 源资源的 Fill、Bg、Border 等节点
   └─ LoadingAnim
```

可选择标题、图标、加载动画、百分比，以及是否保留进度条。上图只列外层结构，不能代替嵌套 prefab 的完整层级。

## 嵌套资源

- 标题：`Assets/GameRes/Art/Prefabs/UI/Common/Titles/Title_Ribbon_03_Purple.prefab`，GUID `1d6e1c401204d48a48e3ecce1fbeda6f`。实例改名 Title，添加 TitleIcon。样例文字 MOBILE GUI KIT 可替换。
- 进度条：`Assets/GameRes/Art/Prefabs/UI/Common/Sliders/Slider_BorderDeco_Tapered_01_Purple.prefab`，GUID `dce586f71ef1b4ea8b11ad9e5b2731db`。实例根改名 `[Slider]Progress`，Text (TMP) 子节点改名 `[Text]Progress`。保留公共源，用实例 override 修改新界面。
- 源 Slider 范围 0–1、非整数、FillRect 指向 Fill、HandleRect 为 0、初值 1、Interactable 为 1。初值与是否允许交互按新需求决定，不视为强制规则。
- 当前进度条底部中心锚点，pivot (0.5,0)，尺寸约 1018.9×83，位置 (0,416)。标题中心锚点、位置 (0,729)。LoadingAnim 底部中心锚点，尺寸 146×146、位置 (0,198)。按目标分辨率调整并预览。
- 根和 Main 全拉伸。Bg 锚点 (0,0)、sizeDelta 为 0，但有 Image + AspectRatioFitter，模式 4（EnvelopeParent）、比例约 0.48632812；不能仅按零尺寸判断背景失效或机械改成全拉伸。
- LoadingAnim 使用 Image 与 Animator，控制器 GUID `6d8bf5a1c083425479356b618d6935c4`。保留时解析并检查实际资源，移除时一同移除无用组件。
- `Assets/Resources/Prefabs/Loading/HotfixLoadingGUI.prefab` 是另一个热更新加载资源，不是默认复制源。

## 原绑定

| 字段 / 类型 | 相对 prefab 根路径 |
| --- | --- |
| SliderProgress / Slider | `Main/[Slider]Progress` |
| TxtProgress / TextMeshProUGUI | `Main/[Slider]Progress/[Text]Progress` |

现有 `Assets/Scripts/HotPatch/GamePlay/UI/UIModule/LoadingUIModule.cs` 将事件进度钳制到 0–1，更新 Slider 与百分比。纯 prefab 生成只保证组件和绑定正确，不默认新增事件或加载业务。
