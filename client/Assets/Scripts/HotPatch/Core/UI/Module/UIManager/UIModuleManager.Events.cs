using System.Collections.Generic;
using Game.Core;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        private static readonly object FrameworkEventOwner = typeof(UIModuleManager);
        private static readonly HashSet<string> SuppressedHideCallbacks = new();

        private static bool _frameworkHandlersRegistered;

        private static void RegisterFrameworkEventHandlers()
        {
            if (_frameworkHandlersRegistered)
                return;

            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.RegisterEvent<UIModuleHideEvent>(FrameworkEventOwner, OnUIModuleHideRouted);
            eventManager.RegisterEvent<UIModuleDestroyEvent>(FrameworkEventOwner, OnUIModuleDestroyRouted);
            _frameworkHandlersRegistered = true;
        }

        private static void UnregisterFrameworkEventHandlers()
        {
            if (!_frameworkHandlersRegistered)
                return;

            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.UnregisterEvent(FrameworkEventOwner);

            _frameworkHandlersRegistered = false;
        }

        private static void SuppressHideCallback(string moduleKey)
        {
            if (!string.IsNullOrEmpty(moduleKey))
                SuppressedHideCallbacks.Add(moduleKey);
        }

        private static void UnsuppressHideCallback(string moduleKey)
        {
            if (!string.IsNullOrEmpty(moduleKey))
                SuppressedHideCallbacks.Remove(moduleKey);
        }

        private static void OnUIModuleHideRouted(UIModuleHideEvent evt)
        {
            if (SuppressedHideCallbacks.Contains(evt.ModuleKey))
                return;

            if (_moduleDict.ContainsKey(evt.ModuleKey))
                HandleStackModuleHide(evt);
            else if (_sceneUIModuleDict.ContainsKey(evt.ModuleKey))
                HandleSceneModuleHide(evt);
            else if (_freeUIModuleDict.ContainsKey(evt.ModuleKey))
                HandleFreeModuleHide(evt);
        }

        private static void HandleStackModuleHide(UIModuleHideEvent evt)
        {
            if (!_moduleDict.TryGetValue(evt.ModuleKey, out IUIModule hideModule))
                return;

            bool closingHideMainHud = hideModule.HideMainHud;
            RemoveActivatedModule(hideModule);
            TryAddToPool(hideModule);
            ApplyMainHudAfterStackChange(closingHideMainHud);
        }

        private static void HandleSceneModuleHide(UIModuleHideEvent evt)
        {
            if (!_sceneUIModuleDict.TryGetValue(evt.ModuleKey, out IUIModule hideModule))
                return;

            TryAddToPool(hideModule);
        }

        private static void HandleFreeModuleHide(UIModuleHideEvent evt)
        {
            if (!_freeUIModuleDict.TryGetValue(evt.ModuleKey, out IUIModule hideModule))
                return;

            TryAddToPool(hideModule);
        }

        private static void OnUIModuleDestroyRouted(UIModuleDestroyEvent evt)
        {
            string moduleKey = evt.ModuleKey;
            if (_moduleDict.Remove(moduleKey, out IUIModule stackModule))
            {
                if (!stackModule.IsDestroy)
                    stackModule.Dispose();
                return;
            }

            if (_freeUIModuleDict.Remove(moduleKey, out IUIModule freeModule))
            {
                if (!freeModule.IsDestroy)
                    freeModule.Dispose();
            }
        }
    }
}
