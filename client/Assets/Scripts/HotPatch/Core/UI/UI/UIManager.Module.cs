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
        private readonly Dictionary<IUIModule, string> _moduleNames = new();
        private readonly HashSet<string> _reservedSingletonNames = new();

        internal IUIModule Reserve(UIModuleRegistration registration)
        {
            bool isSingleton = registration.InstanceMode == UIInstanceMode.Singleton;
            if (isSingleton && !_reservedSingletonNames.Add(registration.GUIName))
            {
                GameLogger.LogWarning($"UIManager.Reserve singleton already in use. GUIName={registration.GUIName}", Channel.UI);
                return null;
            }

            IUIModule module = null;
            bool isFromPool = false, isAccepted = false;
            try
            {
                // 先探测再在 TryEnter 通过后移出池，避免进入失败时重新入池并重置定时器。
                isFromPool = TryPeekPooledModule(registration.GUIName, canReuseExitingModule: isSingleton, out module);
                if (!isFromPool)
                {
                    module = (IUIModule)Activator.CreateInstance(registration.ModuleType, registration.GUIName);
                    _moduleNames.Add(module, registration.GUIName);
                }

                if (!module.TryEnter())
                    return null;

                if (isFromPool)
                {
                    RemoveFromPool(module);
                    CancelPoolTimer(module);
                }

                isAccepted = true;
                return module;
            }
            finally
            {
                if (!isAccepted && isSingleton)
                    _reservedSingletonNames.Remove(registration.GUIName);

                if (!isAccepted && !isFromPool && module != null)
                    DisposeModule(module);
            }
        }

        internal UniTask<bool> LoadAsync(UINavigationEntry entry)
        {
            if (!_layers.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                return UniTask.FromResult(false);

            return entry.Module.LoadAsync(poolLayer);
        }

        internal void Show(UINavigationEntry entry)
        {
            if (_layers.TryGetLayer(entry.Registration.Layer, out RectTransform layer))
                entry.Module.SetParent(layer);

            entry.Module.Show(entry.ApplyArgs);
        }

        internal void HideView(UINavigationEntry entry, bool shouldPlayExitAnim)
        {
            entry.Module.HideView(shouldPlayExitAnim);
            ReleaseSingletonReservation(entry);
            RecycleToPool(entry.Module);
        }

        internal void Discard(UINavigationEntry entry)
        {
            ReleaseSingletonReservation(entry);
            DisposeModule(entry.Module);
        }

        private void ReleaseSingletonReservation(UINavigationEntry entry)
        {
            if (entry.Registration.InstanceMode == UIInstanceMode.Singleton && _moduleNames.ContainsKey(entry.Module))
                _reservedSingletonNames.Remove(entry.Registration.GUIName);
        }

        private void DisposeModule(IUIModule module)
        {
            if (!_moduleNames.Remove(module, out string guiName) || module.IsDestroyed)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.DisposeModule failed. GUIName={guiName}: {exception}", Channel.UI);
            }
        }
    }
}
