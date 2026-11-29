using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<IUIModule, int> _poolTimerIds = new();

        private void TryAddToPool(IUIModule module)
        {
            if (module == null || module.IsDestroy || module.AutoDestroyTime < 0f)
                return;

            CancelPoolTimer(module);
            if (module.AutoDestroyTime == 0f)
            {
                DestroyPooledModule(module);
                return;
            }

            module.SetParent(_layers.GetLayer(UILayerType.UIPool));
            if (TimerManager.Instance == null)
            {
                GameLogger.LogWarning($"UIManager pool timer unavailable, destroy immediately. Key={module.Name}", Channel.UI);
                DestroyPooledModule(module);
                return;
            }

            int timerId = TimerManager.Instance.AddDelay(module.AutoDestroyTime, () => OnPoolExpired(module), this);
            if (timerId > 0)
                _poolTimerIds[module] = timerId;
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

        private void OnPoolExpired(IUIModule module)
        {
            _poolTimerIds.Remove(module);
            if (module.IsShow || _activeStack.Contains(module))
            {
                GameLogger.LogError($"UIManager pool destroy skipped, module still active. Key={module.Name}", Channel.UI);
                return;
            }

            DestroyPooledModule(module);
        }

        private void DestroyPooledModule(IUIModule module)
        {
            if (module == null)
                return;

            if (_stackModules.TryGetValue(module.Name, out IUIModule stackModule) && ReferenceEquals(stackModule, module))
                _stackModules.Remove(module.Name);
            else if (_freeModules.TryGetValue(module.Name, out IUIModule freeModule) && ReferenceEquals(freeModule, module))
                _freeModules.Remove(module.Name);

            if (!module.IsDestroy)
                DisposeModule(module.Name, module);
        }
    }
}
