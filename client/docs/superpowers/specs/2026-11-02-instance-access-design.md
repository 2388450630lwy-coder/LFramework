# Manager 单例访问统一设计

> 日期：2026-11-02  
> 状态：代码已实施，Unity 场景与生成器验收待执行

## 1. 设计原因

### 1.1 背景与目标

当前 Manager 基类同时提供 `Instance` 和 `TryGetInstance`。按用户要求移除后者，统一通过 `Instance` 获取实例；同时保留已有的空值判断、就绪检查及降级行为，不将取得实例误认为初始化或加载完成。

### 1.2 关键决策

| 决策 | 选择 | 原因 |
|------|------|------|
| 访问入口 | 删除 `GameSingleObject<T>.TryGetInstance`，统一使用 `Instance` | 减少重复的单例访问入口 |
| 缺失实例 | 保留 `Instance` 当前行为：记录错误并返回 null | 用户选择保持当前 `Instance` 的诊断行为 |
| 可选依赖 | 取一次 `Instance` 并保留原有 null 分支 | 保留清理、资源销毁、回调等降级路径 |
| 初始化和加载 | 保留 `IsReady`、`IsLoaded` 等独立检查 | 实例注册不代表初始化或加载成功 |
| 迁移范围 | 运行时、Editor、调试工具、生成器和已生成代码 | 删除公开 API 后，这些代码都必须能编译及生成有效源码 |
| Model / Service | 缺失 ControllerManager 时继续抛 `InvalidOperationException` | 保留现有明确的异常契约，获取 Instance 时可能先记录错误 |

### 1.3 边界

| 负责 | 不负责 |
|------|--------|
| 迁移项目源码中的单例获取方式和生成模板 | 不改变 Manager 注册、初始化、加载和释放顺序 |
| 保持既有 null、就绪判断和降级操作 | 不保证项目外部程序集或反射调用兼容已删除 API |
| 验证运行时、Editor 及生成代码的编译和关键行为 | 不自动修改 DevRecord；若需同步按开发文档流程另行确认 |

### 1.4 参考

- `Assets/Scripts/HotPatch/Core/Common/GameSingleObject.cs`
- `Assets/Scripts/HotPatch/Core/Common/GameContext.cs`
- `Assets/Scripts/HotPatch/Core/Common/SingleTool.cs`
- `Assets/Scripts/HotPatch/Core/Controller/GameModel.cs`、`GameService.cs`
- `Assets/Scripts/Editor/Fsm/FsmGraphCodeTemplates.cs`、`Assets/Scripts/Editor/RedDot/RedDotPathEditor.cs`
- `DevRecord/GameCore.md`

## 2. 问答记录

| 顺序 | 问题摘要 | 选项 | 用户选择 |
|------|----------|------|----------|
| 1 | 多模块单例访问迁移的工作方式 | 完整设计流程 / 仅分析 / 直接修改 | 完整设计流程 |
| 2 | 是否认可统一 Instance 并保留空值、就绪、降级行为，迁移 Editor 和生成模板 | 认可继续 / 调整 | 认可，继续澄清 |
| 3 | Manager.Instance 在实例缺失时如何处理 | 静默返回 null / 记录错误并返回 null / 抛异常 | 记录错误并返回 null |
| 4 | 是否确认所述范围并编写设计文档 | 确认方案 / 修改 | 确认方案 |

## 3. 设计规格

### 3.1 访问与初始化

- 删除 `GameSingleObject<T>.TryGetInstance`；保留现有 `Instance` 读取方式、缺失时错误日志和 null 返回值。
- 将项目内该方法的调用替换为对应类型的 `Instance`；同一处逻辑需要多次使用时读取一次并存到局部变量，再判断 null。
- 同时保留原先的 `IsReady`、`IsLoaded`、取消状态及其他就绪或有效性判断。
- 不改变静态实例注册、释放及 Manager 初始化失败的现有行为。由于 `Instance` 缺失时会记录错误，原本静默的可选依赖、Editor 绘制和释放期判断可能产生额外日志；这是已确认的行为变化。

### 3.2 生命周期与错误处理

- 保留事件订阅和反订阅、资源销毁的备用路径、计时器缺失时的回调及异步回调完成逻辑。
- 不将捕获的实例跨越新的 await 边界，也不删除原有取消和释放保护。
- `GameModel<T>.Instance` 和 `GameService<T>.Instance` 在 ControllerManager 不存在时仍抛 `InvalidOperationException`；先访问 Manager 的 `Instance`，因此仍会按其规则记录缺失日志。
- 不改变登录或其他业务行为；不把编辑器下允许缺失的管理器无条件解引用。

### 3.3 文件范围及生成代码

- 运行时：`Assets/Scripts/HotPatch` 下的 Manager、UI、业务和 Controller 等调用点。
- 调试工具：`Assets/Scripts/ThirdParty/GameDebugger` 中依赖该 API 的项目源码。
- Editor：`Assets/Scripts/Editor` 中依赖该 API 的窗口及工具，遵循项目 Unity Editor 布局与 C# 规范。
- 同步修改 `FsmGraphCodeTemplates.cs`、`RedDotPathEditor.cs` 中的生成模板，以及仓库中对应的已生成源码。
- 使用全仓源码搜索确认不存在对已删除 API 的静态调用；保留第三方包和生成构建目录，除以上项目源码外不做无关修改。

### 3.4 验收标准

- [ ] `TryGetInstance` 定义和项目 C# 源码及生成模板中的引用已移除。
- [ ] Manager 缺失时 `Instance` 按原行为记录错误并返回 null；原有 null、加载就绪和兜底分支仍能执行。
- [ ] Model / Service 的缺失管理器异常类型不变。
- [ ] 初始化、正常运行、逆序释放及组件启停的访问符合上述规则；订阅、资源、计时器和异步回调路径未被跳过。
- [ ] FSM 和红点生成器生成的相关源码不再引用已删除 API，生成结果可编译。
- [ ] Unity 生成的项目文件列表完整时编译运行时与 Editor 项目；否则在 Unity 刷新后验证。完成改动文件的空白检查。
- [ ] 明确记录实际运行的测试及未能验证的 Unity 场景；不把编译通过当作运行时行为验收。

### 3.5 范围外

不重构单例所有权、初始化失败传播、加载流程或业务架构；不修改外部程序集。开发记录更新另行询问。
