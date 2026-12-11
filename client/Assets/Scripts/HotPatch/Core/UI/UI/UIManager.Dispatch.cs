using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<string, UIModuleRegistration> _registrations = new();

        private UniTask<IUIModule> NavigateAsync<TData>(string guiName, TData data, UINavigationMode? mode, long? returnEntryId)
        {
            return NavigateAsync(guiName, mode, returnEntryId, typeof(IShowHandler<TData>),
                module => ((IShowHandler<TData>)module).OnShowData(data));
        }

        private async UniTask<IUIModule> NavigateAsync(string guiName, UINavigationMode? mode, long? returnEntryId,
            Type showHandlerType, Action<IUIModule> applyArgs)
        {
            bool isPopToEntry = mode == UINavigationMode.PopTo && returnEntryId.HasValue;
            UIModuleRegistration registration = null;
            
            if (mode != UINavigationMode.Pop && !isPopToEntry && !TryGetRegistration(guiName, showHandlerType, out registration))
                return null;

            UINavigationMode effectiveMode = mode ?? registration.NavigationMode;
            return effectiveMode switch
            {
                UINavigationMode.Pop => await PopAsync() ? CurrentNavigationEntry?.Module : null,
                UINavigationMode.PopTo => await PopToAsync(guiName, returnEntryId, applyArgs),
                UINavigationMode.Free => await OpenFreeAsync(new UINavigationEntry(++_lastEntryId, registration, returnEntryId, applyArgs)),
                _ => await OpenNavigationAsync(new UINavigationEntry(++_lastEntryId, registration, returnEntryId, applyArgs), effectiveMode),
            };
        }

        private bool TryGetRegistration(string guiName, Type showHandlerType, out UIModuleRegistration registration)
        {
            registration = null;
            if (string.IsNullOrEmpty(guiName) || !_registrations.TryGetValue(guiName, out registration))
            {
                GameLogger.LogWarning($"UIManager module is not registered. GUIName={guiName}", Channel.UI);
                return false;
            }

            if (showHandlerType != null && !showHandlerType.IsAssignableFrom(registration.ModuleType))
            {
                GameLogger.LogWarning($"UIManager invalid args. GUIName={guiName}, Handler={showHandlerType}", Channel.UI);
                return false;
            }

            return true;
        }
    }
}
