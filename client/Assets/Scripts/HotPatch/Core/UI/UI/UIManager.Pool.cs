using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<string, List<IUIModule>> _pooledModules = new();
        private readonly Dictionary<IUIModule, int> _poolTimerIds = new();

        private void RecycleToPool(IUIModule module)
        {
            if (module.IsDestroyed)
                return;

            float autoDestroyTime = module.AutoDestroyTime;
            if (autoDestroyTime == 0f)
            {
                DisposeModule(module);
                return;
            }

            if (!TryAddToPoolList(module, out string routeId, out int idleCount))
                return;

            module.SetParent(_layers.GetLayer(UILayerType.UIPool));
            // AutoDestroyTime < 0 时每个路由保留 1 份常驻池中，多例超出部分按默认时长延迟销毁。
            if (autoDestroyTime < 0f && idleCount == 1)
                return;

            float destroyDelay = autoDestroyTime < 0f ? DefaultAutoDestroyTime : autoDestroyTime;
            SchedulePoolExpiry(module, routeId, destroyDelay);
        }

        private void SchedulePoolExpiry(IUIModule module, string routeId, float destroyDelay)
        {
            TimerManager timerManager = TimerManager.Instance;
            if (timerManager == null)
            {
                GameLogger.LogWarning($"UIManager.RecycleToPool timer unavailable, destroying immediately. Route={routeId}",
                    Channel.UI);
                DestroyPooledModule(module);
                return;
            }

            int timerId = timerManager.AddDelay(destroyDelay, () => OnPoolExpired(module), this);
            if (timerId > 0)
                _poolTimerIds[module] = timerId;
            else
                DestroyPooledModule(module);
        }

        private bool TryPeekPooledModule(string routeId, bool canReuseExitingModule, out IUIModule module)
        {
            module = null;
            if (!_pooledModules.TryGetValue(routeId, out List<IUIModule> idleList))
                return false;

            int index = 0;
            while (index < idleList.Count)
            {
                IUIModule candidate = idleList[index];
                if (candidate.IsDestroyed)
                {
                    idleList.RemoveAt(index);
                    CancelPoolTimer(candidate);
                    continue;
                }

                if (canReuseExitingModule || !candidate.IsPlayingExitAnim)
                {
                    module = candidate;
                    return true;
                }

                index++;
            }

            if (idleList.Count == 0)
                _pooledModules.Remove(routeId);

            return false;
        }

        private void CommitTakeFromPool(IUIModule module)
        {
            RemoveFromPool(module);
            CancelPoolTimer(module);
        }

        private void CancelAllPoolTimers()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _poolTimerIds.Clear();
        }

        private void OnPoolExpired(IUIModule module)
        {
            _poolTimerIds.Remove(module);
            if (!_moduleRoutes.TryGetValue(module, out string routeId))
                return;

            if (module.AutoDestroyTime < 0f
                && _pooledModules.TryGetValue(routeId, out List<IUIModule> idleList)
                && idleList.Count <= 1)
            {
                return;
            }

            DestroyPooledModule(module);
        }

        private void DestroyPooledModule(IUIModule module)
        {
            RemoveFromPool(module);
            DisposeModule(module);
        }

        private void CancelPoolTimer(IUIModule module)
        {
            if (_poolTimerIds.Remove(module, out int timerId))
                TimerManager.Instance?.Remove(timerId);
        }

        private bool TryAddToPoolList(IUIModule module, out string routeId, out int idleCount)
        {
            idleCount = 0;
            if (!_moduleRoutes.TryGetValue(module, out routeId))
                return false;

            if (!_pooledModules.TryGetValue(routeId, out List<IUIModule> idleList))
            {
                idleList = new List<IUIModule>();
                _pooledModules[routeId] = idleList;
            }

            idleList.Add(module);
            idleCount = idleList.Count;
            return true;
        }

        private void RemoveFromPool(IUIModule module)
        {
            if (!_moduleRoutes.TryGetValue(module, out string routeId))
                return;

            if (!_pooledModules.TryGetValue(routeId, out List<IUIModule> idleList))
                return;

            idleList.Remove(module);
            if (idleList.Count == 0)
                _pooledModules.Remove(routeId);
        }
    }
}
