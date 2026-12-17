using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    internal enum UIOverlayState
    {
        Loading,
        Showing,
        Visible,
    }

    internal sealed class UIOverlay
    {
        public UIEntry Entry { get; }
        public UIOverlayState State { get; set; }
        public bool IsVisible => State == UIOverlayState.Visible;
        public UniTaskCompletionSource<bool> Opened { get; } = new();

        public UIOverlay(UIEntry entry)
        {
            Entry = entry;
        }
    }

    /// <summary>Free 浮层独立加载和关闭，不等待普通页面的导航队列。</summary>
    internal sealed class UIOverlayManager
    {
        private readonly List<UIOverlay> _overlays = new();
        private readonly UIStack _stack;
        private readonly UIModulePool _pool;
        private readonly UIDisplay _display;

        public IReadOnlyList<UIOverlay> Entries => _overlays;

        public UIOverlayManager(UIStack stack, UIModulePool pool, UIDisplay display)
        {
            _stack = stack;
            _pool = pool;
            _display = display;
        }

        public UniTask<IUIModule> OpenAsync(UIEntry entry, IUIData data)
        {
            var existing = entry.Registration.IsSingleton ? Find(entry.Registration.GUIName) : null;
            return existing == null ? CreateAsync(entry, data) : RefreshAsync(existing, data);
        }

        public async UniTask<bool> CloseAsync(UIOverlay overlay, bool shouldPlayExitAnim)
        {
            if (overlay == null)
                return false;

            // OnShow 内请求关闭时，等回调结束再回收。
            if (overlay.State == UIOverlayState.Showing)
                await overlay.Opened.Task;

            if (!_overlays.Remove(overlay))
                return false;

            if (!overlay.IsVisible)
            {
                _pool.ReleaseUnopened(overlay.Entry);
                overlay.Opened.TrySetResult(false);
                return true;
            }

            _pool.CloseAndRecycle(overlay.Entry, shouldPlayExitAnim);
            NotifyVisibility(overlay.Entry, false);
            return true;
        }

        public async UniTask<bool> CloseAllAsync(string guiName)
        {
            var matches = _overlays.FindAll(overlay => guiName == null || overlay.Entry.Registration.GUIName == guiName);

            bool hasClosed = false;
            for (int i = matches.Count - 1; i >= 0; i--)
                hasClosed |= await CloseAsync(matches[i], false);

            return hasClosed;
        }

        public UIOverlay Find(string guiName)
        {
            return _overlays.FindLast(overlay => overlay.Entry.Registration.GUIName == guiName);
        }

        public UIOverlay Find(IUIModule module)
        {
            return _overlays.FindLast(overlay => overlay.Entry.Module == module);
        }

        public bool IsShowing(string guiName)
        {
            return _overlays.Exists(overlay => overlay.IsVisible && overlay.Entry.Registration.GUIName == guiName && overlay.Entry.Module.IsShown);
        }

        public void Clear()
        {
            var pending = _overlays.ToArray();
            _overlays.Clear();

            foreach (var overlay in pending)
                overlay.Opened.TrySetResult(false);
        }

        private async UniTask<IUIModule> CreateAsync(UIEntry entry, IUIData data)
        {
            if (!_pool.TryAcquire(entry, data))
                return null;

            var overlay = new UIOverlay(entry);
            _overlays.Add(overlay);
            try
            {
                // 加载期间关闭浮层时，首次打开也要立即结束等待。
                var (_, isLoaded, _) = await UniTask.WhenAny(_pool.LoadAsync(entry), overlay.Opened.Task);
                if (!isLoaded || !_overlays.Contains(overlay))
                    return null;

                overlay.State = UIOverlayState.Showing;
                _display.Show(entry, data);
                if (!_overlays.Contains(overlay))
                    return null;

                overlay.State = UIOverlayState.Visible;
                NotifyVisibility(entry, true);
            }
            finally
            {
                if (!overlay.IsVisible && _overlays.Remove(overlay))
                    _pool.ReleaseUnopened(entry);

                overlay.Opened.TrySetResult(overlay.IsVisible);
            }

            return _overlays.Contains(overlay) ? entry.Module : null;
        }

        private async UniTask<IUIModule> RefreshAsync(UIOverlay overlay, IUIData data)
        {
            if (!await overlay.Opened.Task || !_overlays.Contains(overlay))
                return null;

            var module = overlay.Entry.Module;
            if (!module.TryEnter(data ?? module.UIData))
                return null;

            if (data != null)
                module.Refresh(data);

            // 刷新回调可能已关闭浮层。
            if (!_overlays.Remove(overlay))
                return null;

            _overlays.Add(overlay);
            NotifyVisibility(overlay.Entry, true);
            return _overlays.Contains(overlay) ? module : null;
        }

        private void NotifyVisibility(UIEntry entry, bool isShown)
        {
            _display.Refresh(_stack.Entries, _overlays);
            if (isShown)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Registration.GUIName));
            else
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Registration.GUIName));
        }
    }
}
