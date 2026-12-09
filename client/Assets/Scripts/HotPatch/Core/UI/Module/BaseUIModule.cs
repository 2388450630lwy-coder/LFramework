using System;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// UI 模块基类：负责 Prefab 加载、显示/隐藏、子模块与进出场动画。
    /// </summary>
    public abstract partial class BaseUIModule<T> : BaseGUILogic<T>, IUIModule where T : BaseGUI, new()
    {
        private const string BackMaskNodeName = "BackMask";

        private static readonly Color BackMaskColor = new(0.025f, 0.018f, 0.06f, 0.78f);

        private readonly string _moduleName;

        private GameObject _loadedInstance;
        private Action _replayShowData;
        private Transform _parent;
        private float _loadingStartTime;
        private bool _isShow;
        private bool _isLoaded;
        private bool _isLoading;
        private bool _isInited;
        private bool _isDestroyed;

        public string Name => _moduleName;
        public bool IsLoaded => _isLoaded;
        public override bool IsShow => _isShow;
        public override bool IsDestroy => _isDestroyed;
        public virtual float AutoDestroyTime => UIManager.DefaultAutoDestroyTime;
        protected virtual bool IsShowMask => false;
        protected virtual bool CloseOnMaskClick => true;

        protected BaseUIModule(string moduleName)
        {
            _moduleName = moduleName;
        }

        public void SetParent(Transform parent)
        {
            _parent = parent;
            if (_isLoaded && !IsPlayingExitAnim && rootGUI.Transform.parent != parent)
                rootGUI.Transform.SetParent(parent, false);
        }

        public virtual bool TryEnter()
        {
            return true;
        }

        public override void Show()
        {
            _replayShowData = null;
            ShowModule();
        }

        public void Show<TData>(TData data)
        {
            if (this is not IShowHandler<TData> handler)
            {
                GameLogger.LogError($"{GetType()} --> Show failed, no handler for {typeof(TData).Name}.", Channel.UI);
                return;
            }

            _replayShowData = () => handler.OnShowData(data);
            _replayShowData();
            ShowModule();
        }

        public void RestoreShow()
        {
            _replayShowData?.Invoke();
            ShowModule(playEnterAnim: false);
        }

        public override void Hide()
        {
            HideInternal(playExitAnim: true);
        }

        public virtual void HideImmediately()
        {
            HideInternal(playExitAnim: false);
        }

        public override void Dispose()
        {
            try
            {
                if (_isInited)
                    RemoveShowEventListener();

                UnregisterAllEvents();
                if (_isInited)
                {
                    OnDispose();
                    DisposeSubModules();
                }
            }
            finally
            {
                _isShow = false;
                _isLoaded = false;
                _isLoading = false;
                _isInited = false;
                _isDestroyed = true;
                _replayShowData = null;
                ResetAnimState();
                ClearGUI();
                ReleaseLoadedInstance();
            }
        }

        protected virtual void OnInit() { }

        protected virtual void OnShow() { }

        protected virtual void AddShowEventListener() { }

        protected virtual void RemoveShowEventListener() { }

        protected virtual void OnHide() { }

        protected virtual void OnDispose() { }

        protected virtual void ShowGUI(bool playEnterAnim)
        {
            if (IsPlayingExitAnim)
            {
                StopExitAnim();
                playEnterAnim = true;
            }

            rootGUI.Transform.SetParent(_parent, false);
            rootGUI.Transform.SetActive(true);
            rootGUI.Transform.SetAsLastSibling();

            AddShowEventListener();
            OnShow();
            RefreshSubModuleActive();

            if (playEnterAnim)
                PlayEnterAnim();

            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        protected virtual void OnReShow()
        {
            rootGUI.Transform.SetAsLastSibling();
            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        private void ShowModule(bool playEnterAnim = true)
        {
            if (_isShow && _isInited)
            {
                OnReShow();
                return;
            }

            _isShow = true;
            if (_isLoaded)
                ApplyLoadedGUI(playEnterAnim: playEnterAnim);
            else
                LoadPrefab();
        }

        private void LoadPrefab()
        {
            if (_isLoaded || _isLoading)
                return;

            _isLoading = true;
            _loadingStartTime = Time.realtimeSinceStartup;
            UIAssetLoader.LoadPrefab(_moduleName, OnLoadModule);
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
                GameLogger.LogError($"BaseUIModule load failed. Module={_moduleName}", Channel.UI);
                HideImmediately();
                return;
            }

            float loadDuration = Time.realtimeSinceStartup - _loadingStartTime;
            GameLogger.Log($"UIModule [{_moduleName}] loaded in {Math.Round(loadDuration * 1000)}ms", Channel.UI);
            ApplyLoadedGUI(content);
        }

        private void ApplyLoadedGUI(GameObject content = null, bool playEnterAnim = true)
        {
            try
            {
                if (content != null)
                {
                    _loadedInstance = content;
                    Transform moduleTransform = content.transform;

                    int slashIndex = _moduleName.LastIndexOf('/');
                    moduleTransform.name = slashIndex < 0 ? _moduleName : _moduleName.Substring(slashIndex + 1);
                    moduleTransform.localScale = Vector3.one;

                    SetGUI(moduleTransform);
                    LoadMatchScreen();
                    CacheAnimationTriggers(moduleTransform);
                    _isLoaded = true;
                }

                if (_isShow)
                {
                    bool shouldPlayEnterAnim = playEnterAnim || !_isInited;
                    EnsureInitialized();
                    ShowGUI(shouldPlayEnterAnim);
                }
                else
                {
                    rootGUI.Transform.SetParent(_parent, false);
                    rootGUI.Transform.SetActive(false);
                }
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.ApplyLoadedGUI failed. Module={_moduleName}, Error={exception}", Channel.UI);
                if (!_isLoaded)
                {
                    ClearGUI();
                    ReleaseLoadedInstance();
                }

                HideImmediately();
            }
        }

        private void EnsureInitialized()
        {
            if (_isInited)
                return;

            OnInit();
            ApplyBackMask();
            _isInited = true;
        }

        private void ApplyBackMask()
        {
            if (!IsShowMask)
                return;

            var maskObject = new GameObject(BackMaskNodeName, typeof(RectTransform), typeof(Image))
            {
                layer = rootGUI.GameObject.layer
            };
            RectTransform rectTransform = (RectTransform)maskObject.transform;
            rectTransform.SetParent(rootGUI.Transform, false);
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.SetAsFirstSibling();

            maskObject.GetComponent<Image>().color = BackMaskColor;
            if (!CloseOnMaskClick)
                return;

            Button button = maskObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.SetClick(Hide);
        }

        private void HideInternal(bool playExitAnim)
        {
            if (!_isShow && !_isLoading)
            {
                if (!playExitAnim && IsPlayingExitAnim)
                {
                    StopExitAnim();
                    DeactivateView();
                }

                return;
            }

            if (_isLoading)
            {
                if (!_isShow)
                    return;

                _isShow = false;
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));
                UIManager.Instance?.OnModuleSelfHide(this);
                return;
            }

            _isShow = false;
            if (_isInited)
                RunHideLifecycle(playExitAnim);
            else
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));

            UIManager.Instance?.OnModuleSelfHide(this);
        }

        private void RunHideLifecycle(bool playExitAnim)
        {
            try
            {
                RemoveShowEventListener();
                OnHide();
                RefreshSubModuleActive();

                if (playExitAnim && TryPlayExitAnim())
                    DisableExitInteraction();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.RunHideLifecycle failed. Module={_moduleName}, Error={exception}", Channel.UI);
                _exitAnimCount = 0;
            }

            if (!IsPlayingExitAnim)
                DeactivateView();

            BroadcastEvent(new UIModuleHiddenEvent(_moduleName));
        }

        private void DeactivateView()
        {
            if (rootGUI != null)
                rootGUI.Transform.SetActive(false);

            RestoreExitInteraction();
            SetParent(_parent);
        }

        private void ReleaseLoadedInstance()
        {
            GameObject instance = _loadedInstance;
            _loadedInstance = null;
            UIAssetLoader.ReleaseInstance(instance);
        }
    }
}
