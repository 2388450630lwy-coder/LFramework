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
        private readonly Dictionary<string, UIRoute> _routes = new();

        private UniTask<IUIModule> NavigateAsync<TData>(string guiName, TData data, UINavigationMode? mode, long? returnEntryId)
        {
            return NavigateAsync(guiName, mode, returnEntryId, typeof(IShowHandler<TData>),
                module => ((IShowHandler<TData>)module).OnShowData(data));
        }

        private async UniTask<IUIModule> NavigateAsync(string guiName, UINavigationMode? mode, long? returnEntryId,
            Type showHandlerType, Action<IUIModule> applyArgs)
        {
            bool isPopToEntry = mode == UINavigationMode.PopTo && returnEntryId.HasValue;
            UIRoute route = null;
            
            if (mode != UINavigationMode.Pop && !isPopToEntry && !TryGetRoute(guiName, showHandlerType, out route))
                return null;

            UINavigationMode effectiveMode = mode ?? route.NavigationMode;
            return effectiveMode switch
            {
                UINavigationMode.Pop => await PopAsync() ? CurrentNavigationEntry?.Module : null,
                UINavigationMode.PopTo => await PopToRouteAsync(guiName, returnEntryId, applyArgs),
                UINavigationMode.Free => await OpenFreeAsync(new UINavigationEntry(++_lastEntryId, route, returnEntryId, applyArgs)),
                _ => await OpenNavigationAsync(new UINavigationEntry(++_lastEntryId, route, returnEntryId, applyArgs), effectiveMode),
            };
        }

        private bool TryGetRoute(string guiName, Type showHandlerType, out UIRoute route)
        {
            route = null;
            if (string.IsNullOrEmpty(guiName) || !_routes.TryGetValue(guiName, out route))
            {
                GameLogger.LogWarning($"UIManager route is unavailable. Route={guiName}", Channel.UI);
                return false;
            }

            if (showHandlerType != null && !showHandlerType.IsAssignableFrom(route.ModuleType))
            {
                GameLogger.LogWarning($"UIManager invalid args. Route={guiName}, Handler={showHandlerType}", Channel.UI);
                return false;
            }

            return true;
        }
    }
}
