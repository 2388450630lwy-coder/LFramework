using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        private static void MoveModuleToPoolLayer(IUIModule module)
        {
            if (module == null || module.IsDestroy)
                return;

            Transform poolLayer = UILayers.Instance.GetLayer(UILayerType.UIPool);
            module.SetParent(poolLayer, module.HideMainHud);
        }

        private static UIModulePoolItem TryAddToPool(IUIModule uiModule)
        {
            if (uiModule.AutoDestroyTime < 0)
                return null;

            if (uiModule.AutoDestroyTime == 0)
            {
                OnPoolModuleDestroy(uiModule.Name);
                return null;
            }

            MoveModuleToPoolLayer(uiModule);

            if (_uiModulePoolItems.TryGetValue(uiModule.Name, out UIModulePoolItem existingItem))
            {
                UIModulePoolItem.Release(existingItem);
                _uiModulePoolItems.Remove(uiModule.Name);
            }

            UIModulePoolItem modulePoolItem = UIModulePoolItem.Get(uiModule.Name, OnPoolItemReached, uiModule.AutoDestroyTime);
            _uiModulePoolItems.Add(uiModule.Name, modulePoolItem);
            return modulePoolItem;
        }

        private static bool TryRemoveFromPool(string moduleName)
        {
            bool isRemove = _uiModulePoolItems.Remove(moduleName, out UIModulePoolItem poolItem);
            if (isRemove)
                UIModulePoolItem.Release(poolItem);

            return isRemove;
        }

        private static void OnPoolItemReached(UIModulePoolItem poolItem)
        {
            string moduleName = poolItem.ModuleName;
            if (_uiModulePoolItems.Remove(moduleName, out poolItem))
                UIModulePoolItem.Release(poolItem);

            if (IsInActivatedModuleList(moduleName))
            {
                GameLogger.LogError($"UIModuleManager pool destroy skipped, module still active. Key={moduleName}", Channel.UI);
                return;
            }

            OnPoolModuleDestroy(moduleName);
        }

        private static void OnPoolModuleDestroy(string moduleName)
        {
            if (_moduleDict.TryGetValue(moduleName, out IUIModule stackModule))
            {
                stackModule.BroadcastEvent(new UIModuleDestroyEvent(moduleName));
                return;
            }

            if (_freeUIModuleDict.TryGetValue(moduleName, out IUIModule freeModule))
            {
                freeModule.BroadcastEvent(new UIModuleDestroyEvent(moduleName));
                return;
            }

            if (!_sceneUIModuleDict.Remove(moduleName, out IUIModule sceneModule))
                return;

            try
            {
                if (!sceneModule.IsDestroy)
                    sceneModule.Dispose();
            }
            catch (Exception e)
            {
                GameLogger.LogError(
                    $"UIModuleManager.OnPoolModuleDestroy scene module failed. Key={moduleName}, Error={e}",
                    Channel.UI);
            }
        }

        public static void ClearPools()
        {
            foreach (KeyValuePair<string, UIModulePoolItem> pair in _uiModulePoolItems)
            {
                OnPoolModuleDestroy(pair.Value.ModuleName);
                UIModulePoolItem.Release(pair.Value);
            }

            _uiModulePoolItems.Clear();
        }
    }
}
