using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIRouter
    {
        private readonly Dictionary<string, UIRoute> _routes = new();
        private readonly UIPresentationCoordinator _presentation = new();
        private readonly UINavigation _navigation;
        private readonly UIFree _free;

        private long _lastEntryId;
        private bool _isReleased;

        internal UIRouter()
        {
            _navigation = new UINavigation(RefreshPresentation, OnNavigationChanged);
            _free = new UIFree(OnFreeChanged);
        }

        internal void Release()
        {
            _isReleased = true;
            _presentation.Release();
            _routes.Clear();
        }

        internal void Register(UIRoute route)
        {
            if (!_routes.TryAdd(route.GUIName, route))
                GameLogger.LogWarning($"UIRouter.Register duplicate route. Route={route.GUIName}", Channel.UI);
        }

        internal UniTask<IUIModule> NavigateAsync(string guiName, UINavigationMode? mode, long? returnEntryId)
        {
            return NavigateCoreAsync(guiName, mode, returnEntryId, null, null);
        }

        internal UniTask<IUIModule> NavigateAsync<TData>(string guiName, TData data, UINavigationMode? mode,
            long? returnEntryId)
        {
            return NavigateCoreAsync(guiName, mode, returnEntryId, typeof(IShowHandler<TData>), BindArgs(data));
        }

        internal UniTask<bool> BackAsync()
        {
            if (_presentation.BlockingFree != null)
                return UniTask.FromResult(false);

            return _navigation.BackAsync(() => _presentation.BlockingFree != null);
        }

        internal async UniTask<bool> CloseAsync(string guiName, bool shouldPlayExitAnim)
        {
            if (await _navigation.CloseByRouteAsync(guiName, shouldPlayExitAnim))
                return true;

            return await _free.CloseByRouteAsync(guiName, shouldPlayExitAnim);
        }

        internal UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim)
        {
            UINavigationEntry entry = _navigation.Find(module);
            if (entry != null)
                return _navigation.CloseEntryAsync(entry, shouldPlayExitAnim);

            UINavigationEntry freeEntry = _free.Find(module);
            return _free.CloseEntryAsync(freeEntry, shouldPlayExitAnim);
        }

        internal async UniTask<bool> CloseAllAsync(bool shouldIncludeFree)
        {
            bool hasClosedNavigation = await _navigation.CloseAllAsync();
            if (!shouldIncludeFree)
                return hasClosedNavigation;

            bool hasClosedFree = await _free.CloseAllAsync();
            return hasClosedNavigation || hasClosedFree;
        }

        internal async UniTask<bool> CloseAllAsync(string guiName)
        {
            bool hasClosedNavigation = await _navigation.CloseAllByRouteAsync(guiName);
            bool hasClosedFree = await _free.CloseAllByRouteAsync(guiName);
            return hasClosedNavigation || hasClosedFree;
        }

        internal Action CreateCloseCallback(IUIModule module)
        {
            UINavigationEntry entry = _navigation.Find(module);
            if (entry != null)
            {
                return () => _navigation.CloseEntryAsync(entry, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIRouter.CreateCloseCallback failed. Route={entry.Route.GUIName}: {exception}",
                        Channel.UI));
            }

            UINavigationEntry freeEntry = _free.Find(module);
            if (freeEntry != null)
            {
                return () => _free.CloseEntryAsync(freeEntry, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIRouter.CreateCloseCallback failed. Route={freeEntry.Route.GUIName}: {exception}",
                        Channel.UI));
            }

            return null;
        }

        internal bool IsShowing(string guiName)
        {
            return _navigation.IsShowing(guiName) || _free.IsShowing(guiName);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            foreach (UINavigationEntry entry in _navigation.Entries)
            {
                if (entry.Module.IsShown)
                    yield return entry.Module;
            }

            foreach (UINavigationEntry entry in _free.Visible)
                yield return entry.Module;
        }

        private async UniTask<IUIModule> NavigateCoreAsync(string guiName, UINavigationMode? mode,
            long? returnEntryId, Type showHandlerType, Action<IUIModule> applyArgs)
        {
            bool isPopToEntry = mode == UINavigationMode.PopTo && returnEntryId.HasValue;
            UIRoute route = null;
            if (mode != UINavigationMode.Pop && !isPopToEntry && !TryGetRoute(guiName, showHandlerType, out route))
                return null;

            UINavigationMode effectiveMode = mode ?? route.NavigationMode;
            switch (effectiveMode)
            {
                case UINavigationMode.Pop:
                    return await BackAsync() ? _navigation.Current?.Module : null;
                case UINavigationMode.PopTo:
                    return await _navigation.PopToRouteAsync(guiName, returnEntryId, applyArgs);
                case UINavigationMode.Free:
                    return await _free.OpenAsync(CreateEntry(route, returnEntryId, applyArgs));
                default:
                    return await _navigation.OpenAsync(CreateEntry(route, returnEntryId, applyArgs), effectiveMode);
            }
        }

        private bool TryGetRoute(string guiName, Type showHandlerType, out UIRoute route)
        {
            route = null;
            if (string.IsNullOrEmpty(guiName) || !_routes.TryGetValue(guiName, out route))
            {
                GameLogger.LogWarning($"UIRouter route is unavailable. Route={guiName}", Channel.UI);
                return false;
            }

            if (showHandlerType != null && !showHandlerType.IsAssignableFrom(route.ModuleType))
            {
                GameLogger.LogWarning($"UIRouter invalid args. Route={guiName}, Handler={showHandlerType}", Channel.UI);
                return false;
            }

            return true;
        }

        private UINavigationEntry CreateEntry(UIRoute route, long? returnEntryId, Action<IUIModule> applyArgs)
        {
            return new UINavigationEntry(++_lastEntryId, route, returnEntryId, applyArgs);
        }

        private static Action<IUIModule> BindArgs<TData>(TData data)
        {
            return module => ((IShowHandler<TData>)module).OnShowData(data);
        }

        private void RefreshPresentation(List<UINavigationEntry> navigationEntries)
        {
            _presentation.Refresh(navigationEntries, _free.Visible);
        }

        private void OnFreeChanged(UINavigationEntry entry, bool isShown)
        {
            if (_isReleased)
                return;

            RefreshPresentation(_navigation.Entries);
            if (!_isReleased)
                BroadcastVisibility(EventManager.Instance, entry, isShown);
        }

        private void OnNavigationChanged(List<UINavigationEntry> shown, List<UINavigationEntry> hidden)
        {
            if (_isReleased)
                return;

            EventManager eventManager = EventManager.Instance;
            foreach (UINavigationEntry entry in hidden)
                BroadcastVisibility(eventManager, entry, isShown: false);

            foreach (UINavigationEntry entry in shown)
                BroadcastVisibility(eventManager, entry, isShown: true);
        }

        private static void BroadcastVisibility(EventManager eventManager, UINavigationEntry entry, bool isShown)
        {
            if (eventManager == null)
                return;

            if (isShown)
                eventManager.BroadcastEvent(new UIModuleShownEvent(entry.Route.GUIName));
            else
                eventManager.BroadcastEvent(new UIModuleHiddenEvent(entry.Route.GUIName));
        }
    }
}
