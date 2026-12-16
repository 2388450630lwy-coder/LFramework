using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        // 处理中的请求保留在队首，生命周期回调里发起的导航排在它之后。
        private readonly Queue<NavigationRequest> _navigationRequests = new();
        private List<UINavigationEntry> _navigationEntries = new();
        private UINavigationEntry _openingEntry;
        private long _lastEntryId;
        private bool _isNavigationReleased;

        private void InitializeNavigation()
        {
            _isNavigationReleased = false;
            _navigationEntries.Clear();
            _freeEntries.Clear();
        }

        private void ReleaseNavigation()
        {
            _isNavigationReleased = true;
            _registrations.Clear();
            while (_navigationRequests.Count > 0)
            {
                NavigationRequest request = _navigationRequests.Dequeue();
                request.IsCanceled = true;
                request.Completion.TrySetResult(null);
            }

            ReleaseDisplayState();
            _freeEntries.Clear();
            _navigationEntries.Clear();
            _lastEntryId = 0;
        }

        private async UniTask<IUIModule> PopAsync()
        {
            if (BlockingOverlay != null)
                return null;

            var request = new NavigationRequest(BuildBackPlan);
            UINavigationPlan plan = await EnqueueNavigationAsync(request);
            return plan?.TopEntry?.Module;
        }

        private UINavigationPlan BuildBackPlan(List<UINavigationEntry> entries)
        {
            // 请求排队时可能新开了阻挡返回的浮层，执行时以当前栈为准。
            if (BlockingOverlay != null)
                return null;

            if (entries.Count > 0 && entries[^1].Module.TryHandleBack())
                return null;

            return UINavigationPlan.BuildBack(entries);
        }

        private async UniTask<bool> CloseNavigationAsync(Predicate<UINavigationEntry> matches, bool shouldPlayExitAnim,
            bool lastOnly = false)
        {
            var request = new NavigationRequest(entries => UINavigationPlan.BuildRemove(entries, matches, lastOnly),
                shouldPlayExitAnim: shouldPlayExitAnim);
            return await EnqueueNavigationAsync(request) != null;
        }

        private UniTask<UINavigationPlan> EnqueueNavigationAsync(NavigationRequest request)
        {
            if (_isNavigationReleased)
                return UniTask.FromResult<UINavigationPlan>(null);

            _navigationRequests.Enqueue(request);
            if (_navigationRequests.Count == 1)
                ProcessNavigationRequestsAsync().Forget();

            return request.Completion.Task;
        }

        private async UniTask ProcessNavigationRequestsAsync()
        {
            while (_navigationRequests.Count > 0)
            {
                NavigationRequest request = _navigationRequests.Peek();
                try
                {
                    UINavigationPlan plan = request.IsCanceled ? null : request.BuildPlan(_navigationEntries);
                    bool isApplied = plan != null && await ApplyPlanAsync(plan, request);
                    request.Completion.TrySetResult(isApplied ? plan : null);
                }
                catch (Exception exception)
                {
                    request.Completion.TrySetException(exception);
                }

                // 完成回调可能释放了整个 UIManager，此时队列已被清空或重建。
                if (_navigationRequests.Count == 0 || _navigationRequests.Peek() != request)
                    return;

                _navigationRequests.Dequeue();
            }
        }

        /// <summary>
        /// 先准备目标实例，再切换可见页面并提交新栈，最后回收已关闭的页面并通知业务层。
        /// 提交前失败时恢复原栈，只释放本次新取得的实例。
        /// </summary>
        private async UniTask<bool> ApplyPlanAsync(UINavigationPlan plan, NavigationRequest request)
        {
            UINavigationEntry newEntry = null;
            bool isCommitted = false;
            try
            {
                UINavigationEntry target = plan.TopEntry;
                if (target is { Module: null })
                {
                    if (!TryAcquireModule(target))
                        return false;

                    newEntry = target;
                    bool isLoaded = await LoadModuleAsync(newEntry);
                    if (!isLoaded || request.IsCanceled)
                        return false;
                }
                else if (request.IsOpenRequest && target != null && !target.Module.TryEnter())
                {
                    return false;
                }

                var transition = new UINavigationTransition(plan, _navigationEntries, newEntry);

                // OnShow 中允许关闭自己，此时新页面还没写入导航栈。
                _openingEntry = newEntry;
                CommitTransition(transition, request.RefreshArgs);
                isCommitted = true;

                // 关闭和通知可能触发新请求，必须等新栈和遮罩都生效后再执行。
                HideClosedAndNotify(transition, request.ShouldPlayExitAnim);
                return true;
            }
            finally
            {
                _openingEntry = null;
                if (!isCommitted && newEntry != null)
                    ReleaseUnopenedModule(newEntry);
            }
        }

        private void CommitTransition(UINavigationTransition transition, Action<IUIModule> applyArgs)
        {
            List<UINavigationEntry> previousEntries = _navigationEntries;
            try
            {
                transition.Apply(_layers, applyArgs);
                _navigationEntries = transition.Plan.NextStack;
                RefreshDisplayState();
            }
            catch
            {
                transition.Rollback();
                _navigationEntries = previousEntries;
                RefreshDisplayState();
                throw;
            }

            transition.CommitRefresh();
        }

        private void HideClosedAndNotify(UINavigationTransition transition, bool shouldPlayExitAnim)
        {
            List<UINavigationEntry> closed = transition.Plan.ClosedEntries;
            bool shouldAnimate = shouldPlayExitAnim && closed.Count == 1;
            foreach (UINavigationEntry entry in closed)
            {
                CloseAndRecycle(entry, shouldAnimate);
                if (shouldAnimate && entry.Module.IsPlayingExitAnim)
                    entry.Module.ViewTransform.SetAsLastSibling();
            }

            if (_isNavigationReleased)
                return;

            foreach (UINavigationEntry entry in transition.Hidden)
                EventManager.Instance?.BroadcastEvent(new UIModuleHiddenEvent(entry.Registration.GUIName));

            foreach (UINavigationEntry entry in transition.Shown)
                EventManager.Instance?.BroadcastEvent(new UIModuleShownEvent(entry.Registration.GUIName));
        }

        private UINavigationEntry FindNavigationEntry(IUIModule module)
        {
            if (_openingEntry?.Module == module)
                return _openingEntry;

            return _navigationEntries.Find(entry => entry.Module == module);
        }

        // 排队时只保存操作和参数。实际执行时，前一个请求可能已经改变了返回目标或单例状态。
        private sealed class NavigationRequest
        {
            public UniTaskCompletionSource<UINavigationPlan> Completion { get; } = new();
            public bool IsCanceled { get; set; }
            public Func<List<UINavigationEntry>, UINavigationPlan> BuildPlan { get; }
            public Action<IUIModule> RefreshArgs { get; }
            public UINavigationEntry Candidate { get; }
            public bool IsOpenRequest => Candidate != null;
            public bool ShouldPlayExitAnim { get; }

            public NavigationRequest(Func<List<UINavigationEntry>, UINavigationPlan> buildPlan,
                Action<IUIModule> refreshArgs = null, UINavigationEntry candidate = null,
                bool shouldPlayExitAnim = true)
            {
                BuildPlan = buildPlan;
                RefreshArgs = candidate?.ApplyArgs ?? refreshArgs;
                Candidate = candidate;
                ShouldPlayExitAnim = shouldPlayExitAnim;
            }
        }
    }
}
