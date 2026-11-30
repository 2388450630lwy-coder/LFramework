using Game.Core;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract class SubUIModule<T> : BaseGUILogic<T>, ISubUIModule where T : BaseGUI, new()
    {
        private bool _isParentShow;
        private bool _isSelfShow;
        private bool _isActiveShown;
        private bool _isInited;
        private bool _isDestroyed;
        private bool _isDynamicLoad;
        private bool _isLoaded;
        private bool _isLoading;
        private string _prefabName;
        private Transform _parent;
        private GameObject _loadedInstance;

        public override bool IsShow => _isParentShow && _isSelfShow;
        public override bool IsDestroy => _isDestroyed;
        protected bool IsParentShow => _isParentShow;
        protected bool IsSelfShow => _isSelfShow;

        public void Setup(Transform root, bool isParentShow, bool isSelfShow = true)
        {
            ResetForSetup(isParentShow, isSelfShow, isDynamicLoad: false);
            SetGUI(root);
            Init();
            SetViewActive(_isSelfShow);
        }

        public void Setup(string prefabName, Transform parent, bool isParentShow, bool isAutoLoad = true)
        {
            ResetForSetup(isParentShow, isSelfShow: isAutoLoad, isDynamicLoad: true);
            _prefabName = prefabName;
            _parent = parent;
            if (isAutoLoad)
                LoadPrefab();
        }

        public void OnParentActive(bool active)
        {
            _isParentShow = active;
            RefreshActive();
        }

        public override void Show()
        {
            if (_isSelfShow)
                return;

            _isSelfShow = true;
            if (_isDynamicLoad && !_isLoaded)
            {
                LoadPrefab();
                return;
            }

            SetViewActive(true);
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
            if (rootGUI?.GameObject == null)
                return;

            SetViewActive(false);
            RefreshActive();
        }

        public override void Dispose()
        {
            bool wasInited = _isInited;
            _isDestroyed = true;
            _isActiveShown = false;
            _isInited = false;

            if (_isDynamicLoad)
            {
                ReleaseLoadedInstance();
                _isLoaded = false;
                _isLoading = false;
                _parent = null;
            }

            if (wasInited)
                RemoveShowEventListener();

            UnregisterAllEvents();
            if (wasInited)
                OnDispose();

            DisposeSubModules();
            ClearGUI();
        }

        protected virtual void OnInit() { }

        protected virtual void OnDispose() { }

        protected virtual void AddShowEventListener() { }

        protected virtual void RemoveShowEventListener() { }

        protected virtual void OnShow() { }

        protected virtual void OnHide() { }

        private void ResetForSetup(bool isParentShow, bool isSelfShow, bool isDynamicLoad)
        {
            _isParentShow = isParentShow;
            _isSelfShow = isSelfShow;
            _isActiveShown = false;
            _isInited = false;
            _isDestroyed = false;
            _isDynamicLoad = isDynamicLoad;
        }

        private void Init()
        {
            _isInited = true;
            OnInit();
        }

        private void LoadPrefab()
        {
            if (_isLoaded || _isLoading)
                return;

            _isLoading = true;
            UIAssetLoader.LoadPrefab(_prefabName, OnLoadModule);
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
                GameLogger.LogError($"SubUIModule load failed. Prefab={_prefabName}", Channel.UI);
                return;
            }

            _isLoaded = true;
            _loadedInstance = content;
            Transform moduleTransform = content.transform;
            moduleTransform.SetParent(_parent, false);
            moduleTransform.name = _prefabName;
            moduleTransform.localScale = Vector3.one;

            if (moduleTransform is RectTransform rectTransform)
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }

            SetGUI(moduleTransform);
            LoadMatchScreen();
            Init();
            SetViewActive(_isSelfShow);
            RefreshActive();
        }

        private void ReleaseLoadedInstance()
        {
            GameObject instance = _loadedInstance;
            _loadedInstance = null;
            UIAssetLoader.ReleaseInstance(instance);
        }

        private void SetViewActive(bool active)
        {
            if (rootGUI == null)
                return;

            rootGUI.Transform.SetActive(active);
        }

        private void RefreshActive()
        {
            if (!_isInited || _isActiveShown == IsShow)
                return;

            _isActiveShown = IsShow;
            if (_isActiveShown)
            {
                AddShowEventListener();
                OnShow();
            }
            else
            {
                RemoveShowEventListener();
                OnHide();
            }

            RefreshSubModuleActive();
        }
    }
}
