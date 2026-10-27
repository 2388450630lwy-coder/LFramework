# 开发文档

## 2026-08-28（周五）

### 今日完成
- **QualityManager Phase 1~3** 全链路落地：六档 URP Asset、运行时分档、Luban 三表驱动、GameDebugger 调试面板
- URP 迁移清理：删除过渡产物 `URP_Asset_Mobile/PC`；Phase1 工具改为仅创建 Renderer
- 模块文档：`DevRecord/QualityManager.md`；更新 `FrameWork.md`、`GameCore.md`、`Debugger.md`

### 待跟进
- Unity Play 验证：ConfigLoadedEvent 后 Phase B 分档、Debugger 切档
- 重打 YooAsset **Table** 包（含 `tbquality*` / `tbgpuprofile` JSON）

## 2026-08-25（周二）

### 今日完成
- 实现 L0 **HttpManager**（`UnityWebRequest + UniTask`）：REST 异步/回调双模式、并发队列（默认 6 路）、Cancel/CancelAll、BaseUrl 与默认 Header
- 源码：`Assets/Scripts/HotPatch/Core/Http/`（HttpManager / HttpRequestConfig / HttpResponse / Internal 队列与 UWR 封装）
- `GameContext.RegisterGameManagers()` 注册 HttpManager（位于 ObjectPoolManager 之后）
- 模块文档：`DevRecord/HttpManager.md`；同步更新 `FrameWork.md`、`GameCore.md`
- 按项目 C# 规范修正 Http 模块参数换行与 Log 调用格式

### 后续计划
- HttpManager 运行时冒烟测试（GET/POST/超时/Cancel）
- ResourceManager → UIManager → NetWorkManager

## 2026-05-12（周二）

### 今日完成
- Logger 通道扩展（Patch / Resource / NetWork / UI / Localisation / Audio）
- Debugger 框架开发

### 进行中 / 待跟进
- Debugger 中 GM 指令开发

## 2026-04-19（周日）

### 今日完成

1. 初始项目上传，导入`YooAsset`、`HybrildCLR`、`NUint`、`CursorEditor`、`Logger`日志系统
2. 在仓库根目录确立 `DevDocs.md` 作为项目开发文档与每日日志载体。
3. 新增 Cursor 项目 skill：`.cursor/skills/dev-daily-log/SKILL.md`

### 备注

#### 导入路径：

1. `YooAsset`导入：https://www.yooasset.com/

2. `HyBridCLR`导入：https://www.hybridclr.cn/

3. `NUint`导入：

   - 打开 **Package Manager** (Window > Package Manager)

   - 点击左上角 **"+"** → **Add package by name...**

   - 输入：`com.unity.test-framework`

4. `Logger`日志：https://github.com/Semaeopus/Unity-Logger
