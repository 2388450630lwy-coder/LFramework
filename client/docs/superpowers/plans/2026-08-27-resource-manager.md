# ResourceManager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现 HotPatch 运行时 ResourceManager（YooAsset Res 包门面），提供引用计数 Load/Release、Instantiate、PreloadAsync，以及 Editor + GameDebugger 调试工具。

**Architecture:** `ResourceManager` 门面 + `Internal/ResourceRegistry`（引用计数）+ `ResourcePackageAccessor` + `ResourceInstanceTracker`；对齐 ObjectPoolManager 风格。默认 `packageName = "Res"`，API 预留可选包名。

**Tech Stack:** Unity 2022.3, C#, YooAsset 2.3.18, Cysharp UniTask, GameCore (`GameSingleObject`), Game.Editor.Common IMGUI 壳, GameDebugger

## Global Constraints

- 修改/新增 `.cs` 前读取并遵循 `.agents/skills/csharp-code-style/SKILL.md`
- Editor 窗口读取并遵循 `.agents/skills/unity-editor-layout/SKILL.md`
- DevRecord 文档遵循 `.agents/skills/dev-record/SKILL.md`
- 不修改 Patch 层、不迁移 ConfigDataManager、不实现 Scene 加载与 GameObject 池
- Phase 1 错误策略：LogError/LogWarning，返回 null 或无效 Handle，不向业务抛异常
- 默认包名常量 `"Res"`（不引用 Patch 程序集）
- Internal 类命名空间 `Game.Core.Internal`
- 完成每任务后运行 `git diff --check`；不主动 git commit（除非用户要求）

**设计规格：** `docs/superpowers/specs/2026-08-27-resource-manager-design.md`

---

## File Map

| 文件 | 职责 |
|------|------|
| `Assets/Scripts/HotPatch/Core/Resource/ResourceStats.cs` | 调试快照 DTO |
| `Assets/Scripts/HotPatch/Core/Resource/ResHandle.cs` | 对外只读句柄 |
| `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceEntry.cs` | Registry 条目（AssetHandle + RefCount） |
| `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourcePackageAccessor.cs` | GetPackage 封装 |
| `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceRegistry.cs` | 引用计数表 |
| `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceInstanceTracker.cs` | 实例 GO 追踪 |
| `Assets/Scripts/HotPatch/Core/Resource/ResourceManager.cs` | 对外 API |
| `Assets/Scripts/HotPatch/Core/Common/GameContext.cs` | 注册 Manager |
| `Assets/Scripts/Editor/Resource/ResourceDebugWindow.cs` | Editor 调试窗 |
| `Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/ResourceInformationWindow.cs` | 运行时面板 |
| `Assets/Scripts/ThirdParty/GameDebugger/Framework/DebuggerManager.Register.cs` | 注册面板 |
| `DevRecord/ResourceManager.md` | 模块文档 |

---

### Task 1: DTO、ResourceEntry、ResourcePackageAccessor

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Resource/ResourceStats.cs`
- Create: `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceEntry.cs`
- Create: `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourcePackageAccessor.cs`

**Interfaces:**
- Produces: `ResourceStats`, `ResourceEntry`, `ResourcePackageAccessor.TryGetPackage(string, out ResourcePackage)`

- [ ] **Step 1: 创建 ResourceStats.cs**

```csharp
namespace Game.Core
{
    public sealed class ResourceStats
    {
        public string PackageName;
        public string Location;
        public int RefCount;
        public string AssetTypeName;
        public int InstanceCount;
    }
}
```

- [ ] **Step 2: 创建 ResourceEntry.cs**

```csharp
using UnityEngine;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourceEntry
    {
        public string PackageName { get; }
        public string Location { get; }
        public AssetHandle AssetHandle { get; }
        public int RefCount { get; set; }

        public ResourceEntry(string packageName, string location, AssetHandle assetHandle)
        {
            PackageName = packageName;
            Location = location;
            AssetHandle = assetHandle;
            RefCount = 1;
        }

        public bool IsAlive => AssetHandle != null && AssetHandle.Status == EOperationStatus.Succeed;

        public Object Asset => AssetHandle?.AssetObject;
    }
}
```

- [ ] **Step 3: 创建 ResourcePackageAccessor.cs**

```csharp
using Game.Logger;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourcePackageAccessor
    {
        public bool TryGetPackage(string packageName, out ResourcePackage package)
        {
            package = null;

            if (string.IsNullOrEmpty(packageName))
            {
                GameLogger.LogError("ResourcePackageAccessor.TryGetPackage failed, packageName is null or empty.");
                return false;
            }

            package = YooAssets.GetPackage(packageName);
            if (package == null)
            {
                GameLogger.LogError($"ResourcePackageAccessor.TryGetPackage failed, package not found. Package={packageName}");
                return false;
            }

            return true;
        }
    }
}
```

- [ ] **Step 4: 验证**

在 Unity 中触发脚本编译（或等待自动编译）。
Expected: 无编译错误。

- [ ] **Step 5: 检查 diff**

Run: `git diff --check`
Expected: 无 trailing whitespace 等问题。

---

### Task 2: ResHandle + ResourceRegistry

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Resource/ResHandle.cs`
- Create: `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceRegistry.cs`

