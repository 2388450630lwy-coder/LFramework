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
    public sealed partial class UIManager
    {
        private readonly Dictionary<IUIModule, UIModuleRegistration> _instances = new();
        private readonly Dictionary<IUIModule, int> _poolTimerIds = new();

        // 栈内页面和 Free 浮层共用实例池。加载前先占用单例，防止并发打开重复创建。
        private bool TryAcquireModule(UINavigationEntry entry)
        {
            UIModuleRegistration registration = entry.Registration;
            if (registration.ActiveSingleton != null)
            {
                GameLogger.LogWarning($"UIManager.TryAcquireModule singleton already in use. GUIName={registration.GUIName}", Channel.UI);
                return false;
            }

            if (registration.IsSingleton)
                registration.ActiveSingleton = entry;

            IUIModule module = null;
            bool isFromPool = false;
            try
            {
                module = FindIdleModule(registration);
                isFromPool = module != null;
                if (!isFromPool)
                {
                    module = (IUIModule)Activator.CreateInstance(registration.ModuleType, registration.GUIName);
                    _instances.Add(module, registration);
                }

                // 进入失败时保留原来的回收倒计时。
                if (!module.TryEnter())
                    return false;

                if (isFromPool)
                    RemoveFromPool(registration, module);

                entry.Module = module;
                return true;
            }
            finally
            {
                if (entry.Module == null)
                {
                    ReleaseSingleton(entry);
                    if (!isFromPool && module != null)
                        DisposeModule(module);
                }
            }
        }

        private static void ReleaseSingleton(UINavigationEntry entry)
        {
            if (entry.Registration.ActiveSingleton == entry)
                entry.Registration.ActiveSingleton = null;
        }

        private UniTask<bool> LoadModuleAsync(UINavigationEntry entry)
        {
            if (!_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                return UniTask.FromResult(false);

            return entry.Module.LoadAsync(poolLayer);
        }

        private void CloseAndRecycle(UINavigationEntry entry, bool shouldPlayExitAnim)
        {
            entry.Module.HideView(shouldPlayExitAnim);
            ReleaseSingleton(entry);
            RecycleToPool(entry);
        }

        // 未完成打开的实例尚未进入正常显示周期，直接销毁，不触发 OnHide。
        private void ReleaseUnopenedModule(UINavigationEntry entry)
        {
            ReleaseSingleton(entry);
            DisposeModule(entry.Module);
        }

        private void RecycleToPool(UINavigationEntry entry)
        {
            IUIModule module = entry.Module;
            if (module.IsDestroyed || module.AutoDestroyTime == 0f)
            {
                DisposeModule(module);
                return;
            }

            UIModuleRegistration registration = entry.Registration;
            registration.IdleModules.Add(module);
            if (_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                module.SetParent(poolLayer);

            // 负值表示常驻一个实例，额外的实例仍按默认时间回收。
            if (module.AutoDestroyTime < 0f && registration.IdleModules.Count == 1)
                return;

            float delay = module.AutoDestroyTime < 0f ? DefaultAutoDestroyTime : module.AutoDestroyTime;
            int timerId = TimerManager.Instance?.AddDelay(delay, () => OnPoolExpired(module), this) ?? 0;
            if (timerId > 0)
            {
                _poolTimerIds[module] = timerId;
                return;
            }

            GameLogger.LogWarning($"UIManager.RecycleToPool timer unavailable, destroying immediately. GUIName={registration.GUIName}", Channel.UI);
            DisposeModule(module);
        }

        private IUIModule FindIdleModule(UIModuleRegistration registration)
        {
            List<IUIModule> idle = registration.IdleModules;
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

        private void RemoveFromPool(UIModuleRegistration registration, IUIModule module)
        {
            registration.IdleModules.Remove(module);
            if (_poolTimerIds.Remove(module, out int timerId))
                TimerManager.Instance?.Remove(timerId);
        }

        private void OnPoolExpired(IUIModule module)
        {
            if (!_poolTimerIds.Remove(module))
                return;

            if (module.AutoDestroyTime < 0f && _instances[module].IdleModules.Count <= 1)
                return;

            DisposeModule(module);
        }

        private void DisposeModule(IUIModule module)
        {
            if (!_instances.Remove(module, out UIModuleRegistration registration))
                return;

            RemoveFromPool(registration, module);
            if (module.IsDestroyed)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.DisposeModule failed. GUIName={registration.GUIName}: {exception}", Channel.UI);
            }
        }

        private void CancelAllPoolTimers()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _poolTimerIds.Clear();
        }
    }
}
