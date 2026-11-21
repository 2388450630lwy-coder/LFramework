using System;
using Game.Logger;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        /// <summary>
        /// 打开栈界面：会先 CloseAll 隐藏当前栈内模块；isClearActivates 为 true 时清空栈并回收进池。
        /// </summary>
        public static IUIModule Open(string name, bool isClearActivates = false)
        {
            return Open(name, isClearActivates, static module => module.Show());
        }

        public static IUIModule Open<TData>(string name, TData data, bool isClearActivates = false)
        {
            return Open(name, isClearActivates, module => module.Show(data));
        }

        /// <summary>
        /// 在当前栈顶之上打开界面，不关闭当前已显示界面。
        /// </summary>
        public static IUIModule OpenAbove(string name, UILayerType? uiLayerType = null)
        {
            return OpenAbove(name, uiLayerType, static module => module.Show());
        }

        public static IUIModule OpenAbove<TData>(string name, TData data, UILayerType? uiLayerType = null)
        {
            return OpenAbove(name, uiLayerType, module => module.Show(data));
        }

        public static bool IsOpen(string name)
        {
            return _moduleDict.TryGetValue(name, out IUIModule appModule) && appModule.IsShow;
        }

        public static void Close(string moduleName)
        {
            if (!_moduleDict.TryGetValue(moduleName, out IUIModule moduleToClose))
            {
                GameLogger.LogWarning($"UIModuleManager.Close failed, module not open. Key={moduleName}", Channel.UI);
                return;
            }

            if (!RemoveActivatedModule(moduleToClose) || moduleToClose.IsDestroy)
                return;

            SuppressHideCallback(moduleName);
            try
            {
                moduleToClose.Hide();
                TryAddToPool(moduleToClose);
                ApplyMainHudAfterStackChange(moduleName, moduleToClose.HideMainHud);
            }
            finally
            {
                UnsuppressHideCallback(moduleName);
            }
        }

        public static void CloseAll(bool isClearActivates = true, bool isRecycle = true)
        {
            foreach (IUIModule module in _activatedModuleList)
                SuppressHideCallback(module.Name);

            try
            {
                foreach (IUIModule module in _activatedModuleList)
                {
                    try
                    {
                        module.HideImmediately();
                    }
                    catch (Exception exception)
                    {
                        GameLogger.LogError(
                            $"UIModuleManager.CloseAll HideImmediately failed. Key={module.Name}, Error={exception}", Channel.UI);
                    }

                    if (isRecycle)
                        TryAddToPool(module);
                }

                if (isClearActivates)
                {
                    ClearActivatedModules();
                    _openCoverVisibleByModule?.Clear();
                    CloseAllEvent?.Invoke();
                    OpenMainHud();
                }
            }
            finally
            {
                foreach (IUIModule module in _activatedModuleList)
                    UnsuppressHideCallback(module.Name);

                if (isClearActivates)
                    _suppressedHideCallbacks.Clear();
            }
        }

        public static void ClearAll()
        {
            foreach (IUIModule module in _activatedModuleList)
                SuppressHideCallback(module.Name);

            try
            {
                foreach (IUIModule module in _activatedModuleList)
                {
                    module.UnregisterAllEvents();
                    module.HideImmediately();
                    TryAddToPool(module);
                }

                ClearActivatedModules();
            }
            finally
            {
                _suppressedHideCallbacks.Clear();
            }
        }

        private static IUIModule Open(string name, bool isClearActivates, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryCreateStackModule(name, out IUIModule appModule, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIModuleManager.Open failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            bool wasActivated = RemoveActivatedModule(appModule);
            RememberOpenCoverVisible(appModule.Name);
            CloseAll(isClearActivates, isClearActivates);

            if (registration.HideMainHud)
                CloseMainHud();
            else
                OpenMainHud();

            if (!wasActivated)
            {
                appModule.SetParent(UILayers.Instance.GetLayer(registration.Layer), registration.HideMainHud);
                appModule.DoLoad();
            }

            AddActivatedModule(appModule);
            TryRemoveFromPool(appModule.Name);
            show(appModule);
            return appModule;
        }

        private static IUIModule OpenAbove(string name, UILayerType? uiLayerType, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryCreateStackModule(name, out IUIModule appModule, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIModuleManager.OpenAbove failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            if (registration.HideMainHud)
                CloseMainHud();

            appModule.SetParent(UILayers.Instance.GetLayer(uiLayerType ?? registration.Layer), registration.HideMainHud);
            appModule.DoLoad();

            RemoveActivatedModule(appModule);
            AddActivatedModule(appModule);
            TryRemoveFromPool(appModule.Name);
            show(appModule);
            return appModule;
        }

        private static bool TryCreateStackModule(string name, out IUIModule appModule, out ModuleRegistration registration)
        {
            appModule = null;
            if (!_moduleRegistrations.TryGetValue(name, out registration))
                return false;

            if (_moduleDict.TryGetValue(name, out appModule) && appModule != null && !appModule.IsDestroy)
                return true;

            appModule = Activator.CreateInstance(registration.ModuleType, name) as IUIModule;
            _moduleDict[name] = appModule;
            return true;
        }
    }
}
