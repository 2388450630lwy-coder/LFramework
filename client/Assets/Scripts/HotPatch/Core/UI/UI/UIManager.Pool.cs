using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<string, List<IUIModule>> _pooledModules = new();
        private readonly Dictionary<IUIModule, int> _poolTimerIds = new();

        private void TryAddToPool(IUIModule module)
        {
            if (module == null || IsModuleActive(module))
                return;

            _closeCallbacks.Remove(module);
            if (module.IsDestroy)
                return;

            CancelPoolTimer(module);
            if (module.AutoDestroyTime == 0f)
            {
                DestroyPooledModule(module);
                return;
            }

            int pooledCount = AddToPoolList(module);
            module.SetParent(_layers.GetLayer(UILayerType.UIPool));
            // AutoDestroyTime < 0 时每个 Key 保留 1 份常驻池中，多例超出部分按默认时长延迟销毁。
            if (module.AutoDestroyTime < 0f && pooledCount <= 1)
                return;

            float destroyDelay = module.AutoDestroyTime < 0f ? DefaultAutoDestroyTime : module.AutoDestroyTime;
            if (TimerManager.Instance == null)
            {
                GameLogger.LogWarning($"UIManager pool timer unavailable, destroy immediately. Key={module.Name}", Channel.UI);
                DestroyPooledModule(module);
                return;
            }

            int timerId = TimerManager.Instance.AddDelay(destroyDelay, () => OnPoolExpired(module), this);
            if (timerId > 0)
                _poolTimerIds[module] = timerId;
            else
                DestroyPooledModule(module);
        }

        private bool TryPeekPooledModule(string moduleKey, bool allowPlayingExitAnim, out IUIModule module)
        {
            module = null;
            if (!_pooledModules.TryGetValue(moduleKey, out List<IUIModule> list))
                return false;

            int index = 0;
            while (index < list.Count)
            {
                IUIModule candidate = list[index];
                if (candidate.IsDestroy)
                {
                    list.RemoveAt(index);
                    CancelPoolTimer(candidate);
                    continue;
                }

                if (allowPlayingExitAnim || !candidate.IsPlayingExitAnim)
                {
                    module = candidate;
                    return true;
                }

                index++;
            }

            if (list.Count == 0)
                _pooledModules.Remove(moduleKey);

            return false;
        }

        private void TakeFromPool(IUIModule module)
        {
            RemoveFromPool(module);
            CancelPoolTimer(module);
        }

        private void CancelPoolTimer(IUIModule module)
        {
            if (module != null && _poolTimerIds.Remove(module, out int timerId))
                TimerManager.Instance?.Remove(timerId);
        }

        private void CancelAllPoolTimers()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _poolTimerIds.Clear();
        }

        private void DisposePooledModules()
        {
            foreach (List<IUIModule> list in _pooledModules.Values)
                DisposeModuleList(list);

            _pooledModules.Clear();
        }

        private void OnPoolExpired(IUIModule module)
        {
            _poolTimerIds.Remove(module);
            if (IsModuleActive(module))
            {
                GameLogger.LogError($"UIManager pool destroy skipped, module still active. Key={module.Name}", Channel.UI);
                return;
            }

            if (module.AutoDestroyTime < 0f && GetPooledCount(module.Name) <= 1)
                return;

            DestroyPooledModule(module);
        }

        private bool IsModuleActive(IUIModule module)
        {
            return module.IsShow || _activeStack.Contains(module) || _activeFreeModules.Contains(module);
        }

        private void DestroyPooledModule(IUIModule module)
        {
            RemoveFromPool(module);
            DisposeModule(module);
        }

        private int AddToPoolList(IUIModule module)
        {
            if (!_pooledModules.TryGetValue(module.Name, out List<IUIModule> list))
            {
                list = new List<IUIModule>();
                _pooledModules[module.Name] = list;
            }

            if (!list.Contains(module))
                list.Add(module);

            return list.Count;
        }

        private void RemoveFromPool(IUIModule module)
        {
            if (module == null || !_pooledModules.TryGetValue(module.Name, out List<IUIModule> list))
                return;

            list.Remove(module);
            if (list.Count == 0)
                _pooledModules.Remove(module.Name);
        }

        private int GetPooledCount(string moduleKey)
        {
            return _pooledModules.TryGetValue(moduleKey, out List<IUIModule> list) ? list.Count : 0;
        }
    }
}
