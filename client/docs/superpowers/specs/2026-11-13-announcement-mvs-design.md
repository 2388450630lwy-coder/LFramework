# 公告模块 MVS 重构设计规格

> 日期：2026-11-13
>
> 状态：按已确认计划实施；隔离编译与逻辑验证通过，待 Unity 集成验收
>
> 关联计划：[公告模块重构计划](../plans/2026-11-13-announcement-mvs.md)

## 1. 设计原因

### 1.1 背景与目标

将 AnnouncementUIModule 从直接依赖 AnnouncementManager，调整为现有 MVCS 框架的 Model / Service / UIModule 分层。保留公告启动流程、数据协议、有效期规则和现有 SimpleListView，不修改 GUI 绑定、Prefab 或场景。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 架构 | MVS + UIModule，不新增 Controller | 公告属于系统面板，没有场景、输入或玩法活动周期 |
| 数据所有权 | AnnouncementModel 持有快照、索引和展示数据 | 避免 Manager、Service 和 Model 各自维护一份业务状态 |
| I/O 和资源 | AnnouncementService 复用 AnnouncementBackend | 迁移原实现，不新建下载、缓存或存储框架 |
| 启动兼容 | Manager 只保留 Load 和启动弹窗入口 | 保持 GameCenter、GameLoadCtrl 和 GameContext 调用不变 |
| 选择状态 | 当前分类、条目及请求版本留在 UIModule | 这些状态只影响当前面板，不升级为全局状态 |
| 刷新事件 | Model 更新后广播类型化事件；已读通知携带条目 ID | 沿用 LoginModel、EventManager，红点更新不重绑列表或加载详情 |
| 详情请求 | 切换、隐藏、销毁时取消旧请求并验证版本 | 防止旧图片回写以及错误已读标记 |
| 准备请求 | Service 生命周期拥有共享任务，调用者只取消自己的等待 | 复用 UniTask AsyncLazy 支持并发等待，不因单个调用者取消而重复准备 |

### 1.3 边界与参考

不替换列表组件，不修改公告 DTO / CDN / 存储键，不扩大 ControllerManager 的基础功能，不修正历史公告的有效期。过期数据仍不可展示。

参考：[架构约定](../../../DevRecord/MVSC-ECS.md)、[ControllerManager](../../../Assets/Scripts/HotPatch/Core/Controller/ControllerManager.cs)、[LoginModel](../../../Assets/Scripts/HotPatch/GamePlay/Model/Login/LoginModel.cs)、[原公告设计](2026-10-17-announcement-system-design.md)。以当前源码 API 为准，不照搬旧规格中尚未落地的接口。

## 2. 问答记录

| 顺序 | 请求或确认 | 结果 |
|------|------------|------|
| 1 | 用户要求 AnnouncementUIModule 符合 MVCS，先给开发 plan | 本次先调查现有框架，不修改代码 |
| 2 | 工作流选择 | 用户选择 Superpowers 完整流程 |
| 3 | 用户随后要求不再提问，直接继续 | 根据源码给出包含职责、文件、任务和验收的计划草案 |
| 4 | 用户阅读上述计划后回复“开始实施” | 按该计划实施；不提交、不推送 |

本次没有额外的逐项细节问答，不将默认决策记作用户逐项选择。当前环境未挂载 writing-plans / executing-plans / verification-before-completion 插件；依据项目规范和已确认的聊天计划执行，不声称调用过插件。

## 3. 设计规格

### 3.1 文件与职责

- Model/Announcement/AnnouncementModel.cs：继承 GameModel，持有唯一快照，构建有效分类和条目视图，提供查询和内部更新。
- Model/Announcement/AnnouncementDataChangedEvent.cs：ReadItemId 为空表示完整数据更新，非空表示该条目的已读状态更新。
- Service/Announcement/AnnouncementService.cs：继承 GameService，拥有 Backend、准备任务、取消源和 Sprite 缓存，处理语言变化。
- Core/Controller/ControllerManager.cs：使用现有注册方式初始化公告 Model 和 Service。
- Core/Announcement/AnnouncementManager.cs：仅转发启动准备并编排启动弹窗。
- UI/UIModule/AnnouncementUIModule.cs：绑定列表、维持选择、展示详情和管理显示期请求。

现有 Backend、AnnouncementTypes、AnnouncementGUI、启动调用方和业务资源不变。

### 3.2 数据与事件

Model 接收快照、语言、当前时间和已读 ID 集合，不访问网络、文件、Sprite 或 GUI。保留原有重复 ID、分类关联、有效期、排序、本地化回退及富文本清理规则。完整快照应用完毕后广播事件；重复 MarkRead 不重复广播。

Service 从 Backend 取得已读结果并应用 Model。已读操作先持久化，再更新 Model。GUI 展示使用 Model 查询，不再调用 Manager 数据 API。

### 3.3 生命周期与异步

Model 先初始化，Service 后初始化；释放顺序相反。Manager 不手动释放 Service。Service 释放时取消准备和图片请求、反注册语言事件、销毁自有 Sprite 与 Texture；Model 释放时清空快照和索引。

UIModule 在 OnInit 绑定控件，在 OnShow 订阅模型事件并选择首项，在 OnHide / OnDispose 注销事件并取消详情请求。程序设置选中索引使用已有无通知 API，用户选择统一触发一次详情刷新。

完整数据更新按 ID 保持选择；条目消失时回退到首个有效条目；数据为空时清空正文和图片。已读事件只重绘对应行。

每次详情刷新取消上一请求、更新版本，立即显示正文并清空旧图；异步返回后仅当前有效请求可更新图片并标记已读。预期取消正常结束，其他异常包含操作和条目 ID。Service 取消令牌独立于面板请求，释放后不接受异步结果。

### 3.4 验收

- [x] 新 Model、Service 按现有框架注册，UI 不再访问 Manager 数据接口。
- [x] 300 组生成快照与原 Manager 的输出一致。
- [x] 14 组隔离宿主场景验证默认选择、快速切换、已读增量刷新、语言刷新、隐藏/销毁、服务先释放、并发准备、回退及启动取消。
- [x] 使用真实工程源代码及 Unity 引用编译 Runtime、Editor，新增文件实际收录。
- [ ] Unity 内验证真实列表布局、按钮、动画、图片适配及登录后的叠加显示。
- [ ] 使用有效公告验证真实 CDN 和实际持久化缓存链路。

隔离测试使用真实 Model、Service、UIModule、启动适配器及 UniTask；仅替换 Unity 宿主、事件传输、注册容器和外部 I/O，不将其结果当作原生 Unity UI 或真实 CDN 验收。
