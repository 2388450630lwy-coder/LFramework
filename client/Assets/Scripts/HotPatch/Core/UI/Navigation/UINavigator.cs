using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Navigation
{
    /// <summary>执行中的请求留在队首，防止生命周期回调重入导航。</summary>
    internal sealed class UINavigator
    {
        private readonly UIStack _stack;
        private readonly UIModulePool _pool;
        private readonly UIDisplay _display;
        private readonly UIOverlayManager _overlays;
        private readonly Queue<UIRequest> _requests = new();
        private UIEntry _openingEntry;

        public bool IsReleased { get; private set; }

        public UINavigator(UIStack stack, UIModulePool pool, UIDisplay display, UIOverlayManager overlays)
        {
            _stack = stack;
            _pool = pool;
            _display = display;
            _overlays = overlays;
        }

        public async UniTask<IUIModule> OpenAsync(UIEntry entry, UINavigationMode mode, IUIData data)
        {
            var request = new UIRequest(UIRequestType.Open) { Candidate = entry, Mode = mode, Data = data };
            var change = await EnqueueAsync(request);
            return change?.Target?.Module;
        }

        public async UniTask<IUIModule> BackAsync()
        {
            if (_display.BlockingOverlay != null)
                return null;

            var change = await EnqueueAsync(new UIRequest(UIRequestType.Back) { ShouldPlayExitAnim = true });
            return change?.Target?.Module;
        }

        public async UniTask<IUIModule> PopToAsync(string guiName, long? id, IUIData data)
        {
            var request = new UIRequest(UIRequestType.PopTo)
            {
                GUIName = guiName,
                EntryId = id,
                Data = data,
                ShouldPlayExitAnim = true,
            };
            var change = await EnqueueAsync(request);
            return change?.Target?.Module;
        }

        public async UniTask<bool> CloseAsync(string guiName, long? id, bool shouldPlayExitAnim)
        {
            var request = new UIRequest(UIRequestType.Close)
            {
                GUIName = guiName,
                EntryId = id,
                ShouldPlayExitAnim = shouldPlayExitAnim,
            };
            return await EnqueueAsync(request) != null;
        }

        public async UniTask<bool> CloseAllAsync(string guiName)
        {
            if (guiName == null)
            {
                foreach (var pending in _requests)
                {
                    if (pending.Type == UIRequestType.Open)
                        pending.IsCanceled = true;
                }
            }

            return await EnqueueAsync(new UIRequest(UIRequestType.CloseAll) { GUIName = guiName }) != null;
        }

        public bool IsShowing(string guiName)
        {
            foreach (var entry in _stack.Entries)
            {
                if (entry.Registration.GUIName == guiName && entry.Module.IsShown)
                    return true;
            }

            return false;
        }

        public bool HasPageOrPendingOpen(string guiName)
        {
            foreach (var entry in _stack.Entries)
            {
                if (entry.Registration.GUIName == guiName)
                    return true;
            }

            foreach (var request in _requests)
            {
                if (!request.IsCanceled && request.Candidate?.Registration.GUIName == guiName)
                    return true;
            }

            return false;
        }

        public UIEntry Find(IUIModule module)
        {
            // OnShow 可能在入栈前关闭自身。
            if (_openingEntry?.Module == module)
                return _openingEntry;

            foreach (var entry in _stack.Entries)
            {
                if (entry.Module == module)
                    return entry;
            }

            return null;
        }

        public void Release()
        {
            IsReleased = true;
            _openingEntry = null;
            while (_requests.Count > 0)
            {
                var request = _requests.Dequeue();
                request.IsCanceled = true;
                request.Completion.TrySetResult(null);
            }

            _stack.Clear();
        }

        private UniTask<UIStackChange> EnqueueAsync(UIRequest request)
        {
            if (IsReleased)
                return UniTask.FromResult<UIStackChange>(null);

            _requests.Enqueue(request);
            if (_requests.Count == 1)
                ProcessQueueAsync().Forget();

            return request.Completion.Task;
        }

        private async UniTask ProcessQueueAsync()
        {
            while (_requests.Count > 0)
            {
                UIRequest request = _requests.Peek();
                try
                {
                    var change = request.IsCanceled ? null : BuildChange(request);
                    bool isApplied = change != null && await ApplyChangeAsync(change, request);
                    request.Completion.TrySetResult(isApplied ? change : null);
                }
                catch (Exception exception)
                {
                    request.Completion.TrySetException(exception);
                }

                if (IsReleased)
                    return;

                _requests.Dequeue();
            }
        }

        private UIStackChange BuildChange(UIRequest request)
        {
            switch (request.Type)
            {
                case UIRequestType.Open:
                    return _stack.Open(request.Candidate, request.Mode);
                case UIRequestType.Back:
                    // 排队期间可能新增阻挡返回的浮层。
                    return _display.BlockingOverlay == null ? _stack.Back() : null;
                case UIRequestType.PopTo:
                    return request.EntryId is long id ? _stack.PopTo(id) : _stack.PopTo(request.GUIName);
                case UIRequestType.Close:
                    return _stack.Close(request.GUIName, request.EntryId);
                case UIRequestType.CloseAll:
                    return _stack.CloseAll(request.GUIName);
                default:
                    return null;
            }
        }

        private async UniTask<bool> ApplyChangeAsync(UIStackChange change, UIRequest request)
        {
            var target = change.Target;
            if (!TryPrepareTarget(target, request, out var newPage))
                return false;

            var existingModule = newPage == null && request.Data != null ? target?.Module : null;
            var previousData = existingModule?.UIData;
            bool hasStartedDisplay = false;
            bool isCommitted = false;
            try
            {
                if (newPage != null)
                {
                    bool isLoaded = await _pool.LoadAsync(newPage);
                    if (!isLoaded || request.IsCanceled)
                        return false;
                }

                _openingEntry = newPage;
                hasStartedDisplay = true;
                UpdateViews(change, request.Data);
                if (IsReleased)
                    return false;

                _display.Refresh(change.NextStack, _overlays.Entries);
                _stack.Commit(change);
                isCommitted = true;
            }
            finally
            {
                bool shouldRollback = !isCommitted && !IsReleased;
                if (shouldRollback && hasStartedDisplay)
                {
                    if (existingModule != null)
                        existingModule.UIData = previousData;

                    RestoreViews(change);
                }

                _openingEntry = null;
                if (shouldRollback && newPage != null)
                    _pool.ReleaseUnopened(newPage);
            }

            ClosePages(change, request.ShouldPlayExitAnim);
            if (!IsReleased)
                NotifyChanges(change, request.Data);

            return true;
        }

        private bool TryPrepareTarget(UIEntry target, UIRequest request, out UIEntry newPage)
        {
            newPage = null;
            if (target == null)
                return true;

            if (target.Module == null)
            {
                newPage = target;
                return _pool.TryAcquire(target, request.Data);
            }

            if (request.Type != UIRequestType.Open && request.Data == null)
                return true;

            return target.Module.TryEnter(request.Data ?? target.Module.UIData);
        }

        private void UpdateViews(UIStackChange change, IUIData data)
        {
            foreach (var entry in change.PagesToSuspend)
                _display.Suspend(entry);

            var target = change.Target;
            foreach (var entry in change.PagesToShow)
            {
                if (entry == _openingEntry)
                    _display.Show(entry, data);
                else
                    entry.Module.Resume(entry == target ? data : null);
            }

            if (data != null && change.IsTargetAlreadyVisible)
                target.Module.Refresh(data);
        }

        private void RestoreViews(UIStackChange change)
        {
            // 单个页面恢复失败时，继续恢复其他页面并保留原异常。
            foreach (var entry in change.PagesToShow)
            {
                if (entry != _openingEntry && entry.Module.IsShown)
                    TryRestore(() => _display.Suspend(entry), $"Suspend {entry.Registration.GUIName}");
            }

            foreach (var entry in change.PagesToSuspend)
            {
                if (!entry.Module.IsShown)
                    TryRestore(() => entry.Module.Resume(), $"Resume {entry.Registration.GUIName}");
            }

            TryRestore(() => _display.Refresh(_stack.Entries, _overlays.Entries), "Refresh display");
        }

        private static void TryRestore(Action restore, string operation)
        {
            try
            {
                restore();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UINavigator.RestoreViews failed. {operation}: {exception}", Channel.UI);
            }
        }

        private void ClosePages(UIStackChange change, bool shouldPlayExitAnim)
        {
            bool shouldAnimate = shouldPlayExitAnim && change.PagesToClose.Count == 1;
            foreach (var entry in change.PagesToClose)
            {
                _pool.CloseAndRecycle(entry, shouldAnimate);
                if (shouldAnimate && entry.Module.IsPlayingExitAnim)
                    entry.Module.ViewTransform.SetAsLastSibling();
            }
        }

        private static void NotifyChanges(UIStackChange change, IUIData data)
        {
            foreach (var entry in change.PagesToHide)
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Registration.GUIName));

            foreach (var entry in change.PagesToShow)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Registration.GUIName));

            if (data != null && change.IsTargetAlreadyVisible)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(change.Target.Registration.GUIName));
        }
    }
}
