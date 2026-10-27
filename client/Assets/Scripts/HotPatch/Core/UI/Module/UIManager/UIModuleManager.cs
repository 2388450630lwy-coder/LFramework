using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        public const float DefaultAutoDestroyTime = 3f;
#else
        public const float DefaultAutoDestroyTime = 5f;
#endif

        private static Dictionary<string, Type> _moduleTypeDict;
        private static Dictionary<string, bool> _moduleHideMainHudDict;
        private static Dictionary<string, UILayerType> _moduleLayerDict;
        private static Dictionary<Type, string> _moduleTypeNameDict;
        private static Dictionary<string, IUIModule> _moduleDict;
        private static Dictionary<string, IUIModule> _sceneUIModuleDict;
        private static Dictionary<string, IUIModule> _freeUIModuleDict;
        private static List<IUIModule> _activatedModuleList;
        private static HashSet<string> _activatedModuleNames;
        private static string[] _hudNames;
        private static int _hudHideFlag;
        private static readonly Dictionary<string, UIModulePoolItem> _uiModulePoolItems = new();

        public static event Action CloseAllEvent;

        public static IReadOnlyList<IUIModule> ActivatedModuleList => _activatedModuleList;

#if UNITY_EDITOR
        public static Dictionary<string, UIModulePoolItem> PoolItems => _uiModulePoolItems;
#endif

        public static void Setup()
        {
            _moduleTypeDict = new Dictionary<string, Type>();
            _moduleHideMainHudDict = new Dictionary<string, bool>();
            _moduleLayerDict = new Dictionary<string, UILayerType>();
            _moduleTypeNameDict = new Dictionary<Type, string>();
            _sceneUIModuleDict = new Dictionary<string, IUIModule>();
            _moduleDict = new Dictionary<string, IUIModule>();
            _freeUIModuleDict = new Dictionary<string, IUIModule>();
            _activatedModuleList = new List<IUIModule>();
            _activatedModuleNames = new HashSet<string>();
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

            ClearActivatedModules();
            _hudHideFlag = 0;
            UnregisterFrameworkEventHandlers();
            SuppressedHideCallbacks.Clear();
        }

        private static void DisposeModuleDictionary(Dictionary<string, IUIModule> modules)
        {
            foreach (KeyValuePair<string, IUIModule> pair in modules)
            {
                try
                {
                    pair.Value.Dispose();
                }
                catch (Exception e)
                {
                    GameLogger.LogError($"UIModuleManager.Dispose failed. Module={pair.Key}, Error={e}", Channel.UI);
                }
            }

            modules.Clear();
        }

        public static void RegisterModule(string name, Type moduleType, bool hideMainHud = false, UILayerType layer = UILayerType.Middle)
        {
            if (_moduleTypeDict.ContainsKey(name))
            {
                GameLogger.LogWarning($"UIModuleManager.RegisterModule duplicate key, ignored. Key={name}", Channel.UI);
                return;
            }

            _moduleTypeDict.Add(name, moduleType);
            _moduleTypeNameDict.Add(moduleType, name);
            _moduleHideMainHudDict.Add(name, hideMainHud);
            _moduleLayerDict.Add(name, layer);
        }

        public static void SetMainHudModuleKeys(params string[] names)
        {
            _hudNames = names;
        }

        public static bool IsRegistered(string name)
        {
            return _moduleTypeDict.ContainsKey(name);
        }

        public static UILayerType GetUILayer(string name)
        {
            return _moduleLayerDict[name];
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
                    OpenSceneUIModule(name, null, false);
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

        private static void ApplyMainHudAfterStackChange(bool closingModuleHideMainHud)
        {
            MainHudStackState state = ResolveMainHudAfterStackPop(closingModuleHideMainHud);
            if (state.NeedShowMainHud)
                OpenMainHud();
            else if (state.NeedHideMainHud)
                CloseMainHud();
        }

        private static MainHudStackState ResolveMainHudAfterStackPop(bool closingModuleHideMainHud)
        {
            bool needShowMainHud = closingModuleHideMainHud;
            IUIModule nextModule = GetValidStackTopModule();
            if (nextModule == null)
                return new MainHudStackState(true, false);

            EnsureStackTopShown(nextModule);
            bool needHideMainHud = nextModule.HideMainHud;
            needShowMainHud = needShowMainHud && !needHideMainHud;
            return new MainHudStackState(needShowMainHud, needHideMainHud);
        }

        private static IUIModule GetValidStackTopModule()
        {
            while (_activatedModuleList.Count > 0)
            {
                int index = _activatedModuleList.Count - 1;
                IUIModule nextModule = _activatedModuleList[index];
                if (nextModule == null || nextModule.IsDestroy)
                {
                    try
                    {
                        RemoveActivatedModuleAt(index);
                    }
                    catch (Exception e)
                    {
                        GameLogger.LogError($"UIModuleManager.GetValidStackTopModule failed. Error={e}", Channel.UI);
                        return null;
                    }

                    continue;
                }

                return nextModule;
            }

            return null;
        }

        private static void EnsureStackTopShown(IUIModule module)
        {
            if (module.IsShow)
                return;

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
