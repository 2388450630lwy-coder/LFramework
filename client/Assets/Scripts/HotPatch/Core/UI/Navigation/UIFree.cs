using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIFree
    {
        private readonly List<FreeSlot> _slots = new();
        private readonly Action<UINavigationEntry, bool> _onFreeChanged;

        public IEnumerable<UINavigationEntry> Visible
        {
            get
            {
                foreach (FreeSlot slot in _slots)
                {
                    if (slot.IsVisible)
                        yield return slot.Entry;
                }
            }
        }

        public UIFree(Action<UINavigationEntry, bool> onFreeChanged)
        {
            _onFreeChanged = onFreeChanged;
        }

        public UniTask<IUIModule> OpenAsync(UINavigationEntry request)
        {
            if (request.Route.InstanceMode == UIInstanceMode.Singleton)
            {
                var existing = FindLastSlot(request.Route.GUIName);
                if (existing != null)
                    return RefreshExistingAsync(existing, request.ApplyArgs);
            }

            request.Module = UIManager.Instance.Reserve(request.Route);
            if (request.Module == null)
                return UniTask.FromResult<IUIModule>(null);

            var slot = new FreeSlot(request);
            _slots.Add(slot);
            return LoadAndShowAsync(slot);
        }

        public UINavigationEntry Find(IUIModule module)
        {
            return _slots.FindLast(slot => slot.Entry.Module == module)?.Entry;
        }

        public bool IsShowing(string guiName)
        {
            return _slots.Exists(slot => slot.IsVisible && slot.Entry.Route.GUIName == guiName
                && slot.Entry.Module.IsShown);
        }

        public UniTask<bool> CloseByRouteAsync(string guiName, bool shouldPlayExitAnim = true)
        {
            return CloseSlotAsync(FindLastSlot(guiName), shouldPlayExitAnim);
        }

        public UniTask<bool> CloseEntryAsync(UINavigationEntry entry, bool shouldPlayExitAnim = true)
        {
            FreeSlot slot = _slots.FindLast(candidate => candidate.Entry == entry);
            return CloseSlotAsync(slot, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAllByRouteAsync(string guiName)
        {
            var matches = _slots.FindAll(slot => slot.Entry.Route.GUIName == guiName);
            return CloseSlotsImmediatelyAsync(matches);
        }

        public UniTask<bool> CloseAllAsync()
        {
            return CloseSlotsImmediatelyAsync(new List<FreeSlot>(_slots));
        }

        private FreeSlot FindLastSlot(string guiName)
        {
            return _slots.FindLast(slot => slot.Entry.Route.GUIName == guiName);
        }

        private async UniTask<IUIModule> LoadAndShowAsync(FreeSlot slot)
        {
            var entry = slot.Entry;
            try
            {
                bool isLoaded = await UIManager.Instance.LoadAsync(entry);
                if (!isLoaded || !_slots.Contains(slot))
                    return null;

                slot.IsOpeningView = true;
                UIManager.Instance.Show(entry);
                slot.IsVisible = true;
                _onFreeChanged(entry, true);
                return entry.Module;
            }
            finally
            {
                if (!slot.IsVisible && _slots.Remove(slot))
                    UIManager.Instance.Discard(entry);

                slot.IsOpeningView = false;
                slot.OpeningCompleted.TrySetResult(slot.IsVisible);
            }
        }

        private async UniTask<IUIModule> RefreshExistingAsync(FreeSlot slot, Action<IUIModule> applyArgs)
        {
            var entry = slot.Entry;
            bool isOpened = await slot.OpeningCompleted.Task;
            if (!isOpened || !_slots.Contains(slot))
                return null;

            if (!entry.Module.TryEnter())
                return null;

            entry.Module.ReShow(applyArgs);
            entry.ApplyArgs = applyArgs;
            if (_slots.Remove(slot))
            {
                _slots.Add(slot);
                _onFreeChanged(entry, true);
            }

            return entry.Module;
        }

        private async UniTask<bool> CloseSlotsImmediatelyAsync(List<FreeSlot> slots)
        {
            bool hasClosed = false;
            for (int i = slots.Count - 1; i >= 0; i--)
                hasClosed |= await CloseSlotAsync(slots[i], shouldPlayExitAnim: false);

            return hasClosed;
        }

        private async UniTask<bool> CloseSlotAsync(FreeSlot slot, bool shouldPlayExitAnim)
        {
            if (slot == null)
                return false;

            if (slot.IsOpeningView)
                await slot.OpeningCompleted.Task;

            if (!_slots.Contains(slot))
                return false;

            _slots.Remove(slot);
            UINavigationEntry entry = slot.Entry;
            if (slot.IsVisible)
            {
                UIManager.Instance.HideView(entry, shouldPlayExitAnim);
                _onFreeChanged(entry, false);
            }
            else
            {
                UIManager.Instance.Discard(entry);
                slot.OpeningCompleted.TrySetResult(false);
            }

            return true;
        }

        private sealed class FreeSlot
        {
            public UINavigationEntry Entry { get; }
            public UniTaskCompletionSource<bool> OpeningCompleted { get; } = new();
            public bool IsOpeningView { get; set; }
            public bool IsVisible { get; set; }

            public FreeSlot(UINavigationEntry entry)
            {
                Entry = entry;
            }
        }
    }
}