**Interfaces:**
- Consumes: `ResourceEntry`, `ResourcePackageAccessor`
- Produces: `ResHandle`, `ResourceRegistry.TryAcquireSync`, `TryAcquireAsync`, `ReleaseEntry`, `GetSnapshot`

- [ ] **Step 1: 创建 ResHandle.cs**

```csharp
using UnityEngine;

namespace Game.Core
{
    public sealed class ResHandle
    {
        private readonly Internal.ResourceEntry _entry;

        internal ResHandle(Internal.ResourceEntry entry)
        {
            _entry = entry;
        }

        internal static ResHandle Invalid => new ResHandle(null);

        internal Internal.ResourceEntry Entry => _entry;

        public bool IsValid => _entry != null && _entry.IsAlive;

        public string PackageName => _entry?.PackageName;

        public string Location => _entry?.Location;

        public Object Asset => _entry?.Asset;
    }
}
```

- [ ] **Step 2: 创建 ResourceRegistry.cs**

```csharp
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourceRegistry
    {
        private readonly Dictionary<string, ResourceEntry> _entries = new();
        private readonly ResourcePackageAccessor _packageAccessor = new();

        public int EntryCount => _entries.Count;

        public ResHandle TryAcquireSync<T>(string location, string packageName) where T : Object
        {
            if (string.IsNullOrEmpty(location))
            {
                GameLogger.LogError("ResourceRegistry.TryAcquireSync failed, location is null or empty.");
                return ResHandle.Invalid;
            }

            string key = BuildKey(packageName, location);
            if (_entries.TryGetValue(key, out ResourceEntry existing))
            {
                existing.RefCount++;
                return new ResHandle(existing);
            }

            if (!_packageAccessor.TryGetPackage(packageName, out ResourcePackage package))
                return ResHandle.Invalid;

            AssetHandle handle = package.LoadAssetSync<T>(location);
            if (handle == null || handle.Status != EOperationStatus.Succeed)
            {
                GameLogger.LogError($"ResourceRegistry.TryAcquireSync failed. Package={packageName}, Location={location}, Error={handle?.LastError}");
                handle?.Release();
                return ResHandle.Invalid;
            }

            var entry = new ResourceEntry(packageName, location, handle);
            _entries.Add(key, entry);
            return new ResHandle(entry);
        }

        public async UniTask<ResHandle> TryAcquireAsync<T>(string location, string packageName,
            System.Threading.CancellationToken cancellationToken) where T : Object
        {
            if (string.IsNullOrEmpty(location))
            {
                GameLogger.LogError("ResourceRegistry.TryAcquireAsync failed, location is null or empty.");
                return ResHandle.Invalid;
            }

            string key = BuildKey(packageName, location);
            if (_entries.TryGetValue(key, out ResourceEntry existing))
            {
                existing.RefCount++;
                return new ResHandle(existing);
            }

            if (!_packageAccessor.TryGetPackage(packageName, out ResourcePackage package))
                return ResHandle.Invalid;

            AssetHandle handle = package.LoadAssetAsync<T>(location);
            await handle.ToUniTask(cancellationToken: cancellationToken);

            if (handle.Status != EOperationStatus.Succeed)
            {
                GameLogger.LogError($"ResourceRegistry.TryAcquireAsync failed. Package={packageName}, Location={location}, Error={handle.LastError}");
                handle.Release();
                return ResHandle.Invalid;
            }

            var entry = new ResourceEntry(packageName, location, handle);
            _entries.Add(key, entry);
            return new ResHandle(entry);
        }

        public bool TryRelease(ResHandle handle)
        {
            if (handle == null || !handle.IsValid)
            {
                GameLogger.LogWarning("ResourceRegistry.TryRelease ignored, handle is invalid.");
                return false;
            }

            ResourceEntry entry = handle.Entry;
            string key = BuildKey(entry.PackageName, entry.Location);

            if (!_entries.TryGetValue(key, out ResourceEntry registered) || !ReferenceEquals(registered, entry))
            {
                GameLogger.LogWarning($"ResourceRegistry.TryRelease ignored, entry not found. Location={entry.Location}");
                return false;
            }

            registered.RefCount--;
            if (registered.RefCount > 0)
                return true;

            registered.AssetHandle?.Release();
            _entries.Remove(key);
            return true;
        }

        public bool TryGetRefCount(string packageName, string location, out int refCount)
        {
            refCount = 0;
            if (!_entries.TryGetValue(BuildKey(packageName, location), out ResourceEntry entry))
                return false;

            refCount = entry.RefCount;
            return true;
        }

        public bool IsLoaded(string packageName, string location)
        {
            return _entries.ContainsKey(BuildKey(packageName, location));
        }

        public void ReleaseAll()
        {
            foreach (ResourceEntry entry in _entries.Values)
                entry.AssetHandle?.Release();

            _entries.Clear();
        }

        public List<ResourceStats> BuildSnapshot(ResourceInstanceTracker instanceTracker)
        {
            var result = new List<ResourceStats>(_entries.Count);
            foreach (ResourceEntry entry in _entries.Values)
            {
                result.Add(new ResourceStats
                {
                    PackageName = entry.PackageName,
                    Location = entry.Location,
                    RefCount = entry.RefCount,
                    AssetTypeName = entry.Asset != null ? entry.Asset.GetType().Name : "null",
                    InstanceCount = instanceTracker != null
                        ? instanceTracker.GetInstanceCount(entry.PackageName, entry.Location)
                        : 0
                });
            }

            return result;
        }

        private static string BuildKey(string packageName, string location)
        {
            return $"{packageName}|{location}";
        }
    }
}
```

