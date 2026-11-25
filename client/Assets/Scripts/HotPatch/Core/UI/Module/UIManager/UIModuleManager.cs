using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        public const float DefaultAutoDestroyTime = 15f;
#else
        public const float DefaultAutoDestroyTime = 20f;
#endif

        private readonly struct ModuleRegistration
        {
            public Type ModuleType { get; }
            public bool HideMainHud { get; }
            public UILayerType Layer { get; }

            public ModuleRegistration(Type moduleType, bool hideMainHud, UILayerType layer)
            {
                ModuleType = moduleType;
                HideMainHud = hideMainHud;
                Layer = layer;
            }
        }

        private readonly struct MainHudStackState
        {
            public bool NeedShowMainHud { get; }
            public bool NeedHideMainHud { get; }

            public MainHudStackState(bool needShowMainHud, bool needHideMainHud)
            {
                NeedShowMainHud = needShowMainHud;
                NeedHideMainHud = needHideMainHud;
            }
        }

        private static readonly Dictionary<string, UIModulePoolItem> _uiModulePoolItems = new();
        private static readonly List<string> _openCoverVisibleScratch = new();

        private static Dictionary<string, ModuleRegistration> _moduleRegistrations;
        private static Dictionary<Type, string> _moduleTypeNameDict;
        private static Dictionary<string, IUIModule> _moduleDict;
        private static Dictionary<string, IUIModule> _sceneUIModuleDict;
        private static Dictionary<string, IUIModule> _freeUIModuleDict;
        private static List<IUIModule> _activatedModuleList;
        private static HashSet<string> _activatedModuleNames;
        private static Dictionary<string, List<string>> _openCoverVisibleByModule;
        private static string[] _hudNames = Array.Empty<string>();
        private static int _hudHideFlag;

        public static event Action CloseAllEvent;

        public static IReadOnlyList<IUIModule> ActivatedModuleList => _activatedModuleList;

        public static void Setup()
        {
            _moduleRegistrations = new Dictionary<string, ModuleRegistration>();
            _moduleTypeNameDict = new Dictionary<Type, string>();
            _sceneUIModuleDict = new Dictionary<string, IUIModule>();
            _moduleDict = new Dictionary<string, IUIModule>();
            _freeUIModuleDict = new Dictionary<string, IUIModule>();
            _activatedModuleList = new List<IUIModule>();
            _activatedModuleNames = new HashSet<string>();
            _openCoverVisibleByModule = new Dictionary<string, List<string>>();
            _hudHideFlag = 0;
            RegisterFrameworkEventHandlers();
        }

        public static void Reset()
        {
            _hudHideFlag = 0;
        }

        public static void Dispose()
        {
            DisposeModuleDictionary(_moduleDict);
            DisposeModuleDictionary(_sceneUIModuleDict);
            DisposeModuleDictionary(_freeUIModuleDict);

            foreach (UIModulePoolItem poolItem in _uiModulePoolItems.Values)
                UIModulePoolItem.Release(poolItem);

            _uiModulePoolItems.Clear();
            ClearActivatedModules();
            _openCoverVisibleByModule?.Clear();
            _hudHideFlag = 0;
            UnregisterFrameworkEventHandlers();
            _suppressedHideCallbacks.Clear();
        }

        public static void RegisterModule(string name, Type moduleType, bool hideMainHud = false, UILayerType layer = UILayerType.Middle)
        {
            if (_moduleRegistrations.ContainsKey(name))
            {
                GameLogger.LogWarning($"UIModuleManager.RegisterModule duplicate key, ignored. Key={name}", Channel.UI);
                return;
            }

            _moduleRegistrations.Add(name, new ModuleRegistration(moduleType, hideMainHud, layer));
            _moduleTypeNameDict.Add(moduleType, name);
        }

        public static void SetMainHudModuleKeys(params string[] names)
        {
            _hudNames = names;
        }

        public static bool IsRegistered(string name)
        {
            return _moduleRegistrations.ContainsKey(name);
        }

        public static UILayerType GetUILayer(string name)
        {
            return _moduleRegistrations[name].Layer;
        }

        internal static IEnumerable<IUIModule> EnumerateModules()
        {
            foreach (IUIModule module in _activatedModuleList)
                yield return module;

            foreach (IUIModule module in _sceneUIModuleDict.Values)
                yield return module;

            foreach (IUIModule module in _freeUIModuleDict.Values)
                yield return module;
        }

        public static void OpenMainHud(MainHudHideFlag flag = MainHudHideFlag.CommonUIModule)
        {
            int hudHideFlag = _hudHideFlag & ~(int)flag;
            if (hudHideFlag == _hudHideFlag)
                return;

            _hudHideFlag = hudHideFlag;
            if (_hudHideFlag == 0)
            {
                foreach (string name in _hudNames)
                    OpenSceneUIModule(name, false);
            }
        }

        public static void CloseMainHud(MainHudHideFlag flag = MainHudHideFlag.CommonUIModule)
        {
            int hudHideFlag = _hudHideFlag | (int)flag;
            if (hudHideFlag == _hudHideFlag)
                return;

            _hudHideFlag = hudHideFlag;
            if (_hudHideFlag != 0)
            {
                foreach (string name in _hudNames)
                    CloseSceneUIModule(name);
            }
        }

        private static void DisposeModuleDictionary(Dictionary<string, IUIModule> modules)
        {
            if (modules == null)
                return;

            foreach (KeyValuePair<string, IUIModule> pair in modules)
                DisposeModule(pair.Key, pair.Value);

            modules.Clear();
        }

        private static void DisposeModule(string moduleName, IUIModule module)
        {
            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIModuleManager.Dispose failed. Module={moduleName}, Error={exception}", Channel.UI);
            }
        }

        private static void ApplyMainHudAfterStackChange(string closingModuleName, bool closingModuleHideMainHud)
        {
            MainHudStackState state = ResolveMainHudAfterStackPop(closingModuleName, closingModuleHideMainHud);
            if (state.NeedShowMainHud)
                OpenMainHud();
            else if (state.NeedHideMainHud)
                CloseMainHud();
        }

        private static MainHudStackState ResolveMainHudAfterStackPop(string closingModuleName, bool closingModuleHideMainHud)
        {
            bool needShowMainHud = closingModuleHideMainHud;
            bool restoredOpenCover = TryRestoreOpenCoverVisible(closingModuleName);

            IUIModule nextModule = GetValidStackTopModule();
            if (nextModule == null)
                return new MainHudStackState(true, false);

            if (!restoredOpenCover)
                EnsureStackTopShown(nextModule);

            bool needHideMainHud = nextModule.HideMainHud;
            needShowMainHud = needShowMainHud && !needHideMainHud;
            return new MainHudStackState(needShowMainHud, needHideMainHud);
        }

        /// <summary>Open 会先隐藏栈内界面；记下当时仍 IsShow 的模块，关闭该界面时恢复。</summary>
        private static void RememberOpenCoverVisible(string openingModuleName)
        {
            _openCoverVisibleScratch.Clear();
            foreach (IUIModule module in _activatedModuleList)
            {
                if (module != null && !module.IsDestroy && module.IsShow)
                    _openCoverVisibleScratch.Add(module.Name);
            }

            if (string.IsNullOrEmpty(openingModuleName) || _openCoverVisibleScratch.Count == 0)
                return;

            if (!_openCoverVisibleByModule.TryGetValue(openingModuleName, out List<string> stored))
            {
                stored = new List<string>(_openCoverVisibleScratch.Count);
                _openCoverVisibleByModule[openingModuleName] = stored;
            }
            else
            {
                stored.Clear();
            }

            stored.AddRange(_openCoverVisibleScratch);
        }

        private static bool TryRestoreOpenCoverVisible(string closingModuleName)
        {
            if (string.IsNullOrEmpty(closingModuleName)
                || !_openCoverVisibleByModule.Remove(closingModuleName, out List<string> names))
            {
                return false;
            }

            foreach (string name in names)
            {
                if (!_activatedModuleNames.Contains(name))
                    continue;

                if (!_moduleDict.TryGetValue(name, out IUIModule module) || module == null || module.IsDestroy)
                    continue;

                if (!module.IsShow)
                    module.Show();
            }

            return true;
        }

        private static IUIModule GetValidStackTopModule()
        {
            while (_activatedModuleList.Count > 0)
            {
                int index = _activatedModuleList.Count - 1;
                IUIModule nextModule = _activatedModuleList[index];
                if (nextModule == null || nextModule.IsDestroy)
                {
                    RemoveActivatedModuleAt(index);
                    continue;
                }

                return nextModule;
            }

            return null;
        }

        private static void EnsureStackTopShown(IUIModule module)
        {
            if (!module.IsShow)
                module.Show();
        }

        private static void ClearActivatedModules()
        {
            _activatedModuleList.Clear();
            _activatedModuleNames.Clear();
        }

        private static void AddActivatedModule(IUIModule module)
        {
            _activatedModuleList.Add(module);
            _activatedModuleNames.Add(module.Name);
        }

        private static bool RemoveActivatedModule(IUIModule module)
        {
            if (!_activatedModuleList.Remove(module))
                return false;

            _activatedModuleNames.Remove(module.Name);
            return true;
        }

        private static void RemoveActivatedModuleAt(int index)
        {
            IUIModule module = _activatedModuleList[index];
            _activatedModuleList.RemoveAt(index);
            if (module != null)
                _activatedModuleNames.Remove(module.Name);
        }
    }
}
