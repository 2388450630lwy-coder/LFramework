using System;
using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract class UIViewModule<T> where T : BaseGUI, new()
    {
        private UISubModuleGroup _children;
        protected T _rootGUI;

        protected IUIData UIData { get; set; }
        protected GameObject LoadedInstance { get; private set; }
        protected bool IsInitialized { get; set; }
        private protected bool IsListening { get; private set; }
        public bool IsDestroyed { get; protected set; }
        public abstract bool IsShown { get; }

        protected virtual void OnInit() { }
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        /// <summary>回池时不调用，仅在已初始化的视图销毁时调用。</summary>
        protected virtual void OnDispose() { }

        // 遮罩阻挡输入时仍保留监听。
        protected virtual void AddShowEventListener() { }
        protected virtual void RemoveShowEventListener() { }

        protected abstract void ResetViewState();
        public abstract void Hide();

        public virtual void Dispose()
        {
            IsDestroyed = true;
            try
            {
                SetListening(false);
                UnregisterAllEvents();
                if (IsInitialized)
                    OnDispose();

                _children?.Dispose();
            }
            finally
            {
                _children = null;
                UIData = null;
                IsInitialized = false;
                ResetViewState();
                _rootGUI = null;

                GameObject instance = LoadedInstance;
                LoadedInstance = null;
                if (instance != null)
                    instance.SetActive(false);

                UIAssetLoader.ReleaseInstance(instance);
            }
        }

        public void RegisterEvent<TEvent>(Action<TEvent> handler)
        {
            EventManager.Instance?.RegisterEvent(this, handler);
        }

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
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

        protected TSub AddSubModule<TSub>(Transform subRoot, bool isSelfShown = true) where TSub : class, ISubUIModule, new()
        {
            if (IsDestroyed)
                return null;

            _children ??= new UISubModuleGroup();
            var child = _children.Add<TSub>(subRoot, IsShown, isSelfShown);
            if (IsListening)
                child?.OnParentVisibilityChanged(IsShown);

            return child;
        }

        protected UniTask<SwitchResult> SwitchSubModuleAsync<TSub>(string address, Transform subRoot) where TSub : class, ISubUIModule, new()
        {
            if (IsDestroyed)
                return UniTask.FromResult(SwitchResult.Failed);

            _children ??= new UISubModuleGroup();
            return _children.SwitchAsync<TSub>(address, subRoot, IsShown);
        }

        protected void HideSelectedSubModule()
        {
            _children?.HideSelected();
        }

        protected void SetSubModulesVisible(bool isShown)
        {
            _children?.SetParentVisible(isShown);
        }

        protected void BindGui(Transform guiTransform)
        {
            _rootGUI ??= new T();
            _rootGUI.Bind(guiTransform);
        }

        protected bool TryBindLoadedView(GameObject instance, string address, Transform subRoot = null)
        {
            if (IsDestroyed)
            {
                UIAssetLoader.ReleaseInstance(instance);
                return false;
            }

            if (instance == null)
                return false;

            LoadedInstance = instance;
            instance.SetActive(false);
            Transform view = instance.transform;
            view.name = address.Substring(address.LastIndexOf('/') + 1);
            view.localScale = Vector3.one;
            if (subRoot != null)
            {
                view.SetParent(subRoot, false);
                if (view is RectTransform rect)
                    rect.StretchFullScreen();
            }

            BindGui(view);
            if (_rootGUI.Main != null)
                _rootGUI.Main.GetOrAddComponent<MatchScreen>().ConvertScreen(StretchMode.FullScreen);

            return true;
        }

        protected void SetListening(bool isListening)
        {
            if (IsListening == isListening)
                return;

            IsListening = isListening;
            if (isListening)
                AddShowEventListener();
            else
                RemoveShowEventListener();
        }
    }
}