- [ ] **Step 3: 验证编译**

Expected: 无编译错误。

- [ ] **Step 4: `git diff --check`**

---

### Task 3: ResourceInstanceTracker

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Resource/Internal/ResourceInstanceTracker.cs`

**Interfaces:**
- Produces: `Track`, `Untrack`, `GetInstanceCount`, `DestroyAllInstances`

- [ ] **Step 1: 创建 ResourceInstanceTracker.cs**

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class ResourceInstanceTracker
    {
        private readonly Dictionary<int, InstanceInfo> _instances = new();

        public void Track(GameObject instance, string packageName, string location)
        {
            if (instance == null)
                return;

            _instances[instance.GetInstanceID()] = new InstanceInfo(instance, packageName, location);
        }

        public void Untrack(GameObject instance)
        {
            if (instance == null)
                return;

            _instances.Remove(instance.GetInstanceID());
        }

        public int GetInstanceCount(string packageName, string location)
        {
            int count = 0;
            foreach (InstanceInfo info in _instances.Values)
            {
                if (info.Instance == null)
                    continue;

                if (info.PackageName == packageName && info.Location == location)
                    count++;
            }

            return count;
        }

        public void DestroyAllInstances()
        {
            foreach (InstanceInfo info in _instances.Values)
            {
                if (info.Instance != null)
                    Object.Destroy(info.Instance);
            }

            _instances.Clear();
        }

        private sealed class InstanceInfo
        {
            public GameObject Instance;
            public string PackageName;
            public string Location;

            public InstanceInfo(GameObject instance, string packageName, string location)
            {
                Instance = instance;
                PackageName = packageName;
                Location = location;
            }
        }
    }
}
```

