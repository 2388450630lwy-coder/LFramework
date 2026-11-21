using System;
using Game.Logger;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        /// <summary>
        /// 打开场景界面（无栈规则，可同时存在多个）。
        /// </summary>
        public static void OpenSceneUIModule(string name, bool isCloseToPool = true)
        {
            OpenSceneUIModule(name, isCloseToPool, static module => module.Show());
        }

        public static void OpenSceneUIModule<TData>(string name, TData data, bool isCloseToPool = true)
        {
            OpenSceneUIModule(name, isCloseToPool, module => module.Show(data));
        }

        public static IUIModule CreateSceneUIModule(string name)
        {
            if (!TryGetOrCreateSceneUIModule(name, out IUIModule appModule, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIModuleManager.CreateSceneUIModule failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            appModule.InitSceneUI();
            appModule.DoLoad();
            appModule.SetParent(UILayers.Instance.GetLayer(registration.Layer), registration.HideMainHud);
            appModule.SetAutoDestroyTime(-1f);
            return appModule;
        }

        public static void CloseSceneUIModule(string name)
        {
            if (_sceneUIModuleDict.TryGetValue(name, out IUIModule appModule))
                appModule.HideImmediately();
        }

        public static void CloseAllSceneUI()
        {
            foreach (IUIModule module in _sceneUIModuleDict.Values)
                module.Hide();
        }

        public static IUIModule GetSceneUIModule(string name)
        {
            _sceneUIModuleDict.TryGetValue(name, out IUIModule appModule);
            return appModule;
        }

        public static T GetSceneUIModule<T>() where T : class, IUIModule
        {
            if (!_moduleTypeNameDict.TryGetValue(typeof(T), out string moduleName))
                return null;

            _sceneUIModuleDict.TryGetValue(moduleName, out IUIModule appModule);
            return appModule as T;
        }

        public static bool TryGetSceneUIModule<T>(out T uiModule) where T : class, IUIModule
        {
            uiModule = null;
            if (_moduleTypeNameDict.TryGetValue(typeof(T), out string moduleName)
                && _sceneUIModuleDict.TryGetValue(moduleName, out IUIModule appModule))
            {
                uiModule = appModule as T;
                return true;
            }

            return false;
        }

        public static bool IsSceneUIModule(string name)
        {
            return _sceneUIModuleDict.ContainsKey(name);
        }

        public static bool IsOpenSceneUIModule(string name)
        {
            return _sceneUIModuleDict.TryGetValue(name, out IUIModule appModule) && appModule.IsShow;
        }

        private static void OpenSceneUIModule(string name, bool isCloseToPool, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryGetOrCreateSceneUIModule(name, out IUIModule appModule, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIModuleManager.OpenSceneUIModule failed, module not registered. Key={name}", Channel.UI);
                return;
            }

            if (!appModule.CanShow)
                return;

            appModule.InitSceneUI();
            appModule.SetParent(UILayers.Instance.GetLayer(registration.Layer), registration.HideMainHud);
            appModule.SetAutoDestroyTime(isCloseToPool ? DefaultAutoDestroyTime : -1f);
            show(appModule);
            TryRemoveFromPool(appModule.Name);
        }

        private static bool TryGetOrCreateSceneUIModule(string name, out IUIModule appModule, out ModuleRegistration registration)
        {
            appModule = null;
            if (!_moduleRegistrations.TryGetValue(name, out registration))
                return false;

            if (_sceneUIModuleDict.TryGetValue(name, out appModule) && appModule != null && !appModule.IsDestroy)
                return true;

            appModule = Activator.CreateInstance(registration.ModuleType, name) as IUIModule;
            _sceneUIModuleDict[name] = appModule;
            return true;
        }
    }
}
