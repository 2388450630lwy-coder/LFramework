using System.Collections.Generic;
using Game.Core;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        private static readonly object _frameworkEventOwner = typeof(UIModuleManager);
        private static readonly HashSet<string> _suppressedHideCallbacks = new();

        private static bool _frameworkHandlersRegistered;

        private static void RegisterFrameworkEventHandlers()
        {
            if (_frameworkHandlersRegistered || EventManager.Instance == null)
                return;

            EventManager.Instance.RegisterEvent<UIModuleHideEvent>(_frameworkEventOwner, OnUIModuleHideRouted);
            _frameworkHandlersRegistered = true;
        }

        private static void UnregisterFrameworkEventHandlers()
        {
            if (!_frameworkHandlersRegistered)
                return;

            EventManager.Instance?.UnregisterEvent(_frameworkEventOwner);
            _frameworkHandlersRegistered = false;
        }

        private static void SuppressHideCallback(string moduleKey)
        {
            if (!string.IsNullOrEmpty(moduleKey))
                _suppressedHideCallbacks.Add(moduleKey);
        }

        private static void UnsuppressHideCallback(string moduleKey)
        {
            if (!string.IsNullOrEmpty(moduleKey))
                _suppressedHideCallbacks.Remove(moduleKey);
        }

        private static void OnUIModuleHideRouted(UIModuleHideEvent evt)
        {
            if (_suppressedHideCallbacks.Contains(evt.ModuleKey))
                return;

            if (_moduleDict.TryGetValue(evt.ModuleKey, out IUIModule stackModule))
            {
                bool closingHideMainHud = stackModule.HideMainHud;
                RemoveActivatedModule(stackModule);
                TryAddToPool(stackModule);
                ApplyMainHudAfterStackChange(evt.ModuleKey, closingHideMainHud);
            }
            else if (_sceneUIModuleDict.TryGetValue(evt.ModuleKey, out IUIModule sceneModule))
            {
                TryAddToPool(sceneModule);
            }
            else if (_freeUIModuleDict.TryGetValue(evt.ModuleKey, out IUIModule freeModule))
            {
                TryAddToPool(freeModule);
            }
        }
    }
}