- [ ] **Step 2: 验证编译 + `git diff --check`**

---

### Task 4: ResourceManager 核心 API

**Files:**
- Create: `Assets/Scripts/HotPatch/Core/Resource/ResourceManager.cs`

**Interfaces:**
- Consumes: `ResourceRegistry`, `ResourceInstanceTracker`
- Produces: 设计规格第 4 节全部 public API

- [ ] **Step 1: 创建 ResourceManager.cs**

```csharp
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class ResourceManager : GameSingleObject<ResourceManager>
    {
        public const string DefaultPackageName = "Res";

        private ResourceRegistry _registry;
        private ResourceInstanceTracker _instanceTracker;

        protected override void OnInit()
        {
            _registry = new ResourceRegistry();
            _instanceTracker = new ResourceInstanceTracker();

            var accessor = new ResourcePackageAccessor();
            if (!accessor.TryGetPackage(DefaultPackageName, out _))
                GameLogger.LogWarning($"ResourceManager initialized but default package not found. Package={DefaultPackageName}");
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            _instanceTracker?.DestroyAllInstances();
            _registry?.ReleaseAll();

            _instanceTracker = null;
            _registry = null;
        }

        public ResHandle LoadAssetSync<T>(string location, string packageName = DefaultPackageName) where T : Object
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.LoadAssetSync failed, manager is not initialized.");
                return ResHandle.Invalid;
            }

            return _registry.TryAcquireSync<T>(location, packageName);
        }

        public UniTask<ResHandle> LoadAssetAsync<T>(string location, string packageName = DefaultPackageName,
            CancellationToken cancellationToken = default) where T : Object
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.LoadAssetAsync failed, manager is not initialized.");
                return UniTask.FromResult(ResHandle.Invalid);
            }

            return _registry.TryAcquireAsync<T>(location, packageName, cancellationToken);
        }

        public GameObject InstantiateSync(string location, Transform parent = null, string packageName = DefaultPackageName)
        {
            ResHandle handle = LoadAssetSync<GameObject>(location, packageName);
            return InstantiateFromHandle(handle, parent);
        }

        public async UniTask<GameObject> InstantiateAsync(string location, Transform parent = null,
            string packageName = DefaultPackageName, CancellationToken cancellationToken = default)
        {
            ResHandle handle = await LoadAssetAsync<GameObject>(location, packageName, cancellationToken);
            return InstantiateFromHandle(handle, parent);
        }

        public void Release(ResHandle handle)
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.Release failed, manager is not initialized.");
                return;
            }

            _registry.TryRelease(handle);
        }

        public void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
            {
                GameLogger.LogWarning("ResourceManager.ReleaseInstance ignored, instance is null.");
                return;
            }

            _instanceTracker?.Untrack(instance);
            Object.Destroy(instance);
        }

        public async UniTask PreloadAsync(IReadOnlyList<string> locations, string packageName = DefaultPackageName,
            CancellationToken cancellationToken = default)
        {
            if (locations == null || locations.Count == 0)
                return;

            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.PreloadAsync failed, manager is not initialized.");
                return;
            }

            for (int i = 0; i < locations.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await LoadAssetAsync<Object>(locations[i], packageName, cancellationToken);
            }
        }

        public bool IsLoaded(string location, string packageName = DefaultPackageName)
        {
            return _registry != null && _registry.IsLoaded(packageName, location);
        }

        public int GetRefCount(string location, string packageName = DefaultPackageName)
        {
            if (_registry == null || !_registry.TryGetRefCount(packageName, location, out int refCount))
                return 0;

            return refCount;
        }

        public IReadOnlyList<ResourceStats> GetLoadedSnapshot()
        {
            if (_registry == null)
                return System.Array.Empty<ResourceStats>();

            return _registry.BuildSnapshot(_instanceTracker);
        }

        private GameObject InstantiateFromHandle(ResHandle handle, Transform parent)
        {
            if (!handle.IsValid || handle.Asset is not GameObject prefab)
            {
                GameLogger.LogError($"ResourceManager.Instantiate failed, asset is not a valid GameObject. Location={handle?.Location}");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, parent);
            _instanceTracker.Track(instance, handle.PackageName, handle.Location);
            return instance;
        }
    }
}
```

