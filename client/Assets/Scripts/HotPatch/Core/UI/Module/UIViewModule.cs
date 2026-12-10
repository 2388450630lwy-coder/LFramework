using System;
using System.Collections.Generic;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract class UIViewModule<T> where T : BaseGUI, new()
    {
        protected const string SubRootName = "SubRoot";

        protected T _rootGUI;

        private List<ISubUIModule> _subModules;
        private ISubUIModule _singleSubModule;
        private bool _isListening;

        public abstract bool IsShown { get; }
        public abstract bool IsDestroyed { get; }

        public abstract void Hide();

        public abstract void Dispose();

        public void RegisterEvent<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
                return;

            EventManager.Instance?.RegisterEvent(this, handler);
        }

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
                return;

            EventManager.Instance?.UnregisterEvent(handler);
        }

        public void UnregisterAllEvents()
        {
            EventManager.Instance?.UnregisterEvent(this);
        }

        public void BroadcastEvent<TEvent>(TEvent eventData)
        {
            EventManager.Instance?.BroadcastEvent(eventData);
        }

        protected virtual void OnInit() { }
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        protected virtual void OnDispose() { }
        protected virtual void AddShowEventListener() { }
        protected virtual void RemoveShowEventListener() { }

        protected void BindGui(Transform guiTransform)
        {
            _rootGUI ??= new T();
            _rootGUI.Bind(guiTransform);
        }

        protected void ClearGui()
        {
            _rootGUI = null;
        }

        protected void ApplyFullScreenMatch()
        {
            if (_rootGUI?.Main == null)
                return;

            MatchScreen matchScreen = _rootGUI.Main.GetOrAddComponent<MatchScreen>();
            matchScreen.Mode = StretchMode.FullScreen;
            matchScreen.ConvertScreen(StretchMode.FullScreen);
        }

        protected void StartListening()
        {
            if (_isListening)
                return;

            _isListening = true;
            AddShowEventListener();
        }

        protected void StopListening()
        {
            if (!_isListening)
                return;

            _isListening = false;
            RemoveShowEventListener();
        }

        protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShown = true)
            where TSub : class, ISubUIModule, new()
        {
            if (subRoot == null)
            {
                GameLogger.LogError($"{GetType().Name}.AddSubModule failed, subRoot is null.", Channel.UI);
                return null;
            }

            if (!CanAddSubModule())
                return null;

            var subModule = new TSub();
            subModule.Setup(subRoot, IsShown, isSelfShown);
            RegisterSubModule(subModule);
            return subModule;
        }

        protected TSub AddSubModule<TSub>(string prefabAddress, Transform parent, bool isAutoLoad = true)
            where TSub : class, ISubUIModule, new()
        {
            if (string.IsNullOrEmpty(prefabAddress) || parent == null)
            {
                GameLogger.LogError($"{GetType().Name}.AddSubModule failed, invalid prefabAddress or parent.", Channel.UI);
                return null;
            }

            if (!CanAddSubModule())
                return null;

            var subModule = new TSub();
            subModule.Setup(prefabAddress, parent, IsShown, isAutoLoad);
            RegisterSubModule(subModule);
            return subModule;
        }

        protected TSub SwitchSubModule<TSub>(string prefabAddress, Transform subRoot = null)
            where TSub : class, ISubUIModule, new()
        {
            if (_singleSubModule is TSub current)
                return current;

            HideSingleSubModule();
            TSub existing = FindSubModule<TSub>();
            if (existing != null)
            {
                existing.Show();
                _singleSubModule = existing;
                return existing;
            }

            Transform container = subRoot != null ? subRoot : GetOrCreateSubRoot();
            if (container == null)
                return null;

            TSub created = AddSubModule<TSub>(prefabAddress, container);
            _singleSubModule = created;
            return created;
        }

        protected void HideSingleSubModule()
        {
            ISubUIModule subModule = _singleSubModule;
            if (subModule == null)
                return;

            _singleSubModule = null;
            subModule.Hide();
        }

        protected void RemoveSubModule(ISubUIModule subModule)
        {
            if (subModule == null)
                return;

            if (_singleSubModule == subModule)
                _singleSubModule = null;

            _subModules?.Remove(subModule);
        }

        protected void DisposeSubModules()
        {
            _singleSubModule = null;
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

        protected static string ExtractObjectName(string prefabAddress)
        {
            int slashIndex = prefabAddress.LastIndexOf('/');
            return slashIndex < 0 ? prefabAddress : prefabAddress.Substring(slashIndex + 1);
        }

        protected static void StretchToFillParent(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private TSub FindSubModule<TSub>() where TSub : class, ISubUIModule
        {
            if (_subModules == null)
                return null;

            for (int i = 0; i < _subModules.Count; i++)
            {
                if (_subModules[i] is TSub subModule)
                    return subModule;
            }

            return null;
        }

        private bool CanAddSubModule()
        {
            if (!IsDestroyed)
                return true;

            GameLogger.LogError($"{GetType().Name}.AddSubModule failed, parent module is destroyed.", Channel.UI);
            return false;
        }

        private void RegisterSubModule(ISubUIModule subModule)
        {
            _subModules ??= new List<ISubUIModule>();
            _subModules.Add(subModule);
        }

        private Transform GetOrCreateSubRoot()
        {
            Transform main = _rootGUI?.Main;
            if (main == null)
            {
                GameLogger.LogError($"{GetType().Name}.SwitchSubModule failed, Main node is missing.", Channel.UI);
                return null;
            }

            Transform subRoot = main.Find(SubRootName);
            if (subRoot != null)
                return subRoot;

            var subRootObject = new GameObject(SubRootName, typeof(RectTransform));
            subRootObject.layer = main.gameObject.layer;
            subRoot = subRootObject.transform;
            subRoot.SetParent(main, false);
            subRoot.SetAsLastSibling();
            if (subRoot is RectTransform rectTransform)
                StretchToFillParent(rectTransform);

            return subRoot;
        }
    }
}
