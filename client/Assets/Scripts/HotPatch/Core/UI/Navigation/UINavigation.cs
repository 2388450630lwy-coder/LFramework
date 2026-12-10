using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigation
    {
        private readonly Action<List<UINavigationEntry>> _onRefreshPresentation;
        private readonly Action<List<UINavigationEntry>, List<UINavigationEntry>> _onVisibilityChanged;
        private UINavigationEntry _openingEntry;
        private List<UINavigationEntry> _entries = new();

        public List<UINavigationEntry> Entries => _entries;
        public UINavigationEntry Current => _entries.Count > 0 ? _entries[^1] : null;

        public UINavigation(Action<List<UINavigationEntry>> onRefreshPresentation,
            Action<List<UINavigationEntry>, List<UINavigationEntry>> onVisibilityChanged)
        {
            _onRefreshPresentation = onRefreshPresentation;
            _onVisibilityChanged = onVisibilityChanged;
        }

        public UINavigationEntry Find(IUIModule module)
        {
            if (_openingEntry?.Module == module)
                return _openingEntry;

            return _entries.Find(entry => entry.Module == module);
        }

        public bool IsShowing(string guiName)
        {
            return _entries.Exists(entry => entry.Route.GUIName == guiName && entry.Module.IsShown);
        }

        public async UniTask<IUIModule> OpenAsync(UINavigationEntry candidate, UINavigationMode mode)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildOpen(entries, mode, candidate),
                refreshArgs: candidate.ApplyArgs, shouldCheckTryEnter: true, shouldPlayExitAnim: false);
            UINavigationPlan plan = await ExecuteTransactionAsync(request);
            return plan?.Target?.Module;
        }

        public async UniTask<IUIModule> PopToRouteAsync(string guiName, long? entryId, Action<IUIModule> refreshArgs)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildPopToRoute(entries, guiName, entryId),
                refreshArgs: refreshArgs, shouldPlayExitAnim: true);
            UINavigationPlan plan = await ExecuteTransactionAsync(request);
            return plan?.Target?.Module;
        }

        public async UniTask<bool> BackAsync(Func<bool> isBlockedByFree)
        {
            var request = new NavigationRequest(entries =>
            {
                if (isBlockedByFree())
                    return null;

                return UINavigationPlan.BuildBack(entries);
            }, shouldPlayExitAnim: true);
            return await ExecuteTransactionAsync(request) != null;
        }

        public async UniTask<bool> CloseByRouteAsync(string guiName, bool shouldPlayExitAnim = true)
        {
            var request = new NavigationRequest(entries =>
            {
                UINavigationEntry target = entries.FindLast(entry => entry.Route.GUIName == guiName);
                if (target == null)
                    return null;

                return UINavigationPlan.BuildRemove(entries, entry => entry == target);
            }, shouldPlayExitAnim: shouldPlayExitAnim);
            return await ExecuteTransactionAsync(request) != null;
        }

        public async UniTask<bool> CloseEntryAsync(UINavigationEntry target, bool shouldPlayExitAnim = true)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, entry => entry == target),
                shouldPlayExitAnim: shouldPlayExitAnim);
            return await ExecuteTransactionAsync(request) != null;
        }

        public async UniTask<bool> CloseAllByRouteAsync(string guiName)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, entry => entry.Route.GUIName == guiName),
                shouldPlayExitAnim: false);
                
            return await ExecuteTransactionAsync(request) != null;
        }

        public async UniTask<bool> CloseAllAsync()
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, _ => true),
                shouldPlayExitAnim: false);
            return await ExecuteTransactionAsync(request) != null;
        }

        private async UniTask<UINavigationPlan> ExecuteTransactionAsync(NavigationRequest request)
        {
            UINavigationPlan plan = request.BuildPlan(_entries);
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
                    target.Module = UIManager.Instance.Reserve(target.Route);
                    if (target.Module == null)
                        return false;

                    prepared = target;
                    if (!await UIManager.Instance.LoadAsync(prepared))
                        return false;
                }
                else if (request.ShouldCheckTryEnter && target != null && !target.Module.TryEnter())
                {
                    return false;
                }

                var transition = new UINavigationTransition(plan, _entries, prepared, request.RefreshArgs);
                ApplyAndCommit(transition);
                isCommitted = true;
                CloseRemovedAndNotify(transition, request.ShouldPlayExitAnim);
                return true;
            }
            finally
            {
                _openingEntry = null;
                if (!isCommitted && prepared != null)
                    UIManager.Instance.Discard(prepared);
            }
        }

        private void ApplyAndCommit(UINavigationTransition transition)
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
                        UIManager.Instance.Show(entry);
                    else
                        entry.Module.Resume(entry.SavedState);
                }

                transition.RefreshTargetIfNeeded();
                foreach (UINavigationEntry entry in transition.Plan.Closed)
                    entry.Module.SetInputEnabled(false);

                _onRefreshPresentation(transition.Plan.Next);
            }
            catch
            {
                transition.Rollback();
                _onRefreshPresentation(_entries);
                throw;
            }

            transition.Commit();
            _entries = transition.Plan.Next;
        }

        private void CloseRemovedAndNotify(UINavigationTransition transition, bool shouldPlayExitAnim)
        {
            List<UINavigationEntry> closed = transition.Plan.Closed;
            bool shouldAnimate = shouldPlayExitAnim && closed.Count == 1;
            foreach (UINavigationEntry entry in closed)
            {
                UIManager.Instance.HideView(entry, shouldAnimate);
                if (shouldAnimate && entry.Module.IsPlayingExitAnim)
                    entry.Module.ViewTransform.SetAsLastSibling();
            }

            _onVisibilityChanged(transition.CollectShownEntries(), transition.Hidden);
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
