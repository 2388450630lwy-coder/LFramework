using System;
using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly Dictionary<string, IUIModule> _stackModules = new();
        private readonly Dictionary<string, IUIModule> _freeModules = new();
        private readonly List<IUIModule> _activeStack = new();
        private readonly Dictionary<string, List<string>> _openCoverVisibleByModule = new();
        private readonly List<string> _openCoverScratch = new();
        private readonly List<IUIModule> _closeScratch = new();

        private IUIModule _closingModule;

        public void Close(string moduleKey)
        {
            if (!_stackModules.TryGetValue(moduleKey, out IUIModule module))
            {
                GameLogger.LogWarning($"UIManager.Close failed, module not open. Key={moduleKey}", Channel.UI);
                return;
            }

            if (!_activeStack.Remove(module) || module.IsDestroy)
                return;

            HideModule(module, playExitAnim: true);
            TryAddToPool(module);
            RestoreStackAfterClose(moduleKey);
        }

        public void CloseAll()
        {
            CloseAllInternal(clearStack: true, recycle: true);
        }

        public void CloseFree(string moduleKey)
        {
            if (!_freeModules.TryGetValue(moduleKey, out IUIModule module))
                return;

            HideModule(module, playExitAnim: true);
            TryAddToPool(module);
        }

        internal void OnModuleSelfHide(IUIModule module)
        {
            if (module == null || ReferenceEquals(module, _closingModule))
                return;

            if (_stackModules.TryGetValue(module.Name, out IUIModule stackModule)
                && ReferenceEquals(stackModule, module))
            {
                _activeStack.Remove(stackModule);
                TryAddToPool(stackModule);
                RestoreStackAfterClose(module.Name);
            }
            else if (_freeModules.TryGetValue(module.Name, out IUIModule freeModule)
                && ReferenceEquals(freeModule, module))
            {
                TryAddToPool(freeModule);
            }
        }

        private IUIModule OpenStack(string moduleKey, bool isClearActivates)
        {
            if (!TryGetOrCreateModule(_stackModules, moduleKey,
                out IUIModule module, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIManager.Open failed, module not registered. Key={moduleKey}", Channel.UI);
                return null;
            }

            if (!module.TryEnter())
                return null;

            _activeStack.Remove(module);
            if (isClearActivates)
            {
                CloseAllInternal(clearStack: true, recycle: true);
            }
            else
            {
                RememberOpenCoverVisible(module.Name);
                CloseAllInternal(clearStack: false, recycle: false);
            }

            module.SetParent(_layers.GetLayer(registration.Layer));
            _activeStack.Add(module);
            CancelPoolTimer(module);
            return module;
        }

        private IUIModule OpenAboveStack(string moduleKey, UILayerType? layer)
        {
            if (!TryGetOrCreateModule(_stackModules, moduleKey,
                out IUIModule module, out ModuleRegistration registration))
            {
                GameLogger.LogError($"UIManager.OpenAbove failed, module not registered. Key={moduleKey}", Channel.UI);
                return null;
            }

            if (!module.TryEnter())
                return null;

            module.SetParent(_layers.GetLayer(layer ?? registration.Layer));
            _activeStack.Remove(module);
            _activeStack.Add(module);
            CancelPoolTimer(module);
            return module;
        }

        private IUIModule OpenFreeModule(string moduleKey, UILayerType layer)
        {
            if (!TryGetOrCreateModule(_freeModules, moduleKey, out IUIModule module, out _))
            {
                GameLogger.LogError($"UIManager.OpenFree failed, module not registered. Key={moduleKey}", Channel.UI);
                return null;
            }

            if (!module.TryEnter())
                return null;

            module.SetParent(_layers.GetLayer(layer));
            CancelPoolTimer(module);
            return module;
        }

        private bool TryGetOrCreateModule(Dictionary<string, IUIModule> cache, string moduleKey,
            out IUIModule module, out ModuleRegistration registration)
        {
            module = null;
            if (!_registrations.TryGetValue(moduleKey, out registration))
                return false;

            if (cache.TryGetValue(moduleKey, out module) && module != null && !module.IsDestroy)
                return true;

            module = Activator.CreateInstance(registration.ModuleType, moduleKey) as IUIModule;
            cache[moduleKey] = module;
            return module != null;
        }

        private void HideModule(IUIModule module, bool playExitAnim)
        {
            IUIModule previous = _closingModule;
            _closingModule = module;
            try
            {
                if (playExitAnim)
                    module.Hide();
                else
                    module.HideImmediately();
            }
            finally
            {
                _closingModule = previous;
            }
        }

        private void CloseAllInternal(bool clearStack, bool recycle)
        {
            _closeScratch.Clear();
            _closeScratch.AddRange(_activeStack);

            for (int i = 0; i < _closeScratch.Count; i++)
            {
                IUIModule module = _closeScratch[i];
                try
                {
                    HideModule(module, playExitAnim: false);
                }
                catch (Exception exception)
                {
                    GameLogger.LogError($"UIManager.CloseAll HideImmediately failed. Key={module.Name}, Error={exception}", Channel.UI);
                }

                if (recycle && !module.IsDestroy)
                    TryAddToPool(module);
            }

            _closeScratch.Clear();
            if (clearStack)
            {
                _activeStack.Clear();
                _openCoverVisibleByModule.Clear();
            }
        }

        private void DisposeAllModules()
        {
            DisposeModuleDictionary(_stackModules);
            DisposeModuleDictionary(_freeModules);
            _activeStack.Clear();
            _openCoverVisibleByModule.Clear();
            _openCoverScratch.Clear();
            _closeScratch.Clear();
        }

        private static void DisposeModuleDictionary(Dictionary<string, IUIModule> modules)
        {
            foreach (KeyValuePair<string, IUIModule> pair in modules)
                DisposeModule(pair.Key, pair.Value);

            modules.Clear();
        }

        private static void DisposeModule(string moduleName, IUIModule module)
        {
            if (module == null)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.Dispose failed. Module={moduleName}, Error={exception}", Channel.UI);
            }
        }

        private void RestoreStackAfterClose(string closingModuleName)
        {
            if (TryRestoreOpenCoverVisible(closingModuleName))
                return;

            IUIModule nextModule = GetValidStackTopModule();
            if (nextModule != null && !nextModule.IsShow)
                nextModule.RestoreShow();
        }

        /// <summary>Open 会先隐藏栈内界面；记下当时仍 IsShow 的模块，关闭该界面时恢复。</summary>
        private void RememberOpenCoverVisible(string openingModuleName)
        {
            _openCoverScratch.Clear();
            for (int i = 0; i < _activeStack.Count; i++)
            {
                IUIModule module = _activeStack[i];
                if (module != null && !module.IsDestroy && module.IsShow)
                    _openCoverScratch.Add(module.Name);
            }

            if (string.IsNullOrEmpty(openingModuleName) || _openCoverScratch.Count == 0)
                return;

            if (!_openCoverVisibleByModule.TryGetValue(openingModuleName, out List<string> stored))
            {
                stored = new List<string>(_openCoverScratch.Count);
                _openCoverVisibleByModule[openingModuleName] = stored;
            }
            else
            {
                stored.Clear();
            }

            stored.AddRange(_openCoverScratch);
        }

        private bool TryRestoreOpenCoverVisible(string closingModuleName)
        {
            if (string.IsNullOrEmpty(closingModuleName)
                || !_openCoverVisibleByModule.Remove(closingModuleName, out List<string> names))
            {
                return false;
            }

            int restoredCount = 0;
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                if (!IsInActiveStack(name))
                    continue;

                if (!_stackModules.TryGetValue(name, out IUIModule module) || module == null || module.IsDestroy)
                    continue;

                if (!module.IsShow)
                {
                    module.RestoreShow();
                    if (module.IsShow && !module.IsDestroy)
                        restoredCount++;
                }
            }

            return restoredCount > 0;
        }

        private IUIModule GetValidStackTopModule()
        {
            while (_activeStack.Count > 0)
            {
                int lastIndex = _activeStack.Count - 1;
                IUIModule topModule = _activeStack[lastIndex];
                if (topModule == null || topModule.IsDestroy)
                {
                    _activeStack.RemoveAt(lastIndex);
                    continue;
                }

                return topModule;
            }

            return null;
        }

        private bool IsInActiveStack(string moduleName)
        {
            for (int i = 0; i < _activeStack.Count; i++)
            {
                if (_activeStack[i] != null && _activeStack[i].Name == moduleName)
                    return true;
            }

            return false;
        }
    }
}
