using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    public abstract class SubUIModule<T> : UIViewModule<T>, ISubUIModule where T : BaseGUI, new()
    {
        private bool _isParentShown;
        private bool _isSelfShown;
        private bool _isEffectiveShown;
        private bool _isInited;
        private bool _isDestroyed;
        private bool _isDynamicLoad;
        private bool _isLoaded;
        private bool _isLoading;
        private string _prefabAddress;
        private Transform _parent;
        private GameObject _loadedInstance;

        public override bool IsShown => _isParentShown && _isSelfShown;
        public override bool IsDestroyed => _isDestroyed;
        protected bool IsParentShown => _isParentShown;
        protected bool IsSelfShown => _isSelfShown;

        public void Setup(Transform root, bool isParentShown, bool isSelfShown = true)
        {
            ResetState(isParentShown, isSelfShown, isDynamicLoad: false);
            BindGui(root);
            InitializeModule();
            SetViewActive(_isSelfShown);
        }

        public void Setup(string prefabAddress, Transform parent, bool isParentShown, bool isAutoLoad = true)
        {
            ResetState(isParentShown, isSelfShown: isAutoLoad, isDynamicLoad: true);
            _prefabAddress = prefabAddress;
            _parent = parent;
            if (isAutoLoad)
                LoadPrefabAsync().Forget();
        }

        public void OnParentVisibilityChanged(bool isParentShown)
        {
            _isParentShown = isParentShown;
            SyncVisibilityState();
        }

        public void Show()
        {
            if (_isSelfShown)
                return;

            _isSelfShown = true;
            if (_isDynamicLoad && !_isLoaded)
            {
                LoadPrefabAsync().Forget();
                return;
            }

            SetViewActive(true);
            SyncVisibilityState();
        }

        public void Show<TData>(TData data)
        {
            if (this is not IShowHandler<TData> handler)
            {
                GameLogger.LogError($"{GetType().Name}.Show failed, no handler for {typeof(TData).Name}.", Channel.UI);
                return;
            }

            handler.OnShowData(data);
            if (_isEffectiveShown)
                OnShow();
            else
                Show();
        }

        public override void Hide()
        {
            if (!_isSelfShown)
                return;

            _isSelfShown = false;
            if (_rootGUI?.GameObject == null)
                return;

            SetViewActive(false);
            SyncVisibilityState();
        }

        public override void Dispose()
        {
            bool wasInited = _isInited;
            _isDestroyed = true;
            _isEffectiveShown = false;
            _isInited = false;

            StopListening();
            UnregisterAllEvents();
            if (wasInited)
                OnDispose();

            DisposeSubModules();
            ClearGui();

            if (!_isDynamicLoad)
                return;

            ReleaseLoadedInstance();
            _isLoaded = false;
            _isLoading = false;
            _parent = null;
        }

        private void ResetState(bool isParentShown, bool isSelfShown, bool isDynamicLoad)
        {
            _isParentShown = isParentShown;
            _isSelfShown = isSelfShown;
            _isEffectiveShown = false;
            _isInited = false;
            _isDestroyed = false;
            _isDynamicLoad = isDynamicLoad;
        }

        private void InitializeModule()
        {
            _isInited = true;
            OnInit();
        }

        private async UniTaskVoid LoadPrefabAsync()
        {
            if (_isLoaded || _isLoading)
                return;

            _isLoading = true;
            GameObject content = await UIAssetLoader.InstantiatePrefabAsync(_prefabAddress);
            _isLoading = false;

            if (_isDestroyed)
            {
                UIAssetLoader.ReleaseInstance(content);
                return;
            }

            if (content == null)
            {
                _isSelfShown = false;
                GameLogger.LogError($"SubUIModule.LoadPrefabAsync failed. Prefab={_prefabAddress}", Channel.UI);
                return;
            }

            AttachLoadedInstance(content);
            InitializeModule();
            SetViewActive(_isSelfShown);
            SyncVisibilityState();
        }

        private void AttachLoadedInstance(GameObject content)
        {
            _isLoaded = true;
            _loadedInstance = content;

            Transform moduleTransform = content.transform;
            moduleTransform.SetParent(_parent, false);
            moduleTransform.name = ExtractObjectName(_prefabAddress);
            moduleTransform.localScale = Vector3.one;
            if (moduleTransform is RectTransform rectTransform)
                StretchToFillParent(rectTransform);

            BindGui(moduleTransform);
            ApplyFullScreenMatch();
        }

        private void ReleaseLoadedInstance()
        {
            GameObject instance = _loadedInstance;
            _loadedInstance = null;
            UIAssetLoader.ReleaseInstance(instance);
        }

        private void SetViewActive(bool isActive)
        {
            if (_rootGUI == null)
                return;

            _rootGUI.Transform.SetActive(isActive);
        }

        private void SyncVisibilityState()
        {
            if (!_isInited || _isEffectiveShown == IsShown)
                return;

            _isEffectiveShown = IsShown;
            if (_isEffectiveShown)
            {
                StartListening();
                OnShow();
            }
            else
            {
                StopListening();
                OnHide();
            }

            NotifySubModulesParentVisibility();
        }
    }
}
