using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    public enum SwitchResult
    {
        Shown,
        Failed,
        Superseded,
    }

    internal sealed class UISubModuleGroup
    {
        private List<ISubUIModule> _children;
        private ISubUIModule _selected;
        private ISubUIModule _loading;

        public TSub Add<TSub>(Transform subRoot, bool isParentShown, bool isSelfShown) where TSub : class, ISubUIModule, new()
        {
            if (subRoot == null)
                return null;

            var child = new TSub();
            child.Setup(subRoot, isParentShown, isSelfShown);
            return Register(child);
        }

        /// <summary>页签切换以最后一次请求为准。</summary>
        public async UniTask<SwitchResult> SwitchAsync<TSub>(string prefabAddress, Transform subRoot, bool isParentShown) where TSub : class, ISubUIModule, new()
        {
            CancelLoad();
            ISubUIModule cached = _selected is TSub ? _selected : _children?.Find(module => module is TSub);
            if (cached != null)
                return Select(cached);

            if (subRoot == null)
                return SwitchResult.Failed;

            if (string.IsNullOrEmpty(prefabAddress))
            {
                GameLogger.LogError($"UISubModuleGroup.SwitchAsync missing prefab. Tab={typeof(TSub).Name}",
                    Channel.UI);
                return SwitchResult.Failed;
            }

            // 加载期间也要接收父页面的生命周期通知。
            var next = Register(new TSub());
            _loading = next;
            bool isLoaded = await LoadSubModuleAsync(next, prefabAddress, subRoot, isParentShown);

            if (_loading != next)
                return SwitchResult.Superseded;

            if (!isLoaded)
            {
                CancelLoad();
                return SwitchResult.Failed;
            }

            _loading = null;
            return Select(next);
        }

        public void HideSelected()
        {
            CancelLoad();
            ISubUIModule subModule = _selected;
            _selected = null;
            subModule?.Hide();
        }

        public void Dispose()
        {
            _loading = null;
            _selected = null;
            if (_children == null)
                return;

            foreach (ISubUIModule subModule in _children)
                subModule.Dispose();

            _children.Clear();
            _children = null;
        }

        public void SetParentVisible(bool isShown)
        {
            if (_children == null)
                return;

            for (int i = 0; i < _children.Count; i++)
                _children[i].OnParentVisibilityChanged(isShown);
        }

        private static async UniTask<bool> LoadSubModuleAsync(ISubUIModule child, string address, Transform parent, bool isParentShown)
        {
            try
            {
                return await child.LoadAsync(address, parent, isParentShown);
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UISubModuleGroup.LoadSubModuleAsync failed. Prefab={address}: {exception}", Channel.UI);
                return false;
            }
        }

        private SwitchResult Select(ISubUIModule next)
        {
            // OnHide 可能再次切换页签，先更新选中项。
            var previous = _selected;
            _selected = next;
            if (previous != next)
                previous?.Hide();

            if (_selected != next)
                return SwitchResult.Superseded;

            next.Show();
            return _selected == next ? SwitchResult.Shown : SwitchResult.Superseded;
        }

        private void CancelLoad()
        {
            ISubUIModule pending = _loading;
            if (pending == null)
                return;

            _loading = null;
            _children.Remove(pending);
            pending.Dispose();
        }

        private TSub Register<TSub>(TSub subModule) where TSub : ISubUIModule
        {
            _children ??= new List<ISubUIModule>();
            _children.Add(subModule);
            return subModule;
        }
    }
}
