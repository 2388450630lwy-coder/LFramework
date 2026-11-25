using Game.Core;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public interface IShowHandler<TData>
    {
        void OnShowData(TData data);
    }

    public abstract class SubUIModule<T> : BaseGUILogic<T>, ISubUIModule where T : BaseGUI, new()
    {
        private ISubEventHandler _eventHandler;
        private bool _isParentShow;
        private bool _isSelfShow;
        private bool _isDestroyed;
        private bool? _previousIsShow;
        private bool _isDynamicLoad;
        private GameObject _loadedInstance;

        protected string _subGUIName;
        protected string _subGUIPath;
        protected bool _isLoaded;
        protected bool _isLoading;
        protected Transform _parent;
        protected bool _isInited;

        public override bool IsShow => _isParentShow && _isSelfShow;
        public override bool IsDestroy => _isDestroyed;
        protected bool IsParentShow => _isParentShow;
        protected bool IsSelfShow => _isSelfShow;

        public void Setup(ISubEventHandler eventHandler, Transform root, bool isParentShow, bool isSelfShow = true)
        {
            ResetForSetup(eventHandler, isParentShow, isSelfShow, isDynamicLoad: false);
            SetGUI(root);
            Init();
            SetViewActive(_isSelfShow);
        }

        public void Setup(ISubEventHandler eventHandler, string name, Transform parent, bool isParentShow, bool isAutoLoad = true)
        {
            ResetForSetup(eventHandler, isParentShow, isSelfShow: isAutoLoad, isDynamicLoad: true);
            _parent = parent;
            _subGUIName = name;
            _subGUIPath = BasicResPath.GetUIPath(name);

            if (isAutoLoad)
                DoLoad();
        }

        public override void Init()
        {
            _isInited = true;
            OnInit();
            AddInitEventListener();
            OnPostInit();
        }

        public void OnParentActive(bool active)
        {
            _isParentShow = active;
            if (_isParentShow)
                OnParentShow();
            else
                OnParentHide();

            RefreshActive();
        }

        public override void Show()
        {
            if (_isSelfShow)
                return;

            _isSelfShow = true;

            if (!_isLoaded && !string.IsNullOrEmpty(_subGUIPath))
            {
                DoLoad();
                return;
            }

            SetViewActive(true);
            OnSelfShow();
            RefreshActive();
        }

        public void Show<TData>(TData data)
        {
            if (this is not IShowHandler<TData> handler)
            {
                GameLogger.LogError($"{GetType()} --> Show failed, no handler for {typeof(TData).Name}.", Channel.UI);
                return;
            }

            handler.OnShowData(data);
            if (IsShow)
                OnShow();
            else
                Show();
        }

        public override void Hide()
        {
            if (!_isSelfShow)
                return;

            _isSelfShow = false;

            if (_rootGUI?.GameObject == null)
                return;

            SetViewActive(false);
            OnSelfHide();
            RefreshActive();
        }

        public override void Dispose()
        {
            _isDestroyed = true;
            _previousIsShow = null;
            _isInited = false;

            if (_isDynamicLoad)
            {
                if (_loadedInstance != null)
                {
                    UIAssetLoader.ReleaseInstance(_loadedInstance);
                    _loadedInstance = null;
                }

                _isLoaded = false;
                _isLoading = false;
                _parent = null;
            }

            RemoveInitEventListener();
            RemoveShowEventListener();
            UnregisterAllEvents();
            OnDispose();
            DisposeSubModule();
        }

        protected abstract void OnInit();

        protected abstract void OnDispose();

        protected virtual void AddInitEventListener() { }

        protected virtual void RemoveInitEventListener() { }

        protected virtual void OnPostInit() { }

        protected virtual void AddShowEventListener() { }

        protected virtual void RemoveShowEventListener() { }

        protected virtual void OnShow() { }

        protected virtual void OnHide() { }

        protected virtual void OnParentShow() { }

        protected virtual void OnParentHide() { }

        protected virtual void OnSelfShow() { }

        protected virtual void OnSelfHide() { }

        protected virtual bool IsSetActiveByScale()
        {
            return true;
        }

        protected void NotifyEvent(int eventId, params object[] args)
        {
            _eventHandler?.OnSubEventTrigger(eventId, args);
        }

        private void ResetForSetup(ISubEventHandler eventHandler, bool isParentShow, bool isSelfShow, bool isDynamicLoad)
        {
            _eventHandler = eventHandler;
            _isParentShow = isParentShow;
            _isSelfShow = isSelfShow;
            _isDestroyed = false;
            _isInited = false;
            _isDynamicLoad = isDynamicLoad;
        }

        private void DoLoad()
        {
            if (_isLoaded)
            {
                BroadcastEvent(new UIGuiLoadedEvent(_subGUIName));
                return;
            }

            if (_isLoading)
                return;

            _isLoading = true;
            UIAssetLoader.LoadPrefab(_subGUIPath, OnLoadModule);
        }

        private void OnLoadModule(GameObject content)
        {
            _isLoading = false;
            if (_isDestroyed)
            {
                UIAssetLoader.ReleaseInstance(content);
                return;
            }

            if (content == null)
            {
                _isSelfShow = false;
                GameLogger.LogError($"SubUIModule load failed. Path={_subGUIPath}", Channel.UI);
                return;
            }

            _isLoaded = true;
            _loadedInstance = content;
            Transform moduleTransform = content.transform;
            moduleTransform.SetParent(_parent);
            moduleTransform.name = _subGUIName;
            moduleTransform.localScale = Vector3.one;

            if (moduleTransform is RectTransform rectTransform)
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.anchoredPosition = Vector3.zero;
                rectTransform.sizeDelta = Vector2.zero;
            }

            SetGUI(moduleTransform);
            Init();
            BroadcastEvent(new UIGuiLoadedEvent(_subGUIName));
            SetViewActive(_isSelfShow);
            RefreshActive();
        }

        private void SetViewActive(bool active)
        {
            if (_rootGUI == null)
                return;

            if (IsSetActiveByScale())
                SetActiveByScale(active);
            else
                _rootGUI.GameObject.SetActive(active);
        }

        private void RefreshActive()
        {
            if (!_isInited)
                return;

            if (_previousIsShow != null && _previousIsShow.Value == IsShow)
                return;

            bool? wasShow = _previousIsShow;
            _previousIsShow = IsShow;

            if (IsShow)
            {
                AddShowEventListener();
                OnShow();
            }
            else if (wasShow != null && wasShow.Value)
            {
                RemoveShowEventListener();
                OnHide();
            }

            RefreshSubModuleActive();
        }
    }
}
