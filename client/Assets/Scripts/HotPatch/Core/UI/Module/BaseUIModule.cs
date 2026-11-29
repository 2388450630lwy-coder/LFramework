using System;
using Game.Core;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
using Game.Logger;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// UI 模块基类：负责 Prefab 加载、显示/隐藏、子模块与进出场动画。
    /// </summary>
    public abstract class BaseUIModule<T> : BaseGUILogic<T>, IUIModule where T : BaseGUI, new()
    {
        private GameObject _loadedInstance;
        private UIAnimationCommonTrigger[] _animationTriggerList;
        private Action _replayShowData;
        private int _disableAnimPlayingCount;
        private bool _isPlayingExitAnim;
        private float _autoDestroyTime;

        protected string _moduleName;
        protected bool _isShow;
        protected bool _isFirstShow;
        protected bool _canShow = true;
        protected string _path;
        protected bool _isDestroyed;
        protected bool _isLoaded;
        protected bool _isLoading;
        protected float _loadingStartTime;
        protected Transform _parent;
        protected bool _isInited;

        public string Name => _moduleName;
        public bool IsLoaded => _isLoaded;
        public override bool IsShow => _isShow;
        public virtual bool CanShow => _canShow;
        public float AutoDestroyTime => _autoDestroyTime;
        public override bool IsDestroy => _isDestroyed;
        public bool IsLoading => _isLoading;

        protected BaseUIModule(string moduleName)
        {
            _moduleName = moduleName;
            _path = BasicResPath.GetUIPath(moduleName);
            _autoDestroyTime = UIModuleManager.DefaultAutoDestroyTime;
        }

        public void SetParent(Transform parent)
        {
            _parent = parent;
            if (_isLoaded)
                rootGUI.Transform.SetParent(_parent, false);
        }

        public void SetAutoDestroyTime(float time)
        {
            _autoDestroyTime = time;
        }

        public override void Dispose()
        {
            try
            {
                if (_isInited)
                {
                    RemoveInitEventListener();
                    RemoveShowEventListener();
                }

                UnregisterAllEvents();
                if (_isInited)
                {
                    OnDispose();
                    DisposeSubModule();
                }
            }
            finally
            {
                _isShow = false;
                _isLoaded = false;
                _isLoading = false;
                _isPlayingExitAnim = false;
                _isInited = false;
                _isDestroyed = true;
                _replayShowData = null;
                _rootGUI = null;
                Recycle();
            }
        }

        public virtual void DoLoad()
        {
            if (_isLoaded)
            {
                NotifyLoadComplete();
                return;
            }

            if (_isLoading)
                return;

            _isLoading = true;
            _loadingStartTime = Time.realtimeSinceStartup;
            UIAssetLoader.LoadPrefab(_path, OnLoadModule);
        }

        public override void Init()
        {
            if (_isInited)
                return;

            OnInit();
            AddInitEventListener();
            rootGUI.BtnPopupBack.SetClick(OnClickPopupBack);
            _isInited = true;
            _isFirstShow = true;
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
            ShowModule();
        }

        public override void Hide()
        {
            if (!_isShow && !_isLoading)
                return;

            if (TryFinishHideWhileLoading())
                return;

            _isShow = false;
            if (_isInited)
                RunHideLifecycle(playExitAnim: true);
            else
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));

            BroadcastEvent(new UIModuleHideEvent(_moduleName));
        }

        public virtual void HideImmediately()
        {
            if (!_isShow && !_isLoading)
                return;

            if (TryFinishHideWhileLoading())
                return;

            _isShow = false;
            StopExitAnim();
            if (_isInited)
                RunHideLifecycle(playExitAnim: false);
            else
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));

            BroadcastEvent(new UIModuleHideEvent(_moduleName));
        }

        protected virtual void ShowGUI()
        {
            rootGUI.Transform.SetParent(_parent, false);
            rootGUI.Transform.SetActive(true);
            rootGUI.Transform.SetAsLastSibling();

            AddShowEventListener();
            OnShow();
            RefreshSubModuleActive();
            _isFirstShow = false;

            if (_isPlayingExitAnim)
            {
                StopExitAnim();
                PlayEnterAnim();
            }

            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        protected virtual void OnReShow()
        {
            rootGUI.Transform.SetAsLastSibling();
            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        protected abstract void OnInit();

        protected virtual void AddInitEventListener() { }

        protected virtual void RemoveInitEventListener() { }

        protected abstract void OnShow();

        protected virtual void AddShowEventListener() { }

        protected virtual void RemoveShowEventListener() { }

        protected abstract void OnHide();

        protected abstract void OnDispose();

        private void ShowModule()
        {
            if (_isShow && _isInited)
            {
                OnReShow();
                return;
            }

            _isShow = true;
            if (_isLoaded)
                ApplyLoadedGUI();
            else
                DoLoad();
        }

        private void OnClickPopupBack()
        {
            Hide();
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
                GameLogger.LogError($"BaseUIModule load failed. Module={_moduleName}, Path={_path}", Channel.UI);
                HideImmediately();
                return;
            }

            float loadDuration = Time.realtimeSinceStartup - _loadingStartTime;
            GameLogger.Log($"UIModule [{_moduleName}] loaded in {Math.Round(loadDuration * 1000)}ms", Channel.UI);

            ApplyLoadedGUI(content);
        }

        private void NotifyLoadComplete()
        {
            BroadcastEvent(new UIGuiLoadedEvent(_moduleName));
        }

        private void Recycle()
        {
            GameObject instance = _loadedInstance;
            _loadedInstance = null;
            UIAssetLoader.ReleaseInstance(instance);
        }

        private void ApplyLoadedGUI(GameObject content = null)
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
                    LoadMatchScreen(moduleTransform);
                    CacheAnimationTriggers(moduleTransform);
                    _isLoaded = true;
                    NotifyLoadComplete();
                }

                if (_isShow)
                {
                    Init();
                    ShowGUI();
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
                    _rootGUI = null;
                    Recycle();
                }

                HideImmediately();
            }
        }

        private bool TryFinishHideWhileLoading()
        {
            if (!_isLoading)
                return false;

            if (_isShow)
            {
                _isShow = false;
                BroadcastEvent(new UIModuleHiddenEvent(_moduleName));
                BroadcastEvent(new UIModuleHideEvent(_moduleName));
            }

            return true;
        }

        private void RunHideLifecycle(bool playExitAnim)
        {
            try
            {
                RemoveShowEventListener();
                OnHide();
                RefreshSubModuleActive();

                if (playExitAnim)
                    CheckPlayExitAnim();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.RunHideLifecycle failed. Module={_moduleName}, Error={exception}", Channel.UI);
                _isPlayingExitAnim = false;
            }

            if (!playExitAnim || !_isPlayingExitAnim)
                SetDeactive();

            BroadcastEvent(new UIModuleHiddenEvent(_moduleName));
        }

        private void CacheAnimationTriggers(Transform root)
        {
            if (root == null)
                return;

            _animationTriggerList = root.GetComponentsInChildren<UIAnimationCommonTrigger>();
        }

        private void CheckPlayExitAnim()
        {
            _isPlayingExitAnim = false;
            if (_animationTriggerList == null)
                return;

            _disableAnimPlayingCount = 0;
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggerList)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _isPlayingExitAnim = true;
                _disableAnimPlayingCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }
        }

        private void OnExitAnimFinished()
        {
            _disableAnimPlayingCount--;
            if (_disableAnimPlayingCount <= 0)
                SetDeactive();
        }

        private void SetDeactive()
        {
            if (_rootGUI != null)
                _rootGUI.Transform.SetActive(false);

            _isPlayingExitAnim = false;
            BroadcastEvent(new UIModuleDeactiveEvent(_moduleName));
        }

        private void StopExitAnim()
        {
            if (!_isPlayingExitAnim || _animationTriggerList == null)
                return;

            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggerList)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }

            _disableAnimPlayingCount = 0;
            _isPlayingExitAnim = false;
        }

        private void PlayEnterAnim()
        {
            if (_animationTriggerList == null)
                return;

            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggerList)
            {
                if (animTrigger.HasEnableAnim())
                    animTrigger.PlayEnableAnims();
            }
        }
    }
}
