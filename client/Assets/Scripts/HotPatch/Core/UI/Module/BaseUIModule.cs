using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    public abstract partial class BaseUIModule<T> : UIViewModule<T>, IUIModule where T : BaseGUI, new()
    {
        private readonly string _prefabAddress;

        private GameObject _loadedInstance;
        private Transform _parent;
        private CanvasGroup _inputGroup;
        private bool _defaultBlocksRaycasts;
        private bool _defaultInteractable;
        private bool _isShown;
        private bool _isInited;
        private bool _isDestroyed;

        public bool IsLoaded => _loadedInstance != null;
        public override bool IsShown => _isShown;
        public override bool IsDestroyed => _isDestroyed;
        public virtual float AutoDestroyTime => UIManager.DefaultAutoDestroyTime;
        protected virtual bool HasBackMask => false;
        protected virtual bool ShouldCloseOnMaskClick => true;

        Transform IUIModule.ViewTransform => _rootGUI.Transform;
        bool IUIModule.HasBackMask => HasBackMask;
        Action IUIModule.BackMaskClick => HasBackMask && ShouldCloseOnMaskClick ? Hide : null;

        protected BaseUIModule(string prefabAddress)
        {
            _prefabAddress = prefabAddress;
        }

        public void SetParent(Transform parent)
        {
            _parent = parent;
            if (IsLoaded && !IsPlayingExitAnim && _rootGUI.Transform.parent != parent)
                _rootGUI.Transform.SetParent(parent, false);
        }

        public virtual bool TryEnter()
        {
            return true;
        }

        public override void Hide()
        {
            UIManager.Instance?.Close(this);
        }

        public virtual void HideImmediately()
        {
            UIManager.Instance?.Close(this, shouldPlayExitAnim: false);
        }

        public override void Dispose()
        {
            try
            {
                StopListening();
                UnregisterAllEvents();
                if (_isInited)
                    OnDispose();

                DisposeSubModules();
            }
            finally
            {
                _isShown = false;
                _isInited = false;
                _isDestroyed = true;
                ResetAnimState();
                ClearGui();
                _inputGroup = null;

                GameObject instance = _loadedInstance;
                _loadedInstance = null;
                if (instance != null)
                    instance.SetActive(false);

                UIAssetLoader.ReleaseInstance(instance);
            }
        }

        async UniTask<bool> IUIModule.PrepareAsync(Transform parent, CancellationToken cancellationToken)
        {
            if (IsLoaded)
                return true;

            GameObject content = await UIAssetLoader.InstantiatePrefabAsync(_prefabAddress, parent);
            // YooAsset 加载完成后仍需领取并释放取消请求的实例。
            if (_isDestroyed || cancellationToken.IsCancellationRequested)
            {
                UIAssetLoader.ReleaseInstance(content);
                cancellationToken.ThrowIfCancellationRequested();
                return false;
            }

            if (content == null)
                return false;

            InitializeLoadedInstance(content);
            return true;
        }

        void IUIModule.OpenView(Action<IUIModule> applyArgs)
        {
            applyArgs?.Invoke(this);
            _isShown = true;
            if (!_isInited)
            {
                OnInit();
                _isInited = true;
            }

            if (IsPlayingExitAnim)
                StopExitAnim();

            _rootGUI.Transform.SetParent(_parent, false);
            _rootGUI.Transform.SetActive(true);
            StartListening();
            OnShow();
            NotifySubModulesParentVisibility();
            PlayEnterAnim();
        }

        void IUIModule.RefreshView(Action<IUIModule> applyArgs)
        {
            applyArgs?.Invoke(this);
            OnReShow();
        }

        void IUIModule.SuspendView()
        {
            _isShown = false;
            ApplyInputEnabled(false);
            _rootGUI.Transform.SetActive(false);
            StopListening();
            OnSuspend();
        }

        void IUIModule.ResumeView(object state)
        {
            _isShown = true;
            _rootGUI.Transform.SetActive(true);
            RestoreNavigationState(state);
            StartListening();
            OnResume();
        }

        void IUIModule.CloseView(bool playExitAnim)
        {
            bool shouldAnimate = _isShown && playExitAnim;
            _isShown = false;
            ApplyInputEnabled(false);
            try
            {
                StopListening();
                OnHide();
                NotifySubModulesParentVisibility();
                if (shouldAnimate)
                    TryPlayExitAnim();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.CloseView failed. Prefab={_prefabAddress}: {exception}", Channel.UI);
                ClearExitAnimTracking();
            }

            if (!IsPlayingExitAnim)
                DeactivateView();
        }

        void IUIModule.SetInputEnabled(bool isEnabled)
        {
            ApplyInputEnabled(isEnabled);
        }

        object IUIModule.CaptureState()
        {
            return CaptureNavigationState();
        }

        void IUIModule.RestoreState(object state)
        {
            RestoreNavigationState(state);
        }

        protected virtual void OnReShow() { }
        protected virtual void OnSuspend() { }
        protected virtual void OnResume() { }
        protected virtual object CaptureNavigationState() => null;
        protected virtual void RestoreNavigationState(object state) { }

        private void InitializeLoadedInstance(GameObject content)
        {
            _loadedInstance = content;
            content.SetActive(false);

            Transform view = content.transform;
            view.name = ExtractObjectName(_prefabAddress);
            view.localScale = Vector3.one;

            BindGui(view);
            ApplyFullScreenMatch();
            CacheAnimationTriggers(view);

            _inputGroup = view.GetOrAddComponent<CanvasGroup>();
            _defaultInteractable = _inputGroup.interactable;
            _defaultBlocksRaycasts = _inputGroup.blocksRaycasts;
            ApplyInputEnabled(false);
        }

        private void ApplyInputEnabled(bool isEnabled)
        {
            _inputGroup.interactable = isEnabled && _defaultInteractable;
            _inputGroup.blocksRaycasts = isEnabled && _defaultBlocksRaycasts;
        }

        private void DeactivateView()
        {
            _rootGUI.Transform.SetActive(false);
            SetParent(_parent);
        }
    }
}
