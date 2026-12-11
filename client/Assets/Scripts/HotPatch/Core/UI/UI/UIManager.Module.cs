using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<IUIModule, string> _moduleRoutes = new();
        private readonly HashSet<string> _reservedSingletonRoutes = new();

        internal IUIModule Reserve(UIRoute route)
        {
            bool isSingleton = route.InstanceMode == UIInstanceMode.Singleton;
            if (isSingleton && !_reservedSingletonRoutes.Add(route.GUIName))
            {
                GameLogger.LogWarning($"UIManager.Reserve singleton already in use. Route={route.GUIName}", Channel.UI);
                return null;
            }

            IUIModule module = null;
            bool isFromPool = false;
            bool isAccepted = false;
            try
            {
                // 先探测再在 TryEnter 通过后移出池，避免进入失败时重新入池并重置定时器。
                isFromPool = TryPeekPooledModule(route.GUIName, canReuseExitingModule: isSingleton, out module);
                if (!isFromPool)
                {
                    module = (IUIModule)Activator.CreateInstance(route.ModuleType, route.GUIName);
                    _moduleRoutes.Add(module, route.GUIName);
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
                    _reservedSingletonRoutes.Remove(route.GUIName);

                if (!isAccepted && !isFromPool && module != null)
                    DisposeModule(module);
            }
        }

        internal UniTask<bool> LoadAsync(UINavigationEntry entry)
        {
            return entry.Module.LoadAsync(_layers.GetLayer(UILayerType.UIPool));
        }

        internal void Show(UINavigationEntry entry)
        {
            entry.Module.SetParent(_layers.GetLayer(entry.Route.Layer));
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
            if (entry.Route.InstanceMode == UIInstanceMode.Singleton && _moduleRoutes.ContainsKey(entry.Module))
                _reservedSingletonRoutes.Remove(entry.Route.GUIName);
        }

        private void DisposeModule(IUIModule module)
        {
            if (!_moduleRoutes.Remove(module, out string guiName) || module.IsDestroyed)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.DisposeModule failed. Route={guiName}: {exception}", Channel.UI);
            }
        }
    }
}
