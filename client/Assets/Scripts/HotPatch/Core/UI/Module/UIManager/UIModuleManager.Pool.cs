using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public static partial class UIModuleManager
    {
        public static void ClearPools()
        {
            foreach (KeyValuePair<string, UIModulePoolItem> pair in _uiModulePoolItems)
            {
                OnPoolModuleDestroy(pair.Value.ModuleName);
                UIModulePoolItem.Release(pair.Value);
            }

            _uiModulePoolItems.Clear();
        }

        private static void MoveModuleToPoolLayer(IUIModule module)
        {
            if (module == null || module.IsDestroy)
                return;

            Transform poolLayer = UILayers.Instance.GetLayer(UILayerType.UIPool);
            module.SetParent(poolLayer, module.HideMainHud);
        }

        private static UIModulePoolItem TryAddToPool(IUIModule uiModule)
        {
            if (uiModule.AutoDestroyTime < 0f)
                return null;

            if (uiModule.AutoDestroyTime == 0f)
            {
                OnPoolModuleDestroy(uiModule.Name);
                return null;
            }

            MoveModuleToPoolLayer(uiModule);

            if (_uiModulePoolItems.Remove(uiModule.Name, out UIModulePoolItem existingItem))
                UIModulePoolItem.Release(existingItem);

            UIModulePoolItem modulePoolItem = UIModulePoolItem.Get(uiModule.Name, OnPoolItemReached, uiModule.AutoDestroyTime);
            _uiModulePoolItems.Add(uiModule.Name, modulePoolItem);
            return modulePoolItem;
        }

        private static bool TryRemoveFromPool(string moduleName)
        {
            bool isRemoved = _uiModulePoolItems.Remove(moduleName, out UIModulePoolItem poolItem);
            if (isRemoved)
                UIModulePoolItem.Release(poolItem);

            return isRemoved;
        }

        private static void OnPoolItemReached(UIModulePoolItem poolItem)
        {
            string moduleName = poolItem.ModuleName;
            if (_uiModulePoolItems.Remove(moduleName, out poolItem))
                UIModulePoolItem.Release(poolItem);

            if (!string.IsNullOrEmpty(moduleName) && _activatedModuleNames.Contains(moduleName))
            {
                GameLogger.LogError($"UIModuleManager pool destroy skipped, module still active. Key={moduleName}", Channel.UI);
                return;
            }

            OnPoolModuleDestroy(moduleName);
        }

        private static void OnPoolModuleDestroy(string moduleName)
        {
            if (_moduleDict.Remove(moduleName, out IUIModule module)
                || _freeUIModuleDict.Remove(moduleName, out module)
                || _sceneUIModuleDict.Remove(moduleName, out module))
            {
                if (!module.IsDestroy)
                    DisposeModule(moduleName, module);
            }
        }
    }
}
