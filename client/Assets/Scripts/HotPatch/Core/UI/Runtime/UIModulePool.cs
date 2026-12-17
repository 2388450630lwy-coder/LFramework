using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core
{
    internal sealed class UIModulePool
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        public const float DefaultAutoDestroyTime = 15f;
#else
        public const float DefaultAutoDestroyTime = 20f;
#endif

        private readonly UILayers _layers;
        private readonly UIDisplay _display;
        private readonly Dictionary<UIModuleRegistration, UIEntry> _singletons = new();
        private readonly Dictionary<UIModuleRegistration, List<IUIModule>> _idle = new();
        private readonly Dictionary<IUIModule, UIModuleRegistration> _instances = new();
        private readonly Dictionary<IUIModule, int> _poolTimerIds = new();

        public UIModulePool(UILayers layers, UIDisplay display)
        {
            _layers = layers;
            _display = display;
        }

        // 加载前占用单例，防止并发创建。
        public bool TryAcquire(UIEntry entry, IUIData data)
        {
            UIModuleRegistration registration = entry.Registration;
            if (registration.IsSingleton && !_singletons.TryAdd(registration, entry))
                return false;

            IUIModule created = null;
            try
            {
                var idle = FindIdleModule(registration);
                if (idle == null)
                    created = CreateModule(registration);

                var module = idle ?? created;
                if (!module.TryEnter(data))
                    return false;

                // 进入失败时保留原回收倒计时。
                if (idle != null)
                    RemoveFromPool(registration, idle);

                entry.Module = module;
                return true;
            }
            finally
            {
                if (entry.Module == null)
                {
                    ReleaseSingleton(entry);
                    if (created != null)
                        DisposeModule(created);
                }
            }
        }

        public UniTask<bool> LoadAsync(UIEntry entry)
        {
            if (!_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                return UniTask.FromResult(false);

            return entry.Module.LoadAsync(poolLayer);
        }

        public void CloseAndRecycle(UIEntry entry, bool shouldPlayExitAnim)
        {
            if (!entry.Module.IsDestroyed)
            {
                _display.BlockInput(entry.Module);
                entry.Module.Close(shouldPlayExitAnim);
            }

            ReleaseSingleton(entry);
            Recycle(entry);
        }

        public void ReleaseUnopened(UIEntry entry)
        {
            ReleaseSingleton(entry);
            DisposeModule(entry.Module);
        }

        public void Clear()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _poolTimerIds.Clear();
            _singletons.Clear();
            foreach (IUIModule module in new List<IUIModule>(_instances.Keys))
                DisposeModule(module);

            _idle.Clear();
        }

        private IUIModule CreateModule(UIModuleRegistration registration)
        {
            var module = (IUIModule)Activator.CreateInstance(registration.ModuleType, registration.GUIName);
            _instances.Add(module, registration);
            return module;
        }

        private void ReleaseSingleton(UIEntry entry)
        {
            if (_singletons.TryGetValue(entry.Registration, out var active) && active == entry)
                _singletons.Remove(entry.Registration);
        }

        private IUIModule FindIdleModule(UIModuleRegistration registration)
        {
            if (!_idle.TryGetValue(registration, out var idle))
                return null;

            for (int i = 0; i < idle.Count; i++)
            {
                IUIModule module = idle[i];
                if (module.IsDestroyed)
                {
                    DisposeModule(module);
                    i--;
                    continue;
                }

                if (registration.IsSingleton || !module.IsPlayingExitAnim)
                    return module;
            }

            return null;
        }

        private void Recycle(UIEntry entry)
        {
            IUIModule module = entry.Module;
            if (module.IsDestroyed || module.AutoDestroyTime == 0f)
            {
                DisposeModule(module);
                return;
            }

            UIModuleRegistration registration = entry.Registration;
            if (!_idle.TryGetValue(registration, out var idle))
            {
                idle = new List<IUIModule>();
                _idle.Add(registration, idle);
            }

            idle.Add(module);
            if (_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                module.SetParent(poolLayer);

            bool shouldKeepOne = module.AutoDestroyTime < 0f;
            if (shouldKeepOne && idle.Count == 1)
                return;

            float delay = shouldKeepOne ? DefaultAutoDestroyTime : module.AutoDestroyTime;
            int timerId = TimerManager.Instance?.AddDelay(delay, () => OnPoolExpired(module), this) ?? 0;
            if (timerId > 0)
            {
                _poolTimerIds[module] = timerId;
                return;
            }

            GameLogger.LogWarning($"UIModulePool.Recycle no timer, destroying now. GUIName={registration.GUIName}",
                Channel.UI);
            DisposeModule(module);
        }

        private void RemoveFromPool(UIModuleRegistration registration, IUIModule module)
        {
            if (_idle.TryGetValue(registration, out var idle))
                idle.Remove(module);

            if (_poolTimerIds.Remove(module, out int timerId))
                TimerManager.Instance?.Remove(timerId);
        }

        private void OnPoolExpired(IUIModule module)
        {
            if (!_poolTimerIds.Remove(module))
                return;

            // 计时期间其他实例可能已被取走。
            if (module.AutoDestroyTime < 0f)
            {
                var registration = _instances[module];
                if (!_idle.TryGetValue(registration, out var idle) || idle.Count <= 1)
                    return;
            }

            DisposeModule(module);
        }

        private void DisposeModule(IUIModule module)
        {
            if (!_instances.Remove(module, out UIModuleRegistration registration))
                return;

            RemoveFromPool(registration, module);
            _display.RestoreInput(module);
            if (module.IsDestroyed)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIModulePool.DisposeModule failed. GUIName={registration.GUIName}: {exception}", Channel.UI);
            }
        }
    }
}
