using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private UIPresentationCoordinator _presentation;
        private List<UINavigationEntry> _navigationEntries = new();
        private UINavigationEntry _openingEntry;
        private long _lastEntryId;
        private bool _isNavigationReleased;

        private UINavigationEntry CurrentNavigationEntry => _navigationEntries.Count > 0 ? _navigationEntries[^1] : null;

        private void InitializeNavigation()
        {
            _isNavigationReleased = false;
            _navigationEntries = new List<UINavigationEntry>();
            _presentation = new UIPresentationCoordinator();
            InitializeFreeSlots();
        }

        private void ReleaseNavigation()
        {
            _isNavigationReleased = true;
            _presentation?.Release();
            _presentation = null;
            
            _routes.Clear();
            ReleaseFreeSlots();

            _navigationEntries?.Clear();
            _navigationEntries = null;
            _lastEntryId = 0;
        }

        private async UniTask<IUIModule> OpenNavigationAsync(UINavigationEntry candidate, UINavigationMode mode)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildOpen(entries, mode, candidate),
                refreshArgs: candidate.ApplyArgs, shouldCheckTryEnter: true, shouldPlayExitAnim: false);
            UINavigationPlan plan = await ApplyNavigationRequestAsync(request);
            return plan?.Target?.Module;
        }

        private async UniTask<IUIModule> PopToRouteAsync(string guiName, long? entryId, Action<IUIModule> refreshArgs)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildPopToRoute(entries, guiName, entryId),
                refreshArgs: refreshArgs, shouldPlayExitAnim: true);
            UINavigationPlan plan = await ApplyNavigationRequestAsync(request);
            return plan?.Target?.Module;
        }

        private async UniTask<bool> PopAsync()
        {
            if (_presentation.BlockingFree != null)
                return false;

            var request = new NavigationRequest(entries =>
            {
                if (_presentation.BlockingFree != null)
                    return null;

                return UINavigationPlan.BuildBack(entries);
            }, shouldPlayExitAnim: true);
            return await ApplyNavigationRequestAsync(request) != null;
        }

        private async UniTask<bool> CloseNavigationByRouteAsync(string guiName, bool shouldPlayExitAnim)
        {
            var request = new NavigationRequest(entries =>
            {
                UINavigationEntry target = entries.FindLast(entry => entry.Route.GUIName == guiName);
                if (target == null)
                    return null;

                return UINavigationPlan.BuildRemove(entries, entry => entry == target);
            }, shouldPlayExitAnim: shouldPlayExitAnim);
            return await ApplyNavigationRequestAsync(request) != null;
        }

        private async UniTask<bool> CloseNavigationEntryAsync(UINavigationEntry target, bool shouldPlayExitAnim)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, entry => entry == target),
                shouldPlayExitAnim: shouldPlayExitAnim);

            return await ApplyNavigationRequestAsync(request) != null;
        }

        private async UniTask<bool> CloseNavigationAllByRouteAsync(string guiName)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, entry => entry.Route.GUIName == guiName),
                shouldPlayExitAnim: false);
            
            return await ApplyNavigationRequestAsync(request) != null;
        }

        private async UniTask<bool> CloseNavigationAllAsync()
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, _ => true),
                shouldPlayExitAnim: false);

            return await ApplyNavigationRequestAsync(request) != null;
        }

        private async UniTask<UINavigationPlan> ApplyNavigationRequestAsync(NavigationRequest request)
        {
            UINavigationPlan plan = request.BuildPlan(_navigationEntries);
            if (plan == null)
                return null;

            bool isApplied = await ApplyPlanAsync(plan, request);
            return isApplied ? plan : null;
        }

        private async UniTask<bool> ApplyPlanAsync(UINavigationPlan plan, NavigationRequest request)
        {
            UINavigationEntry prepared = null;
            bool isCommitted = false;
            try
            {
                UINavigationEntry target = plan.Target;
                if (target != null && target.Module == null)
                {
                    target.Module = Reserve(target.Route);
                    if (target.Module == null)
                        return false;

                    prepared = target;
                    if (!await LoadAsync(prepared))
                        return false;
                }
                else if (request.ShouldCheckTryEnter && target != null && !target.Module.TryEnter())
                    return false;

                var transition = new UINavigationTransition(plan, _navigationEntries, prepared, request.RefreshArgs);
                ApplyTransition(transition);
                isCommitted = true;
                HideClosedAndNotify(transition, request.ShouldPlayExitAnim);
                return true;
            }
            finally
            {
                _openingEntry = null;
                if (!isCommitted && prepared != null)
                    Discard(prepared);
            }
        }

        private void ApplyTransition(UINavigationTransition transition)
        {
            transition.CaptureStates();
            _openingEntry = transition.Prepared;
            try
            {
                foreach (UINavigationEntry entry in transition.Suspended)
                    entry.Module.Suspend();

                foreach (UINavigationEntry entry in transition.Revealed)
                {
                    if (entry == transition.Prepared)
                        Show(entry);
                    else
                        entry.Module.Resume(entry.SavedState);
                }

                transition.RefreshTargetIfNeeded();
                foreach (UINavigationEntry entry in transition.Plan.Closed)
                    entry.Module.SetInputEnabled(false);

                _presentation.Refresh(transition.Plan.Next, EnumerateVisibleFree());
            }
            catch
            {
                transition.Rollback();
                _presentation.Refresh(_navigationEntries, EnumerateVisibleFree());
                throw;
            }

            transition.Commit();
            _navigationEntries = transition.Plan.Next;
        }

        private void HideClosedAndNotify(UINavigationTransition transition, bool shouldPlayExitAnim)
        {
            List<UINavigationEntry> closed = transition.Plan.Closed;
            bool shouldAnimate = shouldPlayExitAnim && closed.Count == 1;
            foreach (UINavigationEntry entry in closed)
            {
                HideView(entry, shouldAnimate);
                if (shouldAnimate && entry.Module.IsPlayingExitAnim)
                    entry.Module.ViewTransform.SetAsLastSibling();
            }

            NotifyNavigationVisibility(transition.CollectShownEntries(), transition.Hidden);
        }

        private UINavigationEntry FindNavigationEntry(IUIModule module)
        {
            if (_openingEntry?.Module == module)
                return _openingEntry;

            return _navigationEntries.Find(entry => entry.Module == module);
        }

        private void NotifyNavigationVisibility(List<UINavigationEntry> shown, List<UINavigationEntry> hidden)
        {
            if (_isNavigationReleased)
                return;

            foreach (UINavigationEntry entry in hidden)
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Route.GUIName));

            foreach (UINavigationEntry entry in shown)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Route.GUIName));
        }

        private readonly struct NavigationRequest
        {
            public Func<List<UINavigationEntry>, UINavigationPlan> BuildPlan { get; }
            public Action<IUIModule> RefreshArgs { get; }
            public bool ShouldCheckTryEnter { get; }
            public bool ShouldPlayExitAnim { get; }

            public NavigationRequest(Func<List<UINavigationEntry>, UINavigationPlan> buildPlan,
                Action<IUIModule> refreshArgs = null, bool shouldCheckTryEnter = false, bool shouldPlayExitAnim = true)
            {
                BuildPlan = buildPlan;
                RefreshArgs = refreshArgs;
                ShouldCheckTryEnter = shouldCheckTryEnter;
                ShouldPlayExitAnim = shouldPlayExitAnim;
            }
        }
    }
}