- [ ] **Step 2: 验证编译**

Expected: 无编译错误。

- [ ] **Step 3: Play Mode 冒烟（手动）**

1. 临时在任意已运行脚本中加调试代码（或等 Task 5 注册后用 GameDebugger）：
   `ResourceManager.Instance.LoadAssetSync<UnityEngine.Object>("某个已收集的 Res 地址");`
2. Expected: Console 无 Error；`GetRefCount` 为 1。

- [ ] **Step 4: `git diff --check`**

---

### Task 5: GameContext 注册

**Files:**
- Modify: `Assets/Scripts/HotPatch/Core/Common/GameContext.cs:29`

**Interfaces:**
- Consumes: `ResourceManager`

- [ ] **Step 1: 取消注释注册行**

将：

```csharp
// AddGameManager<ResourceManager>(GameManagerName.ResourceManager);
```

改为：

```csharp
AddGameManager<ResourceManager>(GameManagerName.ResourceManager);
```

- [ ] **Step 2: Play Mode 验证**

1. 进入 Play（Patch → HotPatch 完整流程）
2. `ResourceManager.TryGetInstance(out var rm)` 应为 true
3. Expected: Init 顺序正常，无 Manager 异常 Log

- [ ] **Step 3: `git diff --check`**

---

### Task 6: Editor ResourceDebugWindow

**Files:**
- Create: `Assets/Scripts/Editor/Resource/ResourceDebugWindow.cs`

**Interfaces:**
- Consumes: `ResourceManager.GetLoadedSnapshot()`

- [ ] **Step 1: 创建 ResourceDebugWindow.cs**

```csharp
using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class ResourceDebugWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/资源/资源管理器";
        private const string WindowTitle = "资源管理器";
        private const float ListHeight = 220f;
        private const float RefreshButtonWidth = 50f;

        private Vector2 _listScroll;
        private int _selectedIndex = -1;
        private string _status = "就绪";

        protected override bool HasLeftPane => true;

        [MenuItem(MenuPath, false, 30)]
        public static void Open()
        {
            var window = GetWindow<ResourceDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                        Repaint();
                },
                () =>
                {
                    if (Application.isPlaying && ResourceManager.TryGetInstance(out ResourceManager resourceManager))
                        GUILayout.Label($"已加载: {resourceManager.GetLoadedSnapshot().Count}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawLeftPane()
        {
            if (!Application.isPlaying || !ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                EditorGUILayout.HelpBox("请进入 Play 模式且 ResourceManager 已初始化。", MessageType.Info);
                return;
            }

            var snapshot = resourceManager.GetLoadedSnapshot();
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < snapshot.Count; i++)
            {
                ResourceStats stats = snapshot[i];
                string label = $"{stats.Location} ({stats.RefCount})";
                if (GUILayout.Toggle(_selectedIndex == i, label, EditorStyles.toolbarButton))
                    _selectedIndex = i;
            }
            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 ResourceManager 已加载资源。", MessageType.Info);
                return;
            }

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                _status = "ResourceManager 未初始化";
                EditorGUILayout.HelpBox("ResourceManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            var snapshot = resourceManager.GetLoadedSnapshot();
            if (_selectedIndex < 0 || _selectedIndex >= snapshot.Count)
            {
                EditorGUILayout.HelpBox("从左栏选择一条资源记录。", MessageType.Info);
                return;
            }

            ResourceStats stats = snapshot[_selectedIndex];
            using (EditorPane.BeginBox())
            {
                EditorGUILayout.LabelField("Package", stats.PackageName);
                EditorGUILayout.LabelField("Location", stats.Location);
                EditorGUILayout.LabelField("RefCount", stats.RefCount.ToString());
                EditorGUILayout.LabelField("Asset Type", stats.AssetTypeName);
                EditorGUILayout.LabelField("Instance Count", stats.InstanceCount.ToString());
            }
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }
    }
}
```

- [ ] **Step 2: 打开菜单验证**

Unity 菜单 → `游戏框架/资源/资源管理器`
Expected: 窗口正常打开，Play 模式下可看到快照列表。

- [ ] **Step 3: `git diff --check`**

---

### Task 7: GameDebugger ResourceInformationWindow

