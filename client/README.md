

# Unity 游戏客户端项目

## 项目简介

本项目是一个基于 Unity 的游戏客户端框架，集成了 HybridCLR 热更新、Luban 数据配置、YooAsset 资源管理等功能，为游戏开发提供完整的解决方案。

## 技术栈

- **Unity 2022.3+** - 游戏引擎
- **HybridCLR** - 热更新解决方案，支持完整 AOT 与热更互调
- **YooAsset** - 资源管理系统，支持多种加载模式
- **Luban** - 数据配置工具，支持 Excel 编辑与代码生成
- **GameLogger** - 轻量级日志系统，支持通道与优先级
- **GameDebugger** - 运行时调试工具，提供多种调试窗口

## 核心模块

### HybridCLR 热更模块

HybridCLR 是本项目的核心热更方案，提供完整的 AOT 与热更互调能力：

- 支持在 Editor 环境和真机环境无缝切换
- 自动处理 AOT 泛型依赖
- 与 YooAsset 深度集成，程序集作为 AssetBundle 加载
- 支持增量编译，编译速度快

### YooAsset 资源管理

YooAsset 提供统一的资源加载接口，支持：

- Editor 模拟模式：无需构建即可测试热更代码
- 离线运行模式：本地资源加载
- 在线运行模式：CDN 资源更新
- 三种包类型：Res 包、Table 包、DLL 包

### Luban 数据配置

Luban 提供了完整的数据配置解决方案：

- Excel 编辑器支持单元格编辑、撤销、重做、搜索
- 一键生成 C# 代码和数据文件
- 严格的类型校验和错误提示
- 支持 Bean、Enum、Table 三种数据结构

### 事件系统

EventManager 提供两种事件模式：

- 强类型事件：编译期安全，支持任意类型
- 整型事件：高性能，适用于高频场景
- 支持 Middleware 扩展
- 完整的注册与广播日志记录

### 调试系统

GameDebugger 提供多种运行时调试能力：

- Console 窗口：日志查看与筛选
- GM 窗口：游戏大师指令
- Hierarchy 窗口：场景对象树
- Memory 窗口：内存使用分析
- FPS 计数器：性能监控

## 项目结构

```
Assets/
├── Scripts/
│   ├── HotPatch/          # 热更代码
│   │   ├── Core/          # 核心框架（GameCenter、EventManager 等）
│   │   ├── Tables/        # Luban 生成的配表代码
│   │   └── GamePlay/      # 游戏玩法逻辑
│   ├── Patch/             # 启动与热更新流程
│   │   ├── Component/     # 通用组件
│   │   ├── InitialCtrl/   # 初始化 UI 控制
│   │   ├── Procedure/     # 流程状态机
│   │   └── Settings/      # 配置资源
│   ├── Editor/            # 编辑器工具
│   │   ├── Luban/         # Luban 配置编辑器
│   │   └── Event/         # 事件调试窗口
│   └── ThirdParty/        # 第三方库
│       ├── GameLogger/    # 日志系统
│       └── GameDebugger/  # 调试工具
├── GameRes/               # 游戏资源
│   ├── Art/               # 美术资源（音效、特效、UI 等）
│   ├── DLL/               # AOT 程序集
│   └── Table/             # 配表数据
└── Resources/             # Unity 资源

../Tables/                 # 与 client 同级：Luban 源表与导表工具
├── Excel/                 # Excel 数据配置
├── Tools/                 # Luban 工具链
└── README.md              # 配置说明
```

## 快速开始

### 环境要求

- Unity 2022.3 或更高版本
- .NET Standard 2.1
- HybridCLR 插件（通过 Package Manager 安装）

### 配置步骤

1. 打开项目，导入 HybridCLR 插件
2. 配置 `PatchSettings` 资源（PatchResourcesConfig、PatchHybridConfig）
3. 编辑 Luban 配表并生成代码
4. 选择运行模式（Editor Simulate / 离线 / 在线）
5. 构建并测试

### 开发流程

1. **配表开发**：使用 `游戏框架/Luban/配表编辑器` 菜单编辑 Excel
2. **热更开发**：在 `Assets/Scripts/HotPatch` 目录下编写代码
3. **调试运行**：使用 `游戏框架/打开目录` 菜单打开各数据目录
4. **热更新构建**：通过 `HybridCLR/Build/BuildAssets` 菜单构建资源

## 开发规范

### 代码风格

- 遵循 C# 代码规范（见 `.cursor/skills/csharp-code-style.mdc`）
- 使用 PascalCase 命名类和方法
- 私有字段使用 _camelCase 前缀
- 异步方法使用 Async 后缀

### 事件注册

- 优先使用强类型事件
- 记得在适当时机注销事件
- 避免在 Update 中频繁注册/注销

### 日志规范

- 使用 `GameLogger.Log()` 替代 `Debug.Log()`
- 指定合适的 Channel 和 Priority
- 生产环境只输出必要日志

## 常见问题

### HybridCLR 编译失败

确保已安装 HybridCLR 插件，并在 `Project Settings > HybridCLR Settings` 中正确配置。

### 配表导入报错

检查 Excel 格式是否符合 Luban 规范，使用 `游戏框架/Luban/配表编辑器` 菜单打开编辑器查看错误信息。

### 资源加载失败

根据 `PatchServerTypeEnum` 检查资源配置的 URL 是否正确，确认目标服务器可达。

## 相关文档

- [Luban 配置说明](../Tables/README.md)
- [开发记录](DevRecord/DevRecord.md)
- [框架文档](DevRecord/FrameWork.md)

## 许可证

本项目遵循相关开源协议。