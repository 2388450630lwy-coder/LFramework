# UI 框架移植 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or executing-plans.

**Goal:** 将 UIFrameworkExport 核心 UIModule/GUI、UIComponents（原 FpUI）Runtime、图集运行时与 Editor 适配到 HotPatch，对齐 MVSC-ECS 与 GameContext UIManager。

**Architecture:** UIManager(L3) + UILayers(Resources/UIRoot) + UIModuleManager；ResourceManager 经 UIAssetLoader；业务 UIModule 显式注册。

**Tech Stack:** Unity 2022.3, YooAsset/ResourceManager, UIComponents, UniTask

## Global Constraints

- 不引入 qt ResourceManagement / ProjectM.Core
- UIRoot：`Resources/UIRoot.prefab` 六层映射
- UI Prefab YooAsset：`Prefabs/UI/`
- MVSC：BaseGUI=View，UIModule 管生命周期

---

### Task 1: 第三方与 Editor 拷贝 — 已完成

- UIComponents、SharedUtility、BuildAtlas、CheckUIPrefabAtlas

### Task 2: 运行时核心 — 已完成

- UILayerType / UILayers / UIManager / UIAssetLoader
- UIModule 栈迁移与 ResourceManager 适配
- SpriteAtlas 运行时重写

### Task 3: GameContext 注册 — 已完成

### Task 4: 待用户 Unity 刷新后验证

- [ ] Unity 重新生成 csproj 后编译
- [ ] 配置 YooAsset Collector `Prefabs/UI/`
- [ ] UIModuleRegistry 注册首个业务面板
