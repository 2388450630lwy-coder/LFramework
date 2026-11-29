using System;
using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.View
{
    public abstract class BaseGUILogic<T> where T : BaseGUI, new()
    {
        protected const string SubRootName = "SubRoot";

        private List<ISubUIModule> _subModuleList;
        private ISubUIModule _singleSubModule;
        private T _rootGUI;

        public abstract bool IsShow { get; }

        public abstract bool IsDestroy { get; }

        public T rootGUI => _rootGUI;

        public abstract void Show();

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

        protected void SetGUI(Transform guiTransform)
        {
            _rootGUI ??= new T();
            _rootGUI.Bind(guiTransform);
        }

        protected void ClearGUI()
        {
            _rootGUI = null;
        }

        protected void LoadMatchScreen()
        {
            if (rootGUI?.Main == null)
                return;

            MatchScreen matchScreen = rootGUI.Main.GetOrAddComponent<MatchScreen>();
            matchScreen.Mode = StretchMode.FullScreen;
            matchScreen.ConvertScreen(StretchMode.FullScreen);
        }

        protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShow = true)
            where TSub : class, ISubUIModule, new()
        {
            if (subRoot == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, subRoot is null.", Channel.UI);
                return null;
            }

            if (!CanAddSubModule())
                return null;

            TSub subModule = new();
            subModule.Setup(subRoot, IsShow, isSelfShow);
            RegisterSubModule(subModule);
            return subModule;
        }

        protected TSub AddSubModule<TSub>(string prefabName, Transform parent, bool isAutoLoad = true)
            where TSub : class, ISubUIModule, new()
        {
            if (string.IsNullOrEmpty(prefabName) || parent == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, invalid prefabName or parent.", Channel.UI);
                return null;
            }

            if (!CanAddSubModule())
                return null;

            TSub subModule = new TSub();
            subModule.Setup(prefabName, parent, IsShow, isAutoLoad);
            RegisterSubModule(subModule);
            return subModule;
        }

        protected TSub ShowSingleSubModule<TSub>(string prefabName, Transform subRoot = null)
            where TSub : class, ISubUIModule, new()
        {
            if (_singleSubModule is TSub current)
                return current;

            HideSingleSubModule();
            TSub subModule = FindSubModule<TSub>();
            if (subModule != null)
            {
                subModule.Show();
                _singleSubModule = subModule;
                return subModule;
            }

            if (subRoot == null)
                subRoot = GetOrCreateSubRoot();
            if (subRoot == null)
                return null;

            subModule = AddSubModule<TSub>(prefabName, subRoot);
            _singleSubModule = subModule;
            return subModule;
        }

        protected void HideSingleSubModule()
        {
            ISubUIModule subModule = _singleSubModule;
            if (subModule == null)
                return;

            _singleSubModule = null;
            subModule.Hide();
        }

        protected void DisposeSubModules()
        {
            if (_subModuleList == null)
                return;

            foreach (ISubUIModule subModule in _subModuleList)
                subModule.Dispose();

            _subModuleList.Clear();
            _subModuleList = null;
        }

        protected void RefreshSubModuleActive()
        {
            if (_subModuleList == null)
                return;

            for (int i = 0; i < _subModuleList.Count; i++)
                _subModuleList[i].OnParentActive(IsShow);
        }

        private TSub FindSubModule<TSub>() where TSub : class, ISubUIModule
        {
            if (_subModuleList == null)
                return null;

            for (int i = 0; i < _subModuleList.Count; i++)
            {
                if (_subModuleList[i] is TSub subModule)
                    return subModule;
            }

            return null;
        }

        private bool CanAddSubModule()
        {
            if (!IsDestroy)
                return true;

            GameLogger.LogError($"UIModule --> {GetType()} is Destroyed, can't add subModule.", Channel.UI);
            return false;
        }

        protected void RemoveSubModule(ISubUIModule subModule)
        {
            _subModuleList?.Remove(subModule);
        }

        private void RegisterSubModule(ISubUIModule subModule)
        {
            _subModuleList ??= new List<ISubUIModule>();
            _subModuleList.Add(subModule);
        }

        private Transform GetOrCreateSubRoot()
        {
            Transform main = rootGUI?.Main;
            if (main == null)
            {
                GameLogger.LogError($"{GetType()} --> ShowSingleSubModule failed, Main is missing.", Channel.UI);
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
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }

            return subRoot;
        }
    }
}
