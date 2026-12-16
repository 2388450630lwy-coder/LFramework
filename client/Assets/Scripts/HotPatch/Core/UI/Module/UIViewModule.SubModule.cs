using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    public abstract partial class UIViewModule<T>
    {
        protected enum SwitchResult
        {
            Shown,
            Failed,
            Superseded,
        }

        private List<ISubUIModule> _subModules;
        private ISubUIModule _selectedSubModule;
        private ISubUIModule _loadingSubModule;

        public IReadOnlyList<ISubUIModule> SubModules => _subModules;

        /// <summary>绑定已有的子节点，可与其他子模块同时显示。</summary>
        protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShown = true)
            where TSub : class, ISubUIModule, new()
        {
            if (!CanAddSubModule(subRoot))
                return null;

            var child = new TSub();
            child.Setup(subRoot, IsShown, isSelfShown);
            return RegisterSubModule(child);
        }

        /// <summary>切换互斥页签。新页签加载成功前保留当前页签，后发请求优先。</summary>
        protected async UniTask<SwitchResult> SwitchSubModuleAsync<TSub>(string prefabAddress, Transform subRoot)
            where TSub : class, ISubUIModule, new()
        {
            CancelSubModuleLoad();
            if (_selectedSubModule is TSub)
                return SwitchResult.Shown;

            ISubUIModule cached = _subModules?.Find(module => module is TSub);
            if (cached != null)
                return SelectSubModule(cached);

            if (!CanAddSubModule(subRoot))
                return SwitchResult.Failed;

            if (string.IsNullOrEmpty(prefabAddress))
            {
                GameLogger.LogError($"{GetType().Name}.SwitchSubModuleAsync failed, prefabAddress is empty.", Channel.UI);
                return SwitchResult.Failed;
            }

            // 先登记，加载期间才能收到父页面的挂起、恢复和销毁通知。
            var next = RegisterSubModule(new TSub());
            _loadingSubModule = next;
            bool isLoaded = await LoadSubModuleAsync(next, prefabAddress, subRoot);

            // 后来的切换或关闭已清理旧请求，不能再改动当前页签。
            if (_loadingSubModule != next)
                return SwitchResult.Superseded;

            if (!isLoaded)
            {
                CancelSubModuleLoad();
                return SwitchResult.Failed;
            }

            _loadingSubModule = null;
            return SelectSubModule(next);
        }

        /// <summary>取消待切换的页签并隐藏已选页签，保留其他独立子模块。</summary>
        protected void HideSelectedSubModule()
        {
            CancelSubModuleLoad();
            ISubUIModule subModule = _selectedSubModule;
            _selectedSubModule = null;
            subModule?.Hide();
        }

        private async UniTask<bool> LoadSubModuleAsync(ISubUIModule child, string address, Transform parent)
        {
            try
            {
                return await child.LoadAsync(address, parent, IsShown);
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"{GetType().Name}.LoadSubModuleAsync failed. Prefab={address}: {exception}", Channel.UI);
                return false;
            }
        }

        private SwitchResult SelectSubModule(ISubUIModule next)
        {
            _selectedSubModule?.Hide();
            _selectedSubModule = next;
            next.Show();
            return SwitchResult.Shown;
        }

        private void CancelSubModuleLoad()
        {
            ISubUIModule pending = _loadingSubModule;
            if (pending == null)
                return;

            _loadingSubModule = null;
            _subModules.Remove(pending);
            pending.Dispose();
        }

        private void DisposeSubModules()
        {
            _loadingSubModule = null;
            _selectedSubModule = null;
            if (_subModules == null)
                return;

            foreach (ISubUIModule subModule in _subModules)
                subModule.Dispose();

            _subModules.Clear();
            _subModules = null;
        }

        protected void NotifySubModulesParentVisibility()
        {
            if (_subModules == null)
                return;

            for (int i = 0; i < _subModules.Count; i++)
                _subModules[i].OnParentVisibilityChanged(IsShown);
        }

        private bool CanAddSubModule(Transform parent)
        {
            if (!IsDestroyed && parent != null)
                return true;

            GameLogger.LogError($"{GetType().Name}.AddSubModule failed, parent is missing or destroyed.", Channel.UI);
            return false;
        }

        private TSub RegisterSubModule<TSub>(TSub subModule) where TSub : ISubUIModule
        {
            _subModules ??= new List<ISubUIModule>();
            _subModules.Add(subModule);
            return subModule;
        }
    }
}
