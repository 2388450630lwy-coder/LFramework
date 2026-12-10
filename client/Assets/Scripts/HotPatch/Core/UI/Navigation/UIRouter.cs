using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIRouter
    {
        private readonly Dictionary<string, UIRoute> _routes = new();
        private readonly CancellationTokenSource _lifetime = new();
        private readonly UIPresentationCoordinator _presentation = new();
        private readonly UINavigation _navigation;
        private readonly UIOverlay _overlays;

        private long _lastEntryId;

        internal long? CurrentEntryId => _navigation.Current?.Id;

        internal UIRouter()
        {
            _navigation = new UINavigation(_lifetime.Token, RefreshPresentation, OnNavigationChanged);
            _overlays = new UIOverlay(_lifetime.Token, OnOverlayChanged);
        }

        internal void Release()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _presentation.Release();
            _routes.Clear();
        }

        internal void Register(UIRoute route)
        {
            if (!_routes.TryAdd(route.Id, route))
                GameLogger.LogWarning($"UIRouter.Register duplicate route. Route={route.Id}", Channel.UI);
        }

        internal UniTask<IUIModule> NavigateAsync(string routeId, UINavigationMode? mode, long? returnEntryId,
            CancellationToken cancellationToken)
        {
            return NavigateCoreAsync(routeId, mode, returnEntryId, null, null, cancellationToken);
        }

        internal UniTask<IUIModule> NavigateAsync<TData>(string routeId, TData data, UINavigationMode? mode,
            long? returnEntryId, CancellationToken cancellationToken)
        {
            return NavigateCoreAsync(routeId, mode, returnEntryId, typeof(IShowHandler<TData>), BindArgs(data),
                cancellationToken);
        }

        internal UniTask<bool> BackAsync(CancellationToken cancellationToken)
        {
            UINavigationEntry blockingOverlay = _presentation.BlockingOverlay;
            if (blockingOverlay != null)
            {
                bool canCloseOverlay = blockingOverlay.Route.CanBack && !cancellationToken.IsCancellationRequested;
                return canCloseOverlay
                    ? _overlays.CloseEntryAsync(blockingOverlay, shouldPlayExitAnim: true)
                    : UniTask.FromResult(false);
            }

            return _navigation.BackAsync(() => _presentation.BlockingOverlay != null, cancellationToken);
        }

        internal async UniTask<bool> PopToAsync(string routeId, CancellationToken cancellationToken)
        {
            return await _navigation.PopToRouteAsync(routeId, null, cancellationToken) != null;
        }

        internal async UniTask<bool> PopToAsync(long entryId, CancellationToken cancellationToken)
        {
            return await _navigation.PopToEntryAsync(entryId, cancellationToken) != null;
        }

        internal async UniTask<bool> PopToAsync<TData>(string routeId, TData data, CancellationToken cancellationToken)
        {
            if (!TryGetRoute(routeId, typeof(IShowHandler<TData>), out _))
                return false;

            return await _navigation.PopToRouteAsync(routeId, BindArgs(data), cancellationToken) != null;
        }

        internal async UniTask<bool> CloseAsync(string routeId, bool shouldPlayExitAnim)
        {
            if (await _navigation.CloseByRouteAsync(routeId, shouldPlayExitAnim))
                return true;

            return await _overlays.CloseByRouteAsync(routeId, shouldPlayExitAnim);
        }

        internal UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim)
        {
            UINavigationEntry entry = _navigation.Find(module);
            if (entry != null)
                return _navigation.CloseEntryAsync(entry, shouldPlayExitAnim);

            UINavigationEntry overlay = _overlays.Find(module);
            return _overlays.CloseEntryAsync(overlay, shouldPlayExitAnim);
        }

        internal UniTask<bool> CloseOverlayAsync(string routeId, bool shouldPlayExitAnim)
        {
            return _overlays.CloseByRouteAsync(routeId, shouldPlayExitAnim);
        }

        internal async UniTask<bool> CloseAllAsync(bool shouldIncludeOverlays)
        {
            bool hasClosedNavigation = await _navigation.CloseAllAsync();
            if (!shouldIncludeOverlays)
                return hasClosedNavigation;

            bool hasClosedOverlays = await _overlays.CloseAllAsync();
            return hasClosedNavigation || hasClosedOverlays;
        }

        internal async UniTask<bool> CloseAllAsync(string routeId)
        {
            bool hasClosedNavigation = await _navigation.CloseAllByRouteAsync(routeId);
            bool hasClosedOverlays = await _overlays.CloseAllByRouteAsync(routeId);
            return hasClosedNavigation || hasClosedOverlays;
        }

        internal Action CreateCloseCallback(IUIModule module)
        {
            UINavigationEntry entry = _navigation.Find(module);
            if (entry != null)
            {
                return () => _navigation.CloseEntryAsync(entry, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIRouter.CreateCloseCallback failed. Route={entry.Route.Id}: {exception}",
                        Channel.UI));
            }

            UINavigationEntry overlay = _overlays.Find(module);
            if (overlay != null)
            {
                return () => _overlays.CloseEntryAsync(overlay, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIRouter.CreateCloseCallback failed. Route={overlay.Route.Id}: {exception}",
                        Channel.UI));
            }

            return null;
        }

        internal bool IsShowing(string routeId)
        {
            return _navigation.IsShowing(routeId) || _overlays.IsShowing(routeId);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            foreach (UINavigationEntry entry in _navigation.Entries)
            {
                if (entry.Module.IsShown)
                    yield return entry.Module;
            }

            foreach (UINavigationEntry entry in _overlays.Visible)
                yield return entry.Module;
        }

        private async UniTask<IUIModule> NavigateCoreAsync(string routeId, UINavigationMode? mode,
            long? returnEntryId, Type showHandlerType, Action<IUIModule> applyArgs,
            CancellationToken cancellationToken)
        {
            UIRoute route = null;
            if (mode != UINavigationMode.Pop && !TryGetRoute(routeId, showHandlerType, out route))
                return null;

            UINavigationMode effectiveMode = mode ?? route.DefaultMode;
            switch (effectiveMode)
            {
                case UINavigationMode.Pop:
                    return await BackAsync(cancellationToken) ? _navigation.Current?.Module : null;
                case UINavigationMode.PopTo:
                    return await _navigation.PopToRouteAsync(routeId, applyArgs, cancellationToken);
                case UINavigationMode.Overlay:
                    return await _overlays.OpenAsync(CreateEntry(route, returnEntryId, applyArgs), cancellationToken);
                default:
                    return await _navigation.OpenAsync(CreateEntry(route, returnEntryId, applyArgs), effectiveMode,
                        cancellationToken);
            }
        }

        private bool TryGetRoute(string routeId, Type showHandlerType, out UIRoute route)
        {
            route = null;
            if (string.IsNullOrEmpty(routeId) || !_routes.TryGetValue(routeId, out route))
            {
                GameLogger.LogWarning($"UIRouter route is unavailable. Route={routeId}", Channel.UI);
                return false;
            }

            if (showHandlerType != null && !showHandlerType.IsAssignableFrom(route.ModuleType))
            {
                GameLogger.LogWarning($"UIRouter invalid args. Route={routeId}, Handler={showHandlerType}", Channel.UI);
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
            _presentation.Refresh(navigationEntries, _overlays.Visible);
        }

        private void OnOverlayChanged(UINavigationEntry entry, bool isShown)
        {
            if (_lifetime.IsCancellationRequested)
                return;

            RefreshPresentation(_navigation.Entries);
            if (!_lifetime.IsCancellationRequested)
                BroadcastVisibility(EventManager.Instance, entry, isShown);
        }

        private void OnNavigationChanged(List<UINavigationEntry> shown, List<UINavigationEntry> hidden)
        {
            if (_lifetime.IsCancellationRequested)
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
                eventManager.BroadcastEvent(new UIModuleShownEvent(entry.Route.Id));
            else
                eventManager.BroadcastEvent(new UIModuleHiddenEvent(entry.Route.Id));
        }
    }
}
