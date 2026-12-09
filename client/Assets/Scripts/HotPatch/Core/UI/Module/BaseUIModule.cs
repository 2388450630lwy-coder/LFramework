using System;
using System.Collections.Generic;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// UI 模块基类：负责 Prefab 加载、显示/隐藏、子模块与进出场动画。
    /// </summary>
    public abstract partial class BaseUIModule<T> : BaseGUILogic<T>, IUIModule where T : BaseGUI, new()
    {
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
                ReleaseBackMask();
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
            PlaceBackMask();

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
            PlaceBackMask();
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
            _isInited = true;
        }

        private void PlaceBackMask()
        {
            if (!IsShowMask || rootGUI == null)
                return;

            UIBackMask.Show(rootGUI.Transform, CloseOnMaskClick ? Hide : null);
        }

        private void ReleaseBackMask()
        {
            if (rootGUI == null)
                return;

            UIBackMask.Hide(rootGUI.Transform);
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
                ReleaseBackMask();
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));
                UIManager.Instance?.OnModuleSelfHide(this);
                return;
            }

            _isShow = false;
            ReleaseBackMask();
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

    internal static class UIBackMask
    {
        private const string NodeName = "BackMask";

        private static readonly Color MaskColor = new(0.025f, 0.018f, 0.06f, 0.85f);
        private static readonly List<Transform> _owners = new();
        private static readonly List<UnityAction> _clicks = new();

        private static GameObject _maskObject;
        private static Button _button;
        private static UnityAction _boundClick;

        public static void Show(Transform moduleTransform, UnityAction onClick)
        {
            int index = _owners.IndexOf(moduleTransform);
            if (index >= 0)
            {
                _owners.RemoveAt(index);
                _clicks.RemoveAt(index);
            }

            _owners.Add(moduleTransform);
            _clicks.Add(onClick);
            ApplyTop();
        }

        public static void Hide(Transform moduleTransform)
        {
            int index = _owners.IndexOf(moduleTransform);
            if (index < 0)
                return;

            _owners.RemoveAt(index);
            _clicks.RemoveAt(index);
            ApplyTop();
        }

        private static void ApplyTop()
        {
            if (_owners.Count == 0)
            {
                if (_maskObject != null)
                    _maskObject.SetActive(false);

                BindClick(null);
                return;
            }

            Transform moduleTransform = _owners[^1];
            EnsureMask();
            RectTransform maskTransform = (RectTransform)_maskObject.transform;
            Transform parent = moduleTransform.parent;
            if (maskTransform.parent != parent)
                maskTransform.SetParent(parent, false);

            int moduleIndex = moduleTransform.GetSiblingIndex();
            int maskIndex = maskTransform.GetSiblingIndex();
            int targetIndex = maskIndex < moduleIndex ? moduleIndex - 1 : moduleIndex;
            if (maskIndex != targetIndex)
                maskTransform.SetSiblingIndex(targetIndex);

            maskTransform.anchorMin = Vector2.zero;
            maskTransform.anchorMax = Vector2.one;
            maskTransform.offsetMin = Vector2.zero;
            maskTransform.offsetMax = Vector2.zero;
            _maskObject.layer = moduleTransform.gameObject.layer;
            _maskObject.SetActive(true);
            BindClick(_clicks[^1]);
        }

        private static void EnsureMask()
        {
            if (_maskObject != null)
                return;

            _maskObject = new GameObject(NodeName, typeof(RectTransform), typeof(Image));
            Image image = _maskObject.GetComponent<Image>();
            image.color = MaskColor;
            image.raycastTarget = true;
            _button = _maskObject.AddComponent<Button>();
            _button.transition = Selectable.Transition.None;
        }

        private static void BindClick(UnityAction onClick)
        {
            if (_boundClick == onClick)
                return;

            if (_boundClick != null)
                _button.RemoveClick(_boundClick);

            _boundClick = onClick;
            if (_boundClick != null)
                _button.SetClick(_boundClick);
        }
    }
}
