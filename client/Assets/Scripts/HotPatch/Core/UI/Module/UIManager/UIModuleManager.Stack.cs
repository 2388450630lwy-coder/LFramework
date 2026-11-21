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

        private static IUIModule Open(string name, bool isClearActivates, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryCreateStackModule(name, out IUIModule appModule))
            {
                GameLogger.LogError($"UIModuleManager.Open failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            if (RemoveActivatedModule(appModule))
            {
                RememberOpenCoverVisible(appModule.Name);
                CloseAll(isClearActivates, isClearActivates);
                if (_moduleHideMainHudDict[name])
                    CloseMainHud();
                else
                    OpenMainHud();

                AddActivatedModule(appModule);
                TryRemoveFromPool(appModule.Name);
                show(appModule);
                return appModule;
            }

            RememberOpenCoverVisible(appModule.Name);
            CloseAll(isClearActivates, isClearActivates);

            bool hideMainHud = _moduleHideMainHudDict[name];
            if (hideMainHud)
                CloseMainHud();
            else
                OpenMainHud();

            appModule.SetParent(UILayers.Instance.GetLayer(_moduleLayerDict[name]), hideMainHud);
            appModule.DoLoad();
            AddActivatedModule(appModule);
            TryRemoveFromPool(appModule.Name);
            show(appModule);

            return appModule;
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

        private static IUIModule OpenAbove(string name, UILayerType? uiLayerType, Action<IUIModule> show)
        {
            RegisterFrameworkEventHandlers();
            if (!TryCreateStackModule(name, out IUIModule appModule))
            {
                GameLogger.LogError($"UIModuleManager.OpenAbove failed, module not registered. Key={name}", Channel.UI);
                return null;
            }

            bool hideMainHud = _moduleHideMainHudDict[name];
            if (hideMainHud)
                CloseMainHud();

            appModule.SetParent(UILayers.Instance.GetLayer(uiLayerType ?? _moduleLayerDict[name]), hideMainHud);
            appModule.DoLoad();

            RemoveActivatedModule(appModule);
            AddActivatedModule(appModule);
            TryRemoveFromPool(appModule.Name);
            show(appModule);
            return appModule;
        }

        public static bool IsOpen(string name)
        {
            if (_moduleDict.TryGetValue(name, out IUIModule appModule))
                return appModule.IsShow;

            return false;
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
                    catch (Exception ex)
                    {
                        GameLogger.LogError(
                            $"UIModuleManager.CloseAll HideImmediately failed. Key={module.Name}, Error={ex}",
                            Channel.UI);
                    }

                    if (isRecycle)
                        TryAddToPool(module);
                }

                if (isClearActivates)
                {
                    ClearActivatedModules();
                    _openCoverVisibleByModule?.Clear();
                    CloseAllEvent?.Invoke();
                    OpenMainHud(MainHudHideFlag.CommonUIModule);
                }
            }
            finally
            {
                foreach (IUIModule module in _activatedModuleList)
                    UnsuppressHideCallback(module.Name);

                if (isClearActivates)
                    SuppressedHideCallbacks.Clear();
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
                SuppressedHideCallbacks.Clear();
            }
        }

        private static bool TryCreateStackModule(string name, out IUIModule appModule)
        {
            appModule = null;
            if (_moduleDict.TryGetValue(name, out appModule) && appModule != null && !appModule.IsDestroy)
                return true;

            if (!_moduleTypeDict.TryGetValue(name, out Type moduleType))
                return false;

            appModule = new UIModuleProxy(Activator.CreateInstance(moduleType, name) as IUIModule);
            _moduleDict[name] = appModule;
            return true;
        }
    }
}
