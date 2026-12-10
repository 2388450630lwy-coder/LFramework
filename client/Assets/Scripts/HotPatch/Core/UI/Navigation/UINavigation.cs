using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigation
    {
        private readonly SemaphoreSlim _gate = new(1, 1);
        private readonly CancellationToken _lifetime;
        private readonly Action<List<UINavigationEntry>> _refreshPresentation;
        private readonly Action<List<UINavigationEntry>, List<UINavigationEntry>> _onVisibilityChanged;
        private UINavigationEntry _openingEntry;
        private List<UINavigationEntry> _entries = new();

        public List<UINavigationEntry> Entries => _entries;
        public UINavigationEntry Current => _entries.Count > 0 ? _entries[^1] : null;

        public UINavigation(CancellationToken lifetime, Action<List<UINavigationEntry>> refreshPresentation,
            Action<List<UINavigationEntry>, List<UINavigationEntry>> onVisibilityChanged)
        {
            _lifetime = lifetime;
            _refreshPresentation = refreshPresentation;
            _onVisibilityChanged = onVisibilityChanged;
        }

        public UINavigationEntry Find(IUIModule module)
        {
            if (_openingEntry?.Module == module)
                return _openingEntry;

            return _entries.Find(entry => entry.Module == module);
        }

        public bool IsShowing(string routeId)
        {
            return _entries.Exists(entry => entry.Route.Id == routeId && entry.Module.IsShown);
        }

        public async UniTask<IUIModule> OpenAsync(UINavigationEntry candidate, UINavigationMode mode,
            CancellationToken cancellationToken)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildOpen(entries, mode, candidate),
                refreshArgs: candidate.ApplyArgs, shouldCheckTryEnter: true, shouldPlayExitAnim: false);
            UINavigationPlan plan = await ExecuteTransactionAsync(request, cancellationToken);
            return plan?.Target?.Module;
        }

        public async UniTask<IUIModule> PopToRouteAsync(string routeId, Action<IUIModule> refreshArgs,
            CancellationToken cancellationToken)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildPopToRoute(entries, routeId),
                refreshArgs: refreshArgs, shouldPlayExitAnim: true);
            UINavigationPlan plan = await ExecuteTransactionAsync(request, cancellationToken);
            return plan?.Target?.Module;
        }

        public async UniTask<IUIModule> PopToEntryAsync(long entryId, CancellationToken cancellationToken)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildPopToEntry(entries, entryId),
                shouldPlayExitAnim: true);
            UINavigationPlan plan = await ExecuteTransactionAsync(request, cancellationToken);
            return plan?.Target?.Module;
        }

        public async UniTask<bool> BackAsync(Func<bool> isBlockedByOverlay, CancellationToken cancellationToken)
        {
            var request = new NavigationRequest(
                entries => isBlockedByOverlay() ? null : UINavigationPlan.BuildBack(entries),
                shouldPlayExitAnim: true);
            return await ExecuteTransactionAsync(request, cancellationToken) != null;
        }

        public async UniTask<bool> CloseByRouteAsync(string routeId, bool shouldPlayExitAnim = true)
        {
            var request = new NavigationRequest(entries =>
            {
                UINavigationEntry target = entries.FindLast(entry => entry.Route.Id == routeId);
                return target != null ? UINavigationPlan.BuildRemove(entries, entry => entry == target) : null;
            }, shouldPlayExitAnim: shouldPlayExitAnim);
            return await ExecuteTransactionAsync(request, default) != null;
        }

        public async UniTask<bool> CloseEntryAsync(UINavigationEntry target, bool shouldPlayExitAnim = true)
        {
            var request = new NavigationRequest(
                entries => UINavigationPlan.BuildRemove(entries, entry => entry == target),
                shouldPlayExitAnim: shouldPlayExitAnim);
            return await ExecuteTransactionAsync(request, default) != null;
        }

        public async UniTask<bool> CloseAllByRouteAsync(string routeId)
        {
            var request = new NavigationRequest(
                entries => UINavigationPlan.BuildRemove(entries, entry => entry.Route.Id == routeId),
                shouldPlayExitAnim: false);
            return await ExecuteTransactionAsync(request, default) != null;
        }

        public async UniTask<bool> CloseAllAsync()
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, _ => true),
                shouldPlayExitAnim: false);
            return await ExecuteTransactionAsync(request, default) != null;
        }

        private async UniTask<UINavigationPlan> ExecuteTransactionAsync(NavigationRequest request,
            CancellationToken cancellationToken)
        {
            using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetime,
                cancellationToken);
            CancellationToken token = linkedCts.Token;
            bool hasLock = false;
            try
            {
                await _gate.WaitAsync(token);
                hasLock = true;

                UINavigationPlan plan = request.BuildPlan(_entries);
                if (plan == null)
                    return null;

                bool isApplied = await ApplyPlanAsync(plan, request, token);
                return isApplied ? plan : null;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return null;
            }
            finally
            {
                if (hasLock)
                    _gate.Release();
            }
        }

        private async UniTask<bool> ApplyPlanAsync(UINavigationPlan plan, NavigationRequest request,
            CancellationToken token)
        {
            UINavigationEntry prepared = null;
            bool isCommitted = false;
            UIManager manager = UIManager.Instance;
            try
            {
                token.ThrowIfCancellationRequested();
                UINavigationEntry target = plan.Target;
                if (target != null && target.Module == null)
                {
                    target.Module = manager.Reserve(target.Route);
                    if (target.Module == null)
                        return false;

                    prepared = target;
                    if (!await manager.PrepareAsync(prepared, token))
                        return false;
                }
                else if (request.ShouldCheckTryEnter && target != null && !target.Module.TryEnter())
                {
                    return false;
                }

                token.ThrowIfCancellationRequested();
                var transition = new UINavigationTransition(plan, _entries, prepared, request.RefreshArgs);

                ApplyAndCommit(transition, manager, token);
                isCommitted = true;
                CloseRemovedAndNotify(transition, manager, request.ShouldPlayExitAnim);
                return true;
            }
            finally
            {
                _openingEntry = null;
                if (!isCommitted && prepared != null)
                    manager.Discard(prepared);
            }
        }

        private void ApplyAndCommit(UINavigationTransition transition, UIManager manager, CancellationToken token)
        {
            transition.CaptureStates();
            _openingEntry = transition.Prepared;
            try
            {
                foreach (UINavigationEntry entry in transition.Suspended)
                    entry.Module.SuspendView();

                foreach (UINavigationEntry entry in transition.Revealed)
                {
                    if (entry == transition.Prepared)
                        manager.OpenView(entry);
                    else
                        entry.Module.ResumeView(entry.SavedState);
                }

                transition.RefreshTargetIfNeeded();
                token.ThrowIfCancellationRequested();

                foreach (UINavigationEntry entry in transition.Plan.Closed)
                    entry.Module.SetInputEnabled(false);

                _refreshPresentation(transition.Plan.Next);
                token.ThrowIfCancellationRequested();
            }
            catch
            {
                if (!_lifetime.IsCancellationRequested)
                {
                    transition.Rollback();
                    _refreshPresentation(_entries);
                }

                throw;
            }

            transition.Commit();
            _entries = transition.Plan.Next;
        }

        private void CloseRemovedAndNotify(UINavigationTransition transition, UIManager manager,
            bool shouldPlayExitAnim)
        {
            List<UINavigationEntry> closed = transition.Plan.Closed;
            bool shouldAnimate = shouldPlayExitAnim && closed.Count == 1;
            foreach (UINavigationEntry entry in closed)
            {
                manager.CloseView(entry, shouldAnimate);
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
