using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        // Free 浮层不进入导航队列。列表同时记录加载中的实例，便于取消或合并重复打开。
        private readonly List<FreeEntry> _freeEntries = new();

        private async UniTask<IUIModule> OpenFreeAsync(UIModuleRegistration registration, Action<IUIModule> applyArgs)
        {
            long id = ++_lastEntryId;
            if (registration.ActiveSingleton is FreeEntry existing && _freeEntries.Contains(existing))
                return await RefreshExistingFreeAsync(existing, applyArgs);

            var entry = new FreeEntry(id, registration, applyArgs);
            if (!TryAcquireModule(entry))
                return null;

            _freeEntries.Add(entry);
            try
            {
                bool isLoaded = await LoadModuleAsync(entry);
                if (!isLoaded || !_freeEntries.Contains(entry))
                    return null;

                entry.IsCompletingOpen = true;
                UINavigationTransition.ShowNewEntry(entry, _layers);
                entry.ApplyArgs = null;
                entry.IsVisible = true;
                NotifyOverlayVisibility(entry, isShown: true);
                return entry.Module;
            }
            finally
            {
                if (!entry.IsVisible && _freeEntries.Remove(entry))
                    ReleaseUnopenedModule(entry);

                entry.IsCompletingOpen = false;
                entry.OpeningCompleted.TrySetResult(entry.IsVisible);
            }
        }

        private async UniTask<IUIModule> RefreshExistingFreeAsync(FreeEntry entry, Action<IUIModule> applyArgs)
        {
            // 单例浮层并发打开时，共用首次加载结果，再按请求顺序刷新数据。
            bool isOpened = await entry.OpeningCompleted.Task;
            if (!isOpened || !_freeEntries.Contains(entry))
                return null;

            if (!entry.Module.TryEnter())
                return null;

            entry.Module.ReShow(applyArgs);
            if (_freeEntries.Remove(entry))
            {
                _freeEntries.Add(entry);
                NotifyOverlayVisibility(entry, isShown: true);
            }

            return entry.Module;
        }

        private FreeEntry FindFreeEntry(string guiName)
        {
            return _freeEntries.FindLast(entry => entry.Registration.GUIName == guiName);
        }

        private async UniTask<bool> CloseOverlaysAsync(List<FreeEntry> overlays)
        {
            bool hasClosed = false;
            for (int i = overlays.Count - 1; i >= 0; i--)
                hasClosed |= await CloseFreeEntryAsync(overlays[i], shouldPlayExitAnim: false);

            return hasClosed;
        }

        private async UniTask<bool> CloseFreeEntryAsync(FreeEntry entry, bool shouldPlayExitAnim)
        {
            if (entry == null)
                return false;

            // 加载中可以直接取消。一旦进入 Show，就要等显示回调结束后再关闭。
            if (entry.IsCompletingOpen)
                await entry.OpeningCompleted.Task;

            if (!_freeEntries.Remove(entry))
                return false;

            if (entry.IsVisible)
            {
                CloseAndRecycle(entry, shouldPlayExitAnim);
                NotifyOverlayVisibility(entry, isShown: false);
            }
            else
            {
                ReleaseUnopenedModule(entry);
                entry.OpeningCompleted.TrySetResult(false);
            }

            return true;
        }

        private void NotifyOverlayVisibility(UINavigationEntry entry, bool isShown)
        {
            RefreshDisplayState();

            if (isShown)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Registration.GUIName));
            else
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Registration.GUIName));
        }

        private sealed class FreeEntry : UINavigationEntry
        {
            public UniTaskCompletionSource<bool> OpeningCompleted { get; } = new();
            public bool IsCompletingOpen { get; set; }
            public bool IsVisible { get; set; }

            public FreeEntry(long id, UIModuleRegistration registration, Action<IUIModule> applyArgs)
                : base(id, registration, applyArgs: applyArgs)
            {
            }
        }
    }
}
