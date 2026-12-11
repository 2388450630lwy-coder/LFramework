using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private List<FreeSlot> _freeSlots;

        private void InitializeFreeSlots()
        {
            _freeSlots = new List<FreeSlot>();
        }

        private void ReleaseFreeSlots()
        {
            _freeSlots?.Clear();
            _freeSlots = null;
        }

        private void OnFreeChanged(UINavigationEntry entry, bool isShown)
        {
            RefreshBackMask();
            
            if (isShown)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Registration.GUIName));
            else
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Registration.GUIName));
        }

        private UniTask<IUIModule> OpenFreeAsync(UINavigationEntry request)
        {
            if (request.Registration.InstanceMode == UIInstanceMode.Singleton)
            {
                FreeSlot existing = _freeSlots.FindLast(slot => slot.Entry.Registration.GUIName == request.Registration.GUIName);
                if (existing != null)
                    return RefreshExistingFreeAsync(existing, request.ApplyArgs);
            }

            request.Module = Reserve(request.Registration);
            if (request.Module == null)
                return UniTask.FromResult<IUIModule>(null);

            var slot = new FreeSlot(request);
            _freeSlots.Add(slot);
            return LoadAndShowFreeAsync(slot);
        }

        private async UniTask<IUIModule> LoadAndShowFreeAsync(FreeSlot slot)
        {
            List<FreeSlot> slots = _freeSlots;
            UINavigationEntry entry = slot.Entry;
            try
            {
                bool isLoaded = await LoadAsync(entry);
                if (!isLoaded || !slots.Contains(slot))
                    return null;

                slot.IsOpeningView = true;
                Show(entry);
                slot.IsVisible = true;
                OnFreeChanged(entry, true);
                return entry.Module;
            }
            finally
            {
                if (!slot.IsVisible && slots.Remove(slot))
                    Discard(entry);

                slot.IsOpeningView = false;
                slot.OpeningCompleted.TrySetResult(slot.IsVisible);
            }
        }

        private async UniTask<IUIModule> RefreshExistingFreeAsync(FreeSlot slot, Action<IUIModule> applyArgs)
        {
            List<FreeSlot> slots = _freeSlots;
            UINavigationEntry entry = slot.Entry;
            bool isOpened = await slot.OpeningCompleted.Task;
            if (!isOpened || !slots.Contains(slot))
                return null;

            if (!entry.Module.TryEnter())
                return null;

            entry.Module.ReShow(applyArgs);
            entry.ApplyArgs = applyArgs;
            if (slots.Remove(slot))
            {
                slots.Add(slot);
                OnFreeChanged(entry, true);
            }

            return entry.Module;
        }

        private UniTask<bool> CloseFreeByNameAsync(string guiName, bool shouldPlayExitAnim)
        {
            return CloseFreeSlotAsync(_freeSlots.FindLast(slot => slot.Entry.Registration.GUIName == guiName),
                shouldPlayExitAnim);
        }

        private UniTask<bool> CloseFreeEntryAsync(UINavigationEntry entry, bool shouldPlayExitAnim)
        {
            if (entry == null)
                return UniTask.FromResult(false);

            return CloseFreeSlotAsync(_freeSlots.FindLast(candidate => candidate.Entry == entry), shouldPlayExitAnim);
        }

        private UniTask<bool> CloseFreeAllByNameAsync(string guiName)
        {
            return CloseCollectedFreeAsync(_freeSlots.FindAll(slot => slot.Entry.Registration.GUIName == guiName));
        }

        private UniTask<bool> CloseFreeAllAsync()
        {
            return CloseCollectedFreeAsync(new List<FreeSlot>(_freeSlots));
        }

        private async UniTask<bool> CloseCollectedFreeAsync(List<FreeSlot> slots)
        {
            bool hasClosed = false;
            for (int i = slots.Count - 1; i >= 0; i--)
                hasClosed |= await CloseFreeSlotAsync(slots[i], shouldPlayExitAnim: false);

            return hasClosed;
        }

        private async UniTask<bool> CloseFreeSlotAsync(FreeSlot slot, bool shouldPlayExitAnim)
        {
            if (slot == null)
                return false;

            List<FreeSlot> slots = _freeSlots;
            if (slot.IsOpeningView)
                await slot.OpeningCompleted.Task;

            if (!slots.Remove(slot))
                return false;

            UINavigationEntry entry = slot.Entry;
            if (slot.IsVisible)
            {
                HideView(entry, shouldPlayExitAnim);
                OnFreeChanged(entry, false);
            }
            else
            {
                Discard(entry);
                slot.OpeningCompleted.TrySetResult(false);
            }

            return true;
        }

        private IEnumerable<UINavigationEntry> EnumerateVisibleFree()
        {
            foreach (FreeSlot slot in _freeSlots)
            {
                if (slot.IsVisible)
                    yield return slot.Entry;
            }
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
