using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        /// <summary>
        /// 打开自由浮层（无栈规则，可同时存在多个）。
        /// </summary>
        public static IUIModule OpenFreeUIModule(string name, UILayerType enumValue = UILayerType.Popup)
        {
            return OpenFreeUIModule(name, enumValue, static module => module.Show());
        }

        public static IUIModule OpenFreeUIModule<TData>(string name, TData data, UILayerType enumValue = UILayerType.Popup)
        {
            return OpenFreeUIModule(name, enumValue, module => module.Show(data));
        }

        private static IUIModule OpenFreeUIModule(string name, UILayerType enumValue, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryGetOrCreateFreeUIModule(name, out IUIModule appModule))
            {
                GameLogger.LogError($"UIModuleManager.OpenFreeUIModule failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            appModule.SetParent(UILayers.Instance.GetLayer(enumValue), _moduleHideMainHudDict[name]);
            show(appModule);
            TryRemoveFromPool(name);
            return appModule;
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
            if (_freeUIModuleDict.TryGetValue(name, out IUIModule appModule))
                return appModule.IsShow;

            return false;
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

        private static bool TryGetOrCreateFreeUIModule(string name, out IUIModule appModule)
        {
            if (_freeUIModuleDict.TryGetValue(name, out appModule))
                return true;

            if (!_moduleTypeDict.TryGetValue(name, out Type moduleType))
            {
                appModule = null;
                return false;
            }

            appModule = Activator.CreateInstance(moduleType, name) as IUIModule;
            _freeUIModuleDict.Add(name, appModule);
            return true;
        }
    }
}
