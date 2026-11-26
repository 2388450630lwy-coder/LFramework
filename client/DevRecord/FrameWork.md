# 框架总览

项目内框架与第三方模块的索引；细节见各模块文档。

## 已实现

| 模块 | 一句话说明 | 文档 |
|------|------------|------|
| Patch | 热更新启动（Procedure 状态机 + YooAsset 三包 + HybridCLR），AOT 层，进 HotPatch 前完成 | [Patch.md](Patch.md) |
| GameCore | 启动编排与 Manager 生命周期（GameCenter / GameContext / WorkQueue），L0～L4 分层注册 | [GameCore.md](GameCore.md) |
| EventManager | 全局事件系统（RegisterEvent / BroadcastEvent），双通道 + Middleware，L0 基础设施 | [EventManager.md](EventManager.md) |
| FsmManager | 有限状态机（多实例、Composite、GraphView 图编辑），L0 基础设施 | [FsmManager.md](FsmManager.md) |
| ObjectPoolManager | C# 对象池（Get/Release），L0 基础设施 | [ObjectPoolManager.md](ObjectPoolManager.md) |
| TimerManager | 延时、循环和按帧计时，可按 owner 成批取消，L0 基础设施 | [TimerManager.md](TimerManager.md) |
| HttpManager | 运行时 REST/短连接 HTTP（UnityWebRequest + UniTask），L0 基础设施 | [HttpManager.md](HttpManager.md) |
| DownloadManager | 文件下载队列（默认 3 路并发、进度和取消），L0 基础设施 | [DownloadManager.md](DownloadManager.md) |
| ResourceManager | Res 资源加载封装（YooAsset 上层，引用计数 + Instantiate + Preload），L0 基础设施 | [ResourceManager.md](ResourceManager.md) |
| QualityManager | 画质六档分档（硬件/GPU/Luban）+ 六档 URP Asset 切换，L1 运行时环境 | [QualityManager.md](QualityManager.md) |
| InputManager | Input System 动作、上下文栈、输入屏蔽和设备方案，L1 运行时环境 | [InputManager.md](InputManager.md) |
| ConfigDataManager | Luban 配表规范 + 编辑器工具链 + 运行时 Tb* 加载，L2 数据层 | [ConfigDataManager.md](ConfigDataManager.md) |
| LocalizationManager | Luban 多语言查表、语言切换和 LocalizeText 刷新，L2 数据层 | [LocalizationManager.md](LocalizationManager.md) |
| Logger | 按通道过滤的日志封装（GameLogger），含编辑器通道窗口 | [Logger.md](Logger.md) |
| ScenesManager | YooAsset 附加场景加载、卸载和激活，L3 表现 | [ScenesManager.md](ScenesManager.md) |
| UIManager | L3 UI 门面（UIRoot、分层、UIModule 栈/池，ResourceManager 加载 Prefabs/UI） | [UIManager.md](UIManager.md) |
| NetWorkManager | Fantasy Gate 长连接与登录 RPC，L3 表现 | [NetWorkManager.md](NetWorkManager.md) |
| ControllerManager | Model / Service / Controller 注册与玩法 Enter/Exit，L4 业务 | [ControllerManager.md](ControllerManager.md) |
| AnnouncementManager | 启动期公告准备，就绪后在 UI 之上打开公告，L4 业务 | [AnnouncementManager.md](AnnouncementManager.md) |
| RedDotCtrl / RedDotModel | 红点树注册、批量汇总、动态子节点与业务模块，L4 业务（由 ControllerManager 托管） | [RedDotManager.md](RedDotManager.md) |
| Debugger | 调试器框架（GameDebugger），运行时浮窗 + 编辑器窗口，含控制台/层级/信息/内存/GM 等面板 | [Debugger.md](Debugger.md) |

## 编辑器

自定义工具窗统一 IMGUI 壳，新窗口走 `Game.Editor.Common`。布局如下：

```
┌─ 顶栏 Toolbar ─────────────────────────────────┐
│  保存 / 刷新 / 新增（左）          次要操作（右） │
├─ 左栏 ──┬─ 主区 ────────────────┬─ 右栏(可选) ─┤
│  列表   │  表格 / 检视 / 画布     │  属性        │
├─────────┴──────────────────────┴──────────────┤
│  底栏：状态     extra           [未保存]  错误  │
└────────────────────────────────────────────────┘
```

| 窗口 | 左栏 | 主区 | 右栏 | 菜单 |
|------|------|------|------|------|
| 配表 | Excel 列表 | 表格 + 日志 | 无 | 游戏框架/Luban/配表编辑器 |
| 事件 | 无 | 订阅 / 广播 | 无 | 游戏框架/事件/事件管理器 |
| 对象池 | 无 | 池列表 / 操作历史 | 无 | 游戏框架/对象池/对象池管理器 |
| 状态图 | 无 | GraphView | 属性 Tab | 游戏框架/状态机/状态图编辑器 |
| 日志 | 无 | 通道列表 | 无 | 游戏框架/日志/日志窗口 |

细节：[EditorFramework.md](EditorFramework.md)，Agent 约束：`.cursor/skills/unity-editor-layout`

## 第三方依赖

| 模块 | 一句话说明 | 文档 |
|------|------------|------|
| YooAsset | 资源三包（Res/Table/DLL）收集构建与运行时加载，Patch 与 Config 依赖 | [YooAsset.md](YooAsset.md) |
| HybridCLR | 热更 DLL 编译、AOT 元数据、DLL 包加载，HotPatch 代码热更 | [HybridCLR.md](HybridCLR.md) |

## 业务架构

HotPatch 业务按 [MVSC-ECS.md](MVSC-ECS.md) 分层：界面走 Model / View / Service，玩法生命周期在 Controller，场景实体走 Entity / Component / System。`GameManagerName` 的枚举顺序就是 Init 顺序，Release 逆序。

## 待建设（GameManagerName 已预留，GameContext 未注册）

| 层级 | 模块 | 预期职责 |
|------|------|----------|
| L1 | CameraManager | 相机管理 |
| L1 | ShaderManager | Shader 变体/热加载 |
| L2 | SDKManager | 平台 SDK |
| L3 | AudioManager | 音频 |
| L4 | NotificationManager | 通知/推送 |
