using System;
using Game.Logger;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        /// <summary>
        /// 打开自由浮层（无栈规则，可同时存在多个）。
        /// </summary>
        public static IUIModule OpenFreeUIModule(string name, UILayerType layerType = UILayerType.Popup)
        {
            return OpenFreeUIModule(name, layerType, static module => module.Show());
        }

        public static IUIModule OpenFreeUIModule<TData>(string name, TData data, UILayerType layerType = UILayerType.Popup)
        {
            return OpenFreeUIModule(name, layerType, module => module.Show(data));
        }

        public static void CloseFreeUIModule(string name)
        {
            if (!_freeUIModuleDict.TryGetValue(name, out IUIModule appModule))
                return;

            SuppressHideCallback(name);
            try
            {
                appModule.Hide();
                TryAddToPool(appModule);
            }
            finally
            {
                UnsuppressHideCallback(name);
            }
        }

        public static bool IsOpenFreeUIModule(string name)
        {
            return _freeUIModuleDict.TryGetValue(name, out IUIModule appModule) && appModule.IsShow;
        }

        public static bool IsFreeUIModule(string name)
        {
            return _freeUIModuleDict.ContainsKey(name);
        }

        public static T GetFreeUIModule<T>() where T : class, IUIModule
        {
            if (!_moduleTypeNameDict.TryGetValue(typeof(T), out string moduleName))
                return null;

            _freeUIModuleDict.TryGetValue(moduleName, out IUIModule appModule);
            return appModule as T;
        }

        private static IUIModule OpenFreeUIModule(string name, UILayerType layerType, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryGetOrCreateFreeUIModule(name, out IUIModule appModule, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIModuleManager.OpenFreeUIModule failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            appModule.SetParent(UILayers.Instance.GetLayer(layerType), registration.HideMainHud);
            show(appModule);
            TryRemoveFromPool(name);
            return appModule;
        }

        private static bool TryGetOrCreateFreeUIModule(string name, out IUIModule appModule, out ModuleRegistration registration)
        {
            appModule = null;
            if (!_moduleRegistrations.TryGetValue(name, out registration))
                return false;

            if (_freeUIModuleDict.TryGetValue(name, out appModule) && appModule != null && !appModule.IsDestroy)
                return true;

            appModule = Activator.CreateInstance(registration.ModuleType, name) as IUIModule;
            _freeUIModuleDict[name] = appModule;
            return true;
        }
    }
}
