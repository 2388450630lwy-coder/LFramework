using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        public long? CurrentEntryId => _router.CurrentEntryId;

        public void RegisterModule<TModule>(string routeId, UILayerType layer = UILayerType.Middle,
            UIInstanceMode instanceMode = UIInstanceMode.Singleton,UINavigationMode defaultMode = UINavigationMode.Push, 
            UICoverMode coverMode = UICoverMode.BlockInput, bool canBack = true, bool acceptsInput = true)
            where TModule : IUIModule
        {
            var route = new UIRoute(routeId, typeof(TModule), layer, instanceMode, defaultMode, coverMode, canBack,
                acceptsInput);
            _router.Register(route);
        }

        public void Navigate(string routeId, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            FireAndForget(NavigateAsync(routeId, mode, returnEntryId), nameof(Navigate), routeId);
        }

        public void Navigate<TData>(string routeId, TData data, UINavigationMode? mode = null,
            long? returnEntryId = null)
        {
            FireAndForget(NavigateAsync(routeId, data, mode, returnEntryId), nameof(Navigate), routeId);
        }

        public UniTask<IUIModule> NavigateAsync(string routeId, UINavigationMode? mode = null,
            long? returnEntryId = null, CancellationToken cancellationToken = default)
        {
            return _router.NavigateAsync(routeId, mode, returnEntryId, cancellationToken);
        }

        public UniTask<IUIModule> NavigateAsync<TData>(string routeId, TData data, UINavigationMode? mode = null,
            long? returnEntryId = null, CancellationToken cancellationToken = default)
        {
            return _router.NavigateAsync(routeId, data, mode, returnEntryId, cancellationToken);
        }

        public void Back()
        {
            FireAndForget(BackAsync(), nameof(Back));
        }

        public UniTask<bool> BackAsync(CancellationToken cancellationToken = default)
        {
            return _router.BackAsync(cancellationToken);
        }

        public void PopTo(string routeId)
        {
            FireAndForget(PopToAsync(routeId), nameof(PopTo), routeId);
        }

        public void PopTo(long entryId)
        {
            FireAndForget(PopToAsync(entryId), nameof(PopTo), entryId.ToString());
        }

        public void PopTo<TData>(string routeId, TData data)
        {
            FireAndForget(PopToAsync(routeId, data), nameof(PopTo), routeId);
        }

        public UniTask<bool> PopToAsync(string routeId, CancellationToken cancellationToken = default)
        {
            return _router.PopToAsync(routeId, cancellationToken);
        }

        public UniTask<bool> PopToAsync(long entryId, CancellationToken cancellationToken = default)
        {
            return _router.PopToAsync(entryId, cancellationToken);
        }

        public UniTask<bool> PopToAsync<TData>(string routeId, TData data,
            CancellationToken cancellationToken = default)
        {
            return _router.PopToAsync(routeId, data, cancellationToken);
        }

        public void Close(string routeId, bool shouldPlayExitAnim = true)
        {
            FireAndForget(CloseAsync(routeId, shouldPlayExitAnim), nameof(Close), routeId);
        }

        public void Close(IUIModule module, bool shouldPlayExitAnim = true)
        {
            string routeId = module == null ? null : _moduleRoutes.GetValueOrDefault(module);
            FireAndForget(CloseAsync(module, shouldPlayExitAnim), nameof(Close), routeId);
        }

        public UniTask<bool> CloseAsync(string routeId, bool shouldPlayExitAnim = true)
        {
            return _router.CloseAsync(routeId, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim = true)
        {
            return _router.CloseAsync(module, shouldPlayExitAnim);
        }

        public void CloseOverlay(string routeId, bool shouldPlayExitAnim = true)
        {
            FireAndForget(CloseOverlayAsync(routeId, shouldPlayExitAnim), nameof(CloseOverlay), routeId);
        }

        public UniTask<bool> CloseOverlayAsync(string routeId, bool shouldPlayExitAnim = true)
        {
            return _router.CloseOverlayAsync(routeId, shouldPlayExitAnim);
        }

        public void CloseAll(bool shouldIncludeOverlays = false)
        {
            FireAndForget(CloseAllAsync(shouldIncludeOverlays), nameof(CloseAll));
        }

        public void CloseAll(string routeId)
        {
            FireAndForget(CloseAllAsync(routeId), nameof(CloseAll), routeId);
        }

        public UniTask<bool> CloseAllAsync(bool shouldIncludeOverlays = false)
        {
            return _router.CloseAllAsync(shouldIncludeOverlays);
        }

        public UniTask<bool> CloseAllAsync(string routeId)
        {
            return _router.CloseAllAsync(routeId);
        }

        public Action CreateCloseCallback(IUIModule module)
        {
            return _router.CreateCloseCallback(module);
        }

        public bool IsShowing(string routeId)
        {
            return _router.IsShowing(routeId);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            return _router.EnumerateVisibleModules();
        }

        private static void FireAndForget<T>(UniTask<T> task, string operation, string target = null)
        {
            task.Forget(exception =>
            {
                string detail = string.IsNullOrEmpty(target) ? string.Empty : $" Target={target},";
                GameLogger.LogError($"UIManager.{operation} failed.{detail} Error={exception}", Channel.UI);
            });
        }
    }
}