**Files:**
- Create: `Assets/Scripts/ThirdParty/GameDebugger/SubDebuggerWindows/ResourceInformationWindow.cs`
- Modify: `Assets/Scripts/ThirdParty/GameDebugger/Framework/DebuggerManager.Register.cs`

- [ ] **Step 1: 创建 ResourceInformationWindow.cs**

```csharp
using Game.Core;
using UnityEngine;

namespace Debugger
{
    public class ResourceInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Resource Information</b>");

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                GUILayout.BeginVertical("box");
                DrawItem("Status", "ResourceManager is not initialized.");
                GUILayout.EndVertical();
                return;
            }

            var snapshot = resourceManager.GetLoadedSnapshot();
            GUILayout.BeginVertical("box");
            DrawItem("Loaded Count", snapshot.Count.ToString());
            GUILayout.EndVertical();

            for (int i = 0; i < snapshot.Count; i++)
                DrawResource(snapshot[i]);
        }

        private static void DrawResource(ResourceStats stats)
        {
            GUILayout.Label(string.Format("<b>{0}</b>", stats.Location));
            GUILayout.BeginVertical("box");
            {
                DrawItem("Package", stats.PackageName);
                DrawItem("Location", stats.Location);
                DrawItem("Ref Count", stats.RefCount.ToString());
                DrawItem("Asset Type", stats.AssetTypeName);
                DrawItem("Instance Count", stats.InstanceCount.ToString());
            }
            GUILayout.EndVertical();
        }
    }
}
```

- [ ] **Step 2: 修改 DebuggerManager.Register.cs**

在字段区 `_objectPoolInformationWindow` 附近添加：

```csharp
private ResourceInformationWindow _resourceInformationWindow = new ResourceInformationWindow();
```

在 `RegisterDebuggerWindows()` 中 `_objectPoolInformationWindow` 注册行之后添加：

```csharp
RegisterDebuggerWindow("Profiler/Resource", _resourceInformationWindow);
```

- [ ] **Step 3: Play Mode 验证**

打开 GameDebugger 浮窗 → `Profiler/Resource`
Expected: 显示已加载资源列表（Play 中 Load 过资源后）。

- [ ] **Step 4: `git diff --check`**

---

### Task 8: DevRecord 文档

**Files:**
- Create: `DevRecord/ResourceManager.md`
- Modify: `DevRecord/FrameWork.md`
- Modify: `DevRecord/GameCore.md`

- [ ] **Step 1: 创建 DevRecord/ResourceManager.md**

内容包含：职责概览、关键路径表、架构简图、对外 API 列表、引用计数语义、Instantiate/Release 约定、调试工具菜单、Phase 2 预留（对象池）、已知注意点。风格对齐 `DevRecord/ObjectPoolManager.md`。

- [ ] **Step 2: 更新 FrameWork.md**

将 ResourceManager 从「待建设」移入「已实现」表格，链接 `ResourceManager.md`。

- [ ] **Step 3: 更新 GameCore.md**

L0 行 ResourceManager 状态改为已启用；「当前已注册」列表加入 ResourceManager。

- [ ] **Step 4: `git diff --check`**

---

## Final Verification Checklist

- [ ] Res 包 Sync/Async Load，RefCount 正确递增/递减
- [ ] InstantiateSync/Async 创建实例；ReleaseInstance 销毁实例
- [ ] PreloadAsync 批量加载后 IsLoaded 为 true
- [ ] Release 归零后 Registry 无残留
- [ ] Editor 窗口 + GameDebugger 面板可查看快照
- [ ] OnRelease 无异常 Log
- [ ] `git diff --check` 通过

---

## Spec Coverage Self-Review

| 规格章节 | 对应 Task |
|----------|-----------|
| 定位与边界 | Task 4, 5 |
| 架构与文件 | Task 1–4, 6, 7 |
| 对外 API | Task 4 |
| 引用计数 | Task 2, 4 |
| Instantiate | Task 3, 4 |
| Preload | Task 4 |
| 调试工具 | Task 6, 7 |
| GameContext 集成 | Task 5 |
| DevRecord | Task 8 |
| Phase 1 不做项 | 未纳入 Task（符合预期） |
