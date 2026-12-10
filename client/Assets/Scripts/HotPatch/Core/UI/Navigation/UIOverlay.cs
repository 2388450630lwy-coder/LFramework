using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIOverlay
    {
        // 槽位在发起加载时入队，浮层显示顺序由请求顺序决定。
        private readonly List<OverlaySlot> _slots = new();
        private readonly CancellationToken _lifetime;
        private readonly Action<UINavigationEntry, bool> _onOverlayChanged;

        public IEnumerable<UINavigationEntry> Visible
        {
            get
            {
                foreach (OverlaySlot slot in _slots)
                {
                    if (slot.IsVisible)
                        yield return slot.Entry;
                }
            }
        }

        public UIOverlay(CancellationToken lifetime, Action<UINavigationEntry, bool> onOverlayChanged)
        {
            _lifetime = lifetime;
            _onOverlayChanged = onOverlayChanged;
        }

        public UniTask<IUIModule> OpenAsync(UINavigationEntry request, CancellationToken cancellationToken)
        {
            if (_lifetime.IsCancellationRequested || cancellationToken.IsCancellationRequested)
                return UniTask.FromResult<IUIModule>(null);

            if (request.Route.InstanceMode == UIInstanceMode.Singleton)
            {
                OverlaySlot existing = FindLastSlot(request.Route.Id);
                if (existing != null)
                    return RefreshExistingAsync(existing, request.ApplyArgs, cancellationToken);
            }

            request.Module = UIManager.Instance.Reserve(request.Route);
            if (request.Module == null)
                return UniTask.FromResult<IUIModule>(null);

            var slot = new OverlaySlot(request);
            _slots.Add(slot);
            return LoadAndShowAsync(slot, cancellationToken);
        }

        public UINavigationEntry Find(IUIModule module)
        {
            return _slots.FindLast(slot => slot.Entry.Module == module)?.Entry;
        }

        public bool IsShowing(string routeId)
        {
            return _slots.Exists(slot => slot.IsVisible && slot.Entry.Route.Id == routeId && slot.Entry.Module.IsShown);
        }

        public UniTask<bool> CloseByRouteAsync(string routeId, bool shouldPlayExitAnim = true)
        {
            return CloseSlotAsync(FindLastSlot(routeId), shouldPlayExitAnim);
        }

        public UniTask<bool> CloseEntryAsync(UINavigationEntry entry, bool shouldPlayExitAnim = true)
        {
            OverlaySlot slot = _slots.FindLast(candidate => candidate.Entry == entry);
            return CloseSlotAsync(slot, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAllByRouteAsync(string routeId)
        {
            List<OverlaySlot> matches = _slots.FindAll(slot => slot.Entry.Route.Id == routeId);
            return CloseSlotsImmediatelyAsync(matches);
        }

        public UniTask<bool> CloseAllAsync()
        {
            return CloseSlotsImmediatelyAsync(new List<OverlaySlot>(_slots));
        }

        private OverlaySlot FindLastSlot(string routeId)
        {
            return _slots.FindLast(slot => slot.Entry.Route.Id == routeId);
        }

        private async UniTask<IUIModule> LoadAndShowAsync(OverlaySlot slot, CancellationToken cancellationToken)
        {
            using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetime,
                cancellationToken);
            CancellationToken token = linkedCts.Token;
            UINavigationEntry entry = slot.Entry;
            UIManager manager = UIManager.Instance;
            try
            {
                bool isPrepared = await manager.PrepareAsync(entry, token);
                if (!isPrepared || !_slots.Contains(slot))
                    return null;

                token.ThrowIfCancellationRequested();
                slot.IsOpeningView = true;
                manager.OpenView(entry);
                token.ThrowIfCancellationRequested();
                slot.IsVisible = true;
                _onOverlayChanged(entry, true);
                return entry.Module;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return null;
            }
            finally
            {
                if (!slot.IsVisible && _slots.Remove(slot))
                    manager.Discard(entry);

                slot.IsOpeningView = false;
                slot.OpeningCompleted.TrySetResult(slot.IsVisible);
            }
        }

        private async UniTask<IUIModule> RefreshExistingAsync(OverlaySlot slot, Action<IUIModule> applyArgs,
            CancellationToken cancellationToken)
        {
            UINavigationEntry entry = slot.Entry;
            try
            {
                bool isOpened = await slot.OpeningCompleted.Task.AttachExternalCancellation(cancellationToken);
                if (!isOpened || _lifetime.IsCancellationRequested || !_slots.Contains(slot))
                    return null;

                if (!entry.Module.TryEnter())
                    return null;

                entry.Module.RefreshView(applyArgs);
                entry.ApplyArgs = applyArgs;
                if (_slots.Remove(slot))
                {
                    _slots.Add(slot);
                    _onOverlayChanged(entry, true);
                }

                return entry.Module;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }

        private async UniTask<bool> CloseSlotsImmediatelyAsync(List<OverlaySlot> slots)
        {
            bool hasClosed = false;
            for (int i = slots.Count - 1; i >= 0; i--)
                hasClosed |= await CloseSlotAsync(slots[i], shouldPlayExitAnim: false);

            return hasClosed;
        }

        private async UniTask<bool> CloseSlotAsync(OverlaySlot slot, bool shouldPlayExitAnim)
        {
            if (slot == null)
                return false;

            UIManager manager = UIManager.Instance;
            if (slot.IsOpeningView)
                await slot.OpeningCompleted.Task;

            if (_lifetime.IsCancellationRequested || !_slots.Contains(slot))
                return false;

            _slots.Remove(slot);
            UINavigationEntry entry = slot.Entry;
            if (slot.IsVisible)
            {
                manager.CloseView(entry, shouldPlayExitAnim);
                _onOverlayChanged(entry, false);
            }
            else
            {
                manager.Discard(entry);
                slot.OpeningCompleted.TrySetResult(false);
            }

            return true;
        }

        private sealed class OverlaySlot
        {
            public UINavigationEntry Entry { get; }
            public UniTaskCompletionSource<bool> OpeningCompleted { get; } = new();
            public bool IsOpeningView { get; set; }
            public bool IsVisible { get; set; }

            public OverlaySlot(UINavigationEntry entry)
            {
                Entry = entry;
            }
        }
    }
}
