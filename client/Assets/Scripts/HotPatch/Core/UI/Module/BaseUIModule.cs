using System;
using UIComponents.UIAnim;
using Game.Core;
using Game.Logger;
using Game.Core.UI.Internal;
using Game.Core.UI.View;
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
        protected DateTime _loadingStartTime;
        protected Transform _parent;
        protected bool _isInited;
        protected bool _hideMainHud;


        public string Name => _moduleName;
        public Transform Root => _rootGUI?.Transform;
        public virtual bool IsModal => _rootGUI?.BtnPopupBack != null && _rootGUI.BtnPopupBack.isActiveAndEnabled;
        public bool IsLoaded => _isLoaded;
        public override bool IsShow => _isShow;
        public virtual bool CanShow => _canShow;
        public bool HideMainHud => _hideMainHud;
        public float AutoDestroyTime => _autoDestroyTime;
        public override bool IsDestroy => _isDestroyed;
        public bool IsLoading => _isLoading;


        public BaseUIModule(string moduleName)
        {
            _moduleName = moduleName;
            _path = BasicResPath.GetUIPath(moduleName);
            _autoDestroyTime = UIModuleManager.DefaultAutoDestroyTime;
        }


        public virtual void InitSceneUI()
        {
        }

        public void SetParent(Transform parent, bool hideMainHud = false)
        {
            _parent = parent;
            _hideMainHud = hideMainHud;
            if (_isLoaded)
                rootGUI.Transform.SetParent(_parent, false);
        }

        public void SetParent(Transform parent)
        {
            SetParent(parent, _hideMainHud);
        }

        public void SetAutoDestroyTime(float time)
        {
            _autoDestroyTime = time;
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public override void Dispose()
        {
            _isDestroyed = true;
            if (_isShow)
                RefreshPresentation();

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
            catch (Exception e)
            {
                GameLogger.LogError($"{GetType()} --> Dispose error. ex:{e}", Channel.UI);
            }

            Recycle();
            _isLoaded = false;
            _isLoading = false;
            _isPlayingExitAnim = false;
            _isInited = false;
            _rootGUI = null;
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
            _loadingStartTime = DateTime.Now;
            UIAssetLoader.LoadPrefab(_path, OnLoadModule);
        }

        private void OnLoadModule(GameObject content)
        {
            _isLoading = false;
            if (content == null)
            {
                GameLogger.LogError($"BaseUIModule load failed. Module={_moduleName}, Path={_path}", Channel.UI);
                return;
            }

            TimeSpan loadDuration = DateTime.Now - _loadingStartTime;
            GameLogger.Log($"UIModule [{_moduleName}] loaded in {Math.Round(loadDuration.TotalMilliseconds)}ms", Channel.UI);

            _isLoaded = true;
            _loadedInstance = content;
            Transform moduleTransform = content.transform;

            int slashIdx = _moduleName.LastIndexOf('/');
            moduleTransform.name = slashIdx < 0 ? _moduleName : _moduleName.Substring(slashIdx + 1);
            moduleTransform.localScale = Vector3.one;

            try
            {
                SetGUI(moduleTransform);
            }
            catch (Exception e)
            {
                GameLogger.LogError(e.ToString(), Channel.UI);
            }

            LoadMatchScreen(moduleTransform);
            CacheAnimationTriggers(moduleTransform);
            NotifyLoadComplete();

            if (_isShow)
                TryInitAndShowAfterLoad();
            else
            {
                rootGUI.Transform.SetParent(_parent, false);
                rootGUI.Transform.SetActive(false);
            }
        }

        private void NotifyLoadComplete()
        {
            BroadcastEvent(new UIGuiLoadedEvent(_moduleName));
        }

        private void Recycle()
        {
            if (_loadedInstance == null)
                return;

            UIAssetLoader.ReleaseInstance(_loadedInstance);
            _loadedInstance = null;
            _isLoaded = false;
        }


        public override void Init()
        {
            if (_isInited)
                return;

            OnInit();
            AddInitEventListener();
            rootGUI.BtnPopupBack.SetClick(OnClickPopopBack);
            _isInited = true;
            _isFirstShow = true;
        }

        private void OnClickPopopBack()
        {
            Hide();
        }

        public override void Show()
        {
            if (_isShow && _isInited)
            {
                OnReShow();
                return;
            }

            _isShow = true;
            if (_isLoaded)
            {
                Init();
                ShowGUI();
            }
            else
            {
                DoLoad();
            }
        }

        public void Show<TData>(TData data)
        {
            if (this is not IShowHandler<TData> handler)
            {
                GameLogger.LogError($"{GetType()} --> Show failed, no handler for {typeof(TData).Name}.", Channel.UI);
                return;
            }

            handler.OnShowData(data);
            Show();
        }

        public override void Hide()
        {
            if (!_isShow && !_isLoading)
                return;

            if (TryFinishHideWhileLoading())
                return;

            _isShow = false;
            RefreshPresentation();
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
            RefreshPresentation();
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

            RefreshPresentation();
            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        private void TryInitAndShowAfterLoad()
        {
            try
            {
                Init();
            }
            catch (Exception e)
            {
                GameLogger.LogError(e.ToString(), Channel.UI);
            }

            try
            {
                ShowGUI();
            }
            catch (Exception e)
            {
                GameLogger.LogError(e.ToString(), Channel.UI);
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
            }
            catch (Exception ex)
            {
                GameLogger.LogError($"{GetType()} --> RunHideLifecycle error. ex:{ex}", Channel.UI);
            }

            if (playExitAnim)
            {
                CheckPlayExitAnim();
                if (!_isPlayingExitAnim)
                    SetDeactive();
            }
            else
            {
                SetDeactive();
            }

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
            if (_disableAnimPlayingCount > 0)
                return;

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


        protected virtual void OnReShow()
        {
            rootGUI.Transform.SetAsLastSibling();
            RefreshPresentation();
            BroadcastEvent(new UIModuleShownEvent(_moduleName));
        }

        protected void RefreshPresentation()
        {
            UIModuleManager.NotifyPresentationChanged();
        }

        protected abstract void OnInit();

        protected virtual void AddInitEventListener() { }

        protected virtual void RemoveInitEventListener() { }

        protected abstract void OnShow();

        protected virtual void AddShowEventListener() { }

        protected virtual void RemoveShowEventListener() { }

        protected abstract void OnHide();

        protected abstract void OnDispose();
    }
}
