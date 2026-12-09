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
        private readonly Dictionary<IUIModule, List<IUIModule>> _coverTargetsByModule = new();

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
                AddToPool(module);
                RestoreStackAfterClose(module);
            }
            else if (_activeFreeModules.Remove(module))
                AddToPool(module);
        }

        private IUIModule OpenStack(string moduleKey, OpenOption option)
        {
            IUIModule module = PrepareModuleForOpen(_activeStack, moduleKey, out ModuleRegistration registration);
            if (module == null)
                return null;

            bool isInStack = _activeStack.Remove(module);
            if (option == OpenOption.ClearStack)
            {
                HideActiveStack(clearStack: true);
            }
            else
            {
                RecordCoverTargets(module, isInStack ? DetachCoverLinks(module) : null);
                HideActiveStack(clearStack: false);
            }

            module.SetParent(_layers.GetLayer(registration.Layer));
            _activeStack.Add(module);
            return module;
        }

        private IUIModule OpenOverlay(List<IUIModule> activeList, string moduleKey)
        {
            IUIModule module = PrepareModuleForOpen(activeList, moduleKey, out ModuleRegistration registration);
            if (module == null)
                return null;

            if (activeList.Remove(module) && ReferenceEquals(activeList, _activeStack))
            {
                List<IUIModule> preservedTargets = DetachCoverLinks(module);
                if (preservedTargets != null)
                    _coverTargetsByModule[module] = preservedTargets;
            }

            module.SetParent(_layers.GetLayer(registration.Layer));
            activeList.Add(module);
            return module;
        }

        private IUIModule PrepareModuleForOpen(List<IUIModule> activeList, string moduleKey, out ModuleRegistration registration)
        {
            if (!_registrations.TryGetValue(moduleKey, out registration))
            {
                GameLogger.LogError($"UIManager.PrepareModuleForOpen failed, module not registered. Key={moduleKey}", Channel.UI);
                return null;
            }

            bool isSingleton = registration.InstanceMode == UIInstanceMode.Singleton;
            if (isSingleton)
            {
                IUIModule existing = FindLastActiveModule(activeList, moduleKey);
                if (existing != null)
                    return existing.TryEnter() ? existing : null;

                List<IUIModule> otherList = ReferenceEquals(activeList, _activeStack) ? _activeFreeModules : _activeStack;
                existing = FindLastActiveModule(otherList, moduleKey);
                if (existing != null)
                    return DetachSingleton(otherList, existing);
            }

            if (TryPeekPooledModule(moduleKey, allowPlayingExitAnim: isSingleton, out IUIModule pooled))
            {
                if (!pooled.TryEnter())
                    return null;

                TakeFromPool(pooled);
                return pooled;
            }

            if (Activator.CreateInstance(registration.ModuleType, moduleKey) is not IUIModule created)
            {
                GameLogger.LogError($"UIManager.PrepareModuleForOpen failed, could not create module instance. Key={moduleKey}", Channel.UI);
                return null;
            }

            if (!created.TryEnter())
            {
                DisposeModule(created);
                return null;
            }

            return created;
        }

        private IUIModule DetachSingleton(List<IUIModule> sourceList, IUIModule module)
        {
            if (!module.TryEnter())
                return null;

            sourceList.Remove(module);
            if (ReferenceEquals(sourceList, _activeStack))
            {
                if (module.IsShow)
                    RestoreStackAfterClose(module);
                else
                    DetachCoverLinks(module);
            }

            return module;
        }

        private bool CloseStackModule(IUIModule module)
        {
            if (!_activeStack.Remove(module))
                return false;

            bool isShowing = !module.IsDestroy && module.IsShow;
            HideAndRecycle(module);
            if (isShowing)
                RestoreStackAfterClose(module);
            else
                DetachCoverLinks(module);

            return true;
        }

        private void CloseFreeModule(IUIModule module)
        {
            if (_activeFreeModules.Remove(module))
                HideAndRecycle(module);
        }

        private void CloseAllStackModules(string moduleKey)
        {
            List<IUIModule> matched = CollectAndRemoveActiveModules(_activeStack, moduleKey);
            if (matched == null)
                return;

            List<IUIModule> showing = null;
            for (int i = 0; i < matched.Count; i++)
            {
                IUIModule module = matched[i];
                if (!module.IsDestroy && module.IsShow)
                {
                    showing ??= new List<IUIModule>();
                    showing.Add(module);
                }
                else
                {
                    // 先透传并摘除隐藏项的覆盖链，确保后续恢复显示项时不会指向同批关闭的实例。
                    DetachCoverLinks(module);
                }
            }

            HideAndRecycleAll(matched);
            if (showing == null)
                return;

            bool hasRestored = false;
            for (int i = 0; i < showing.Count; i++)
            {
                hasRestored |= TryRestoreCoverTargets(showing[i]);
                DetachCoverLinks(showing[i]);
            }

            if (!hasRestored)
                RestoreTopStackModule();
        }

        private void CloseAllFreeModules(string moduleKey)
        {
            List<IUIModule> matched = CollectAndRemoveActiveModules(_activeFreeModules, moduleKey);
            if (matched != null)
                HideAndRecycleAll(matched);
        }

        private void HideActiveStack(bool clearStack)
        {
            if (_activeStack.Count == 0)
                return;

            var snapshot = new List<IUIModule>(_activeStack);
            if (clearStack)
            {
                _activeStack.Clear();
                _coverTargetsByModule.Clear();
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

                if (clearStack)
                    AddToPool(module);
            }
        }

        private void HideAndRecycleAll(List<IUIModule> modules)
        {
            for (int i = 0; i < modules.Count; i++)
                HideAndRecycle(modules[i]);
        }

        private void HideAndRecycle(IUIModule module)
        {
            if (!module.IsDestroy)
                HideModule(module, playExitAnim: true);

            AddToPool(module);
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

        /// <summary>Open 会先隐藏栈内界面；记下当时仍 IsShow 的模块实例，关闭该实例时恢复。</summary>
        private void RecordCoverTargets(IUIModule openingModule, List<IUIModule> preservedTargets)
        {
            List<IUIModule> targets = preservedTargets;
            if (targets != null)
            {
                for (int i = targets.Count - 1; i >= 0; i--)
                {
                    if (targets[i].IsDestroy || !_activeStack.Contains(targets[i]))
                        targets.RemoveAt(i);
                }
            }

            for (int i = 0; i < _activeStack.Count; i++)
            {
                IUIModule module = _activeStack[i];
                if (module.IsDestroy || !module.IsShow)
                    continue;

                targets ??= new List<IUIModule>();
                if (!targets.Contains(module))
                    targets.Add(module);
            }

            if (targets != null && targets.Count > 0)
                _coverTargetsByModule[openingModule] = targets;
        }

        private void RestoreStackAfterClose(IUIModule closingModule)
        {
            bool hasRestored = TryRestoreCoverTargets(closingModule);
            DetachCoverLinks(closingModule);
            if (!hasRestored)
                RestoreTopStackModule();
        }

        private bool TryRestoreCoverTargets(IUIModule closingModule)
        {
            if (!_coverTargetsByModule.Remove(closingModule, out List<IUIModule> modules))
                return false;

            bool hasRestored = false;
            for (int i = 0; i < modules.Count; i++)
            {
                IUIModule module = modules[i];
                if (module.IsDestroy || !_activeStack.Contains(module) || module.IsShow)
                    continue;

                module.RestoreShow();
                hasRestored |= module.IsShow && !module.IsDestroy;
            }

            return hasRestored;
        }

        private void RestoreTopStackModule()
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

                if (!topModule.IsShow)
                    topModule.RestoreShow();
                return;
            }
        }

        /// <summary>
        /// 当模块移出栈或上移至栈顶时，将其他覆盖记录中指向它的引用替换为它原本覆盖的底层目标，
        /// 以维持覆盖记录为严格向下的有向无环图；若未被其他节点承接则返回原目标列表供调用方保留。
        /// </summary>
        private List<IUIModule> DetachCoverLinks(IUIModule module)
        {
            _coverTargetsByModule.Remove(module, out List<IUIModule> oldTargets);
            bool hasTransferred = false;

            foreach (KeyValuePair<IUIModule, List<IUIModule>> pair in _coverTargetsByModule)
            {
                List<IUIModule> targets = pair.Value;
                int index = targets.IndexOf(module);
                if (index < 0)
                    continue;

                targets.RemoveAt(index);
                hasTransferred = true;
                if (oldTargets == null)
                    continue;

                for (int i = 0; i < oldTargets.Count; i++)
                {
                    IUIModule inherited = oldTargets[i];
                    if (!inherited.IsDestroy && !ReferenceEquals(inherited, pair.Key) && !targets.Contains(inherited))
                        targets.Insert(index++, inherited);
                }
            }

            return hasTransferred ? null : oldTargets;
        }

        private void DisposeAllModules()
        {
            DisposeModuleList(_activeStack);
            DisposeModuleList(_activeFreeModules);
            DisposePooledModules();
            _coverTargetsByModule.Clear();
            _closeCallbacks.Clear();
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
