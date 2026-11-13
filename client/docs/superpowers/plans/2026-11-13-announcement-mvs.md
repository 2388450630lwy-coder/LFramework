# 公告模块 MVS 重构计划

> 日期：2026-11-13
>
> 状态：实现、隔离编译及逻辑验证完成；Unity 集成验收待执行
>
> 设计规格：[公告模块 MVS 重构设计](../specs/2026-11-13-announcement-mvs-design.md)

## 执行约束

- 依据用户已确认的聊天计划实施，遵循 minimal-code-changes 和两份 C# 规范。
- 不新增空壳 Controller、通用 Repository、事件系统或第三方依赖。
- 不替换 SimpleListView，不编辑 GUI 生成绑定、Prefab、字体、场景或公告数据。
- 保留工作区已有四项资源修改；不提交、不推送。
- 插件未挂载，按项目共享流程手工执行，不声称使用了不可用的插件。

## 任务 1：拆分 Model

- [x] 新增 AnnouncementModel 和 AnnouncementDataChangedEvent。
- [x] 迁移快照、分类/条目索引、有效性规则、排序、本地化和富文本处理。
- [x] 时间、语言、已读集合由 Service 提供，不引入 Model I/O。
- [x] 完整数据和已读变化分开通知，重复已读不重复发布。

## 任务 2：拆分 Service

- [x] 新增 AnnouncementService，迁移原 Backend 使用、准备流程、缓存回退及图片缓存。
- [x] Service 监听语言变化，取得持久化已读结果并更新 Model。
- [x] 明确共享准备任务和调用者等待的取消边界。
- [x] 释放时取消任务、反注册事件、销毁自有 Sprite 和 Texture。

## 任务 3：接入框架与启动兼容

- [x] ControllerManager 注册公告 Model 和 Service。
- [x] AnnouncementManager 仅保留启动加载与启动弹窗入口。
- [x] 保留启动任务完成回调，处理取消和异常，不改变现有启动调用位置。

## 任务 4：调整 UIModule

- [x] UI 改为读 Model、调 Service、通过 EventManager 接收通知。
- [x] 控件绑定只做一次，显示期订阅与隐藏/销毁注销对应。
- [x] 默认选择使用无通知 API，详情请求只启动一次。
- [x] 快速切换取消旧请求并验证版本，不允许旧结果覆盖或误标已读。
- [x] 完整数据更新按 ID 保持选择，已读事件仅刷新对应行，空数据清除旧详情。

## 任务 5：验证

### 已执行

1. 在系统临时目录创建验证工程，使用正式 Runtime / Editor 源文件和实际 Unity 引用；补齐新文件，不修改 Unity 生成的 csproj。两项构建通过，均为 0 warnings / 0 errors。
2. 将原 Manager 基线仅重命名类型后与新 Model 一起编译，对比 300 组快照的分类、条目、排序、语言、富文本及红点输出，全部一致。
3. 使用真实业务源码及项目 UniTask DLL 运行 14 组宿主隔离场景：数据规则、状态/事件、过期缓存、默认及快速选择、面板生命周期、语言刷新、分类切换与选择回退、纯文本与资源释放、服务先释放、并发准备及调用者取消、离线回退、新快照安装/不支持 schema 回退、启动取消回调。
4. 检查新增 meta GUID、旧 API 引用、改动差异和空白格式；对已有四项资源与操作前哈希比较，确认内容未被本任务改动。
5. Unity 已自动将新增文件收录到生成的工程文件；随后实际执行 `dotnet build Assembly-CSharp.csproj --verbosity quiet` 和 `dotnet build Assembly-CSharp-Editor.csproj --verbosity quiet`，均成功、0 errors。完整依赖构建分别报告 23 / 17 条既有第三方依赖告警（SharedUtility、UIComponents、HybridCLR、UniTask），本次公告脚本无告警。VS Code Problems 的 Error 查询为空。

验证入口与基线保留在系统临时目录 `announcement-mvs-nemmuhl8`，不是项目运行依赖：

- `Assembly-CSharp.validation.csproj`
- `Assembly-CSharp-Editor.validation.csproj`
- `HostChecks.csproj`、`Host.cs`、`Checks.cs`、`LegacyAnnouncementManager.cs`
- `baseline/`、`baseline.json`

### 未执行

- Unity Play Mode 中的真实 SimpleListView、按钮、动画、图片尺寸和登录后叠加显示。
- 真实 CDN、网络失败及实际本地持久化数据的集成验收。

本会话没有 Unity 编辑器执行通道；不关闭用户编辑器或启动第二个占用相同项目的 batchmode 实例。宿主隔离测试不覆盖原生 Unity 控件和真实网络。公告内容必须处于有效期内，不能通过去掉过期过滤来验收弹窗。
