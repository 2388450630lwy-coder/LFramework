using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using Game.Core.UI.Events;
using Game.Core.UI.Module;
using UnityEngine;

namespace Game.Core.UI.View
{
    public abstract class BaseGUILogic<T> : ISubEventHandler, IModuleEventSource where T : BaseGUI, new()
    {
        private List<ISubUIModule> _subModuleList;

        protected T _rootGUI;

        public virtual bool IsShow { get; }

        public virtual bool IsDestroy { get; }

        public T rootGUI => _rootGUI;

        public bool HasEventListener<TEvent>()
        {
            return EventManager.Instance?.HasEventListener<TEvent>(this) ?? false;
        }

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

        public void SetGUI(Transform guiTransform)
        {
            _rootGUI ??= new T();
            _rootGUI.Bind(guiTransform);
        }

        public abstract void Init();

        public abstract void Show();

        public abstract void Hide();

        public abstract void Dispose();

        public void SetPosition(Vector3 position)
        {
            rootGUI.Transform.position = position;
        }

        public void SetActiveByScale(bool value)
        {
            rootGUI.Transform.SetActiveByScale(value);
        }

        public virtual void OnSubEventTrigger(int eventID, params object[] args)
        {
        }

        public void LoadMatchScreen(Transform root)
        {
            Transform main = root.Find("Main");
            if (main == null)
                return;

            MatchScreen matchScreen = main.GetOrAddComponent<MatchScreen>();

            matchScreen.Mode = StretchMode.FullScreen;
            matchScreen.ConvertScreen(StretchMode.FullScreen);
        }

        protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShow = true) where TSub : class, ISubUIModule, new()
        {
            if (subRoot == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, subRoot is null.", Channel.UI);
                return null;
            }

            if (!EnsureCanAddSubModule())
                return null;

            _subModuleList ??= new List<ISubUIModule>();
            TSub subModule = new TSub();
            subModule.Setup(this, subRoot, IsShow, isSelfShow);
            _subModuleList.Add(subModule);
            return subModule;
        }

        protected TSub AddSubModule<TSub>(string name, Transform parent, bool isAutoLoad = true) where TSub : class, ISubUIModule, new()
        {
            if (string.IsNullOrEmpty(name))
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, name is null or empty.", Channel.UI);
                return null;
            }

            if (parent == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, parent is null.", Channel.UI);
                return null;
            }

            if (!EnsureCanAddSubModule())
                return null;

            _subModuleList ??= new List<ISubUIModule>();
            TSub subModule = new TSub();
            subModule.Setup(this, name, parent, IsShow, isAutoLoad);
            _subModuleList.Add(subModule);
            return subModule;
        }

        protected void AddSubModule(ISubUIModule module, string name, Transform parent)
        {
            if (module == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, module is null.", Channel.UI);
                return;
            }

            if (string.IsNullOrEmpty(name))
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, name is null or empty.", Channel.UI);
                return;
            }

            if (parent == null)
            {
                GameLogger.LogError($"{GetType()} --> AddSubModule failed, parent is null.", Channel.UI);
                return;
            }

            if (!EnsureCanAddSubModule())
                return;

            _subModuleList ??= new List<ISubUIModule>();
            module.Setup(this, name, parent, IsShow);
            _subModuleList.Add(module);
        }

        protected void DisposeSubModule()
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

            foreach (ISubUIModule subModule in _subModuleList)
                subModule.OnParentActive(IsShow);
        }

        private bool EnsureCanAddSubModule()
        {
            if (!IsDestroy)
                return true;

            GameLogger.LogError($"UIModule --> {GetType()} is Destroyed, can't add subModule.", Channel.UI);
            return false;
        }
    }
}
