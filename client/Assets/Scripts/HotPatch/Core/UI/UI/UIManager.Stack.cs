using System;
using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private readonly List<IUIModule> _activeStack = new();
        private readonly List<IUIModule> _activeFreeModules = new();
        private readonly Dictionary<IUIModule, List<IUIModule>> _openCoverVisibleByModule = new();
        private readonly List<IUIModule> _openingModules = new();

        private IUIModule _closingModule;

        internal IEnumerable<IUIModule> EnumerateModules()
        {
            foreach (IUIModule module in _activeStack)
                yield return module;

            foreach (IUIModule module in _activeFreeModules)
                yield return module;
        }

        internal void OnModuleSelfHide(IUIModule module)
        {
            if (module == null || module.IsShow || ReferenceEquals(module, _closingModule))
                return;

            if (_activeStack.Remove(module))
            {
                TryAddToPool(module);
                RestoreStackAfterClose(module);
            }
            else if (_activeFreeModules.Remove(module))
            {
                TryAddToPool(module);
            }
        }

        private IUIModule OpenStack(string moduleKey, OpenOption option)
        {
            IUIModule module = PrepareModuleForOpen(_activeStack, moduleKey, nameof(Open),
                out ModuleRegistration registration);
            if (module == null)
                return null;

            bool isInStack = _activeStack.Remove(module);
            _openingModules.Add(module);
            try
            {
                if (option == OpenOption.ClearStack)
                {
                    HideActiveStack(clearStack: true);
                }
                else
                {
                    List<IUIModule> preservedTargets = isInStack ? DetachCoverLinks(module) : null;
                    RememberOpenCoverVisible(module, preservedTargets);
                    HideActiveStack(clearStack: false);
                }
            }
            finally
            {
                _openingModules.RemoveAt(_openingModules.Count - 1);
            }

            if (module.IsDestroy)
            {
                DetachCoverLinks(module);
                return null;
            }

            module.SetParent(_layers.GetLayer(registration.Layer));
            _activeStack.Add(module);
            return module;
        }

        private IUIModule OpenOverlay(List<IUIModule> activeList, string moduleKey, string operation)
        {
            IUIModule module = PrepareModuleForOpen(activeList, moduleKey, operation,
                out ModuleRegistration registration);
            if (module == null)
                return null;

            if (activeList.Remove(module) && ReferenceEquals(activeList, _activeStack))
            {
                List<IUIModule> preservedTargets = DetachCoverLinks(module);
                if (preservedTargets != null)
                    _openCoverVisibleByModule[module] = preservedTargets;
            }

            module.SetParent(_layers.GetLayer(registration.Layer));
            activeList.Add(module);
            return module;
        }

        private IUIModule PrepareModuleForOpen(List<IUIModule> activeList, string moduleKey, string operation,
            out ModuleRegistration registration)
        {
            if (!_registrations.TryGetValue(moduleKey, out registration))
            {
                GameLogger.LogError($"UIManager.{operation} failed, module not registered. Key={moduleKey}", Channel.UI);
                return null;
            }

            bool isSingleton = registration.InstanceMode == UIInstanceMode.Singleton;
            if (isSingleton)
            {
                if (FindLastActiveModule(_openingModules, moduleKey) != null)
                    return null;

                IUIModule activeSingleton = FindActiveSingleton(activeList, moduleKey, out List<IUIModule> sourceList);
                if (activeSingleton != null)
                    return ReuseActiveSingleton(activeSingleton, sourceList, activeList, operation);
            }

            if (TryPeekPooledModule(moduleKey, allowPlayingExitAnim: isSingleton, out IUIModule pooled))
            {
                if (!pooled.TryEnter())
                    return null;

                TakeFromPool(pooled);
                return pooled;
            }

            return CreateModuleInstance(registration.ModuleType, moduleKey, operation);
        }

        private IUIModule FindActiveSingleton(List<IUIModule> targetList, string moduleKey,
            out List<IUIModule> sourceList)
        {
            IUIModule existing = FindLastActiveModule(targetList, moduleKey);
            if (existing != null)
            {
                sourceList = targetList;
                return existing;
            }

            List<IUIModule> otherList = ReferenceEquals(targetList, _activeStack) ? _activeFreeModules : _activeStack;
            existing = FindLastActiveModule(otherList, moduleKey);
            sourceList = existing != null ? otherList : null;
            return existing;
        }

        private IUIModule ReuseActiveSingleton(IUIModule module, List<IUIModule> sourceList, List<IUIModule> targetList,
            string operation)
        {
            if (!module.TryEnter())
                return null;

            if (!ReferenceEquals(sourceList, targetList))
            {
                GameLogger.LogWarning($"UIManager.{operation} singleton moved across channels. Key={module.Name}", Channel.UI);
                DetachSingletonFromChannel(sourceList, module);
            }

            return module.IsDestroy ? null : module;
        }

        private void DetachSingletonFromChannel(List<IUIModule> sourceList, IUIModule module)
        {
            if (!ReferenceEquals(sourceList, _activeStack))
            {
                sourceList.Remove(module);
                return;
            }

            bool isShowing = module.IsShow;
            _activeStack.Remove(module);
            _openingModules.Add(module);
            try
            {
                if (isShowing)
                    RestoreStackAfterClose(module);
                else
                    DetachCoverLinks(module);
            }
            finally
            {
                _openingModules.RemoveAt(_openingModules.Count - 1);
            }
        }

        private static IUIModule CreateModuleInstance(Type moduleType, string moduleKey, string operation)
        {
            if (Activator.CreateInstance(moduleType, moduleKey) is not IUIModule created)
            {
                GameLogger.LogError($"UIManager.{operation} failed, could not create module instance. Key={moduleKey}", Channel.UI);
                return null;
            }

            if (!created.TryEnter())
            {
                DisposeModule(created);
                return null;
            }

            return created;
        }

        private bool CloseStackModule(IUIModule module)
        {
            if (!_activeStack.Remove(module))
                return false;

            FinalizeStackModuleClose(module);
            return true;
        }

        private void FinalizeStackModuleClose(IUIModule module)
        {
            if (module.IsDestroy)
            {
                DetachCoverLinks(module);
                return;
            }

            bool isShowing = module.IsShow;
            HideAndRecycle(module);
            if (isShowing)
                RestoreStackAfterClose(module);
            else
                DetachCoverLinks(module);
        }

        private void CloseFreeModule(IUIModule module)
        {
            if (!_activeFreeModules.Remove(module) || module.IsDestroy)
                return;

            HideAndRecycle(module);
        }

        private void CloseAllStackModules(string moduleKey)
        {
            List<IUIModule> matched = CollectAndRemoveActiveModules(_activeStack, moduleKey);
            if (matched == null)
                return;

            if (matched.Count == 1)
            {
                FinalizeStackModuleClose(matched[0]);
                return;
            }

            List<IUIModule> showing = matched.FindAll(module => !module.IsDestroy && module.IsShow);
            HideAndRecycleAll(matched);

            bool hasRestored = false;
            for (int i = 0; i < showing.Count; i++)
                hasRestored |= TryRestoreOpenCoverVisible(showing[i], matched);

            for (int i = 0; i < matched.Count; i++)
                DetachCoverLinks(matched[i]);

            if (showing.Count > 0 && !hasRestored)
                RestoreTopStackModule();
        }

        private void CloseAllFreeModules(string moduleKey)
        {
            List<IUIModule> matched = CollectAndRemoveActiveModules(_activeFreeModules, moduleKey);
            if (matched != null)
                HideAndRecycleAll(matched);
        }

        private void HideAndRecycleAll(List<IUIModule> modules)
        {
            for (int i = 0; i < modules.Count; i++)
            {
                IUIModule module = modules[i];
                if (!module.IsDestroy)
                    HideAndRecycle(module);
            }
        }

        private void HideAndRecycle(IUIModule module)
        {
            HideModule(module, playExitAnim: true);
            TryAddToPool(module);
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

        private void HideActiveStack(bool clearStack)
        {
            if (_activeStack.Count == 0)
                return;

            var snapshot = new List<IUIModule>(_activeStack);
            if (clearStack)
            {
                _activeStack.Clear();
                _openCoverVisibleByModule.Clear();
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                IUIModule module = snapshot[i];
                try
                {
                    HideModule(module, playExitAnim: false);
                }
                catch (Exception exception)
                {
                    GameLogger.LogError($"UIManager.CloseAll HideImmediately failed. Key={module.Name}, Error={exception}", Channel.UI);
                }

                if (clearStack && !module.IsDestroy)
                    TryAddToPool(module);
            }
        }

        private void DisposeAllModules()
        {
            DisposeModuleList(_activeStack);
            DisposeModuleList(_activeFreeModules);
            DisposePooledModules();
            _openCoverVisibleByModule.Clear();
            _openingModules.Clear();
            _closeCallbacks.Clear();
        }

        private void RestoreStackAfterClose(IUIModule closingModule)
        {
            bool hasRestored = TryRestoreOpenCoverVisible(closingModule);
            DetachCoverLinks(closingModule);
            if (!hasRestored)
                RestoreTopStackModule();
        }

        private void RestoreTopStackModule()
        {
            IUIModule nextModule = GetValidStackTopModule();
            if (nextModule != null && !nextModule.IsShow)
                nextModule.RestoreShow();
        }

        /// <summary>
        /// 当模块移出栈或上移至栈顶时，将其他覆盖记录中指向它的引用替换为它原本覆盖的底层目标，
        /// 以维持覆盖记录为严格向下的有向无环图；若未被其他节点承接则返回原目标列表供调用方保留。
        /// </summary>
        private List<IUIModule> DetachCoverLinks(IUIModule module)
        {
            _openCoverVisibleByModule.Remove(module, out List<IUIModule> oldTargets);
            bool hasTransferred = false;

            foreach (KeyValuePair<IUIModule, List<IUIModule>> pair in _openCoverVisibleByModule)
            {
                List<IUIModule> targets = pair.Value;
                int index = targets.IndexOf(module);
                if (index < 0)
                    continue;

                targets.RemoveAt(index);
                hasTransferred = true;
                InsertInheritedCoverTargets(targets, index, oldTargets, pair.Key);
            }

            return hasTransferred ? null : oldTargets;
        }

        /// <summary>Open 会先隐藏栈内界面；记下当时仍 IsShow 的模块实例，关闭该实例时恢复。</summary>
        private void RememberOpenCoverVisible(IUIModule openingModule, List<IUIModule> preservedTargets)
        {
            List<IUIModule> targets = null;
            if (preservedTargets != null)
            {
                for (int i = 0; i < preservedTargets.Count; i++)
                {
                    IUIModule module = preservedTargets[i];
                    if (!module.IsDestroy && _activeStack.Contains(module))
                        AddUniqueCoverTarget(ref targets, module);
                }
            }

            for (int i = 0; i < _activeStack.Count; i++)
            {
                IUIModule module = _activeStack[i];
                if (!module.IsDestroy && module.IsShow)
                    AddUniqueCoverTarget(ref targets, module);
            }

            if (targets != null)
                _openCoverVisibleByModule[openingModule] = targets;
        }

        private bool TryRestoreOpenCoverVisible(IUIModule closingModule, List<IUIModule> closingBatch = null)
        {
            if (!_openCoverVisibleByModule.Remove(closingModule, out List<IUIModule> modules))
                return false;

            bool hasRestored = false;
            for (int i = 0; i < modules.Count; i++)
            {
                IUIModule module = modules[i];
                if (closingBatch != null && closingBatch.Contains(module))
                {
                    hasRestored |= TryRestoreOpenCoverVisible(module, closingBatch);
                    continue;
                }

                if (module.IsDestroy || !_activeStack.Contains(module) || module.IsShow)
                    continue;

                module.RestoreShow();
                hasRestored |= module.IsShow && !module.IsDestroy;
            }

            return hasRestored;
        }

        private IUIModule GetValidStackTopModule()
        {
            while (_activeStack.Count > 0)
            {
                int lastIndex = _activeStack.Count - 1;
                IUIModule topModule = _activeStack[lastIndex];
                if (topModule.IsDestroy)
                {
                    _activeStack.RemoveAt(lastIndex);
                    continue;
                }

                return topModule;
            }

            return null;
        }

        private static void InsertInheritedCoverTargets(List<IUIModule> targets, int index,
            List<IUIModule> inheritedTargets, IUIModule owner)
        {
            if (inheritedTargets == null)
                return;

            for (int i = 0; i < inheritedTargets.Count; i++)
            {
                IUIModule inherited = inheritedTargets[i];
                if (!inherited.IsDestroy && !ReferenceEquals(inherited, owner) && !targets.Contains(inherited))
                    targets.Insert(index++, inherited);
            }
        }

        private static void AddUniqueCoverTarget(ref List<IUIModule> destination, IUIModule module)
        {
            if (destination != null && destination.Contains(module))
                return;

            destination ??= new List<IUIModule>();
            destination.Add(module);
        }

        private static void DisposeModuleList(List<IUIModule> modules)
        {
            for (int i = 0; i < modules.Count; i++)
                DisposeModule(modules[i]);

            modules.Clear();
        }

        private static void DisposeModule(IUIModule module)
        {
            if (module == null || module.IsDestroy)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.Dispose failed. Module={module.Name}, Error={exception}", Channel.UI);
            }
        }

        private static bool HasShowingModule(List<IUIModule> modules, string moduleKey)
        {
            for (int i = modules.Count - 1; i >= 0; i--)
            {
                IUIModule module = modules[i];
                if (!module.IsDestroy && module.Name == moduleKey && module.IsShow)
                    return true;
            }

            return false;
        }

        private static IUIModule FindLastActiveModule(List<IUIModule> modules, string moduleKey)
        {
            for (int i = modules.Count - 1; i >= 0; i--)
            {
                IUIModule module = modules[i];
                if (!module.IsDestroy && module.Name == moduleKey)
                    return module;
            }

            return null;
        }

        private static List<IUIModule> CollectAndRemoveActiveModules(List<IUIModule> modules, string moduleKey)
        {
            List<IUIModule> matched = null;
            for (int i = modules.Count - 1; i >= 0; i--)
            {
                IUIModule module = modules[i];
                if (module.Name != moduleKey)
                    continue;

                matched ??= new List<IUIModule>();
                matched.Add(module);
                modules.RemoveAt(i);
            }

            return matched;
        }
    }
}
