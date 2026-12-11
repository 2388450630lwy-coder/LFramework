using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;
using UnityEngine;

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

            if (module.AutoDestroyTime == 0f)
            {
                DisposeModule(module);
                return;
            }

            if (!_moduleNames.TryGetValue(module, out string guiName))
                return;

            if (!_pooledModules.TryGetValue(guiName, out List<IUIModule> idleList))
            {
                idleList = new List<IUIModule>();
                _pooledModules[guiName] = idleList;
            }

            idleList.Add(module);
            if (_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                module.SetParent(poolLayer);
                
            if (module.AutoDestroyTime < 0f && idleList.Count == 1)
                return;

            float destroyDelay = module.AutoDestroyTime < 0f ? DefaultAutoDestroyTime : module.AutoDestroyTime;
            SchedulePoolExpiry(module, guiName, destroyDelay);
        }

        private bool TryPeekPooledModule(string guiName, bool canReuseExitingModule, out IUIModule module)
        {
            module = null;
            if (!_pooledModules.TryGetValue(guiName, out List<IUIModule> idleList))
                return false;

            int index = 0;
            while (index < idleList.Count)
            {
                var candidate = idleList[index];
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
                _pooledModules.Remove(guiName);

            return false;
        }

        private void RemoveFromPool(IUIModule module)
        {
            if (!_moduleNames.TryGetValue(module, out string guiName))
                return;

            if (!_pooledModules.TryGetValue(guiName, out List<IUIModule> idleList))
                return;

            idleList.Remove(module);
            if (idleList.Count == 0)
                _pooledModules.Remove(guiName);
        }

        private void DestroyPooledModule(IUIModule module)
        {
            RemoveFromPool(module);
            DisposeModule(module);
        }

        private void SchedulePoolExpiry(IUIModule module, string guiName, float destroyDelay)
        {
            if (TimerManager.Instance == null)
            {
                GameLogger.LogWarning($"UIManager.RecycleToPool timer unavailable, destroying immediately. GUIName={guiName}", Channel.UI);
                DestroyPooledModule(module);
                return;
            }

            int timerId = TimerManager.Instance.AddDelay(destroyDelay, () => OnPoolExpired(module), this);
            if (timerId > 0)
                _poolTimerIds[module] = timerId;
            else
                DestroyPooledModule(module);
        }

        private void OnPoolExpired(IUIModule module)
        {
            _poolTimerIds.Remove(module);
            if (!_moduleNames.TryGetValue(module, out string guiName))
                return;

            if (module.AutoDestroyTime < 0f && _pooledModules.TryGetValue(guiName, out List<IUIModule> idleList) && idleList.Count <= 1)
                return;

            DestroyPooledModule(module);
        }

        private void CancelPoolTimer(IUIModule module)
        {
            if (_poolTimerIds.Remove(module, out int timerId))
                TimerManager.Instance?.Remove(timerId);
        }

        private void CancelAllPoolTimers()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _poolTimerIds.Clear();
        }
    }
}
