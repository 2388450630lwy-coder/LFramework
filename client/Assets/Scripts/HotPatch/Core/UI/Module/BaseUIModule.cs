using System;
using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using UnityEngine.EventSystems;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// 由 UIManager 管理的独立页面。打开和关闭走 OnShow / OnHide，留在栈内的页面挂起和恢复走 OnSuspend / OnResume。
    /// </summary>
    public abstract partial class BaseUIModule<T> : UIViewModule<T>, IUIModule where T : BaseGUI, new()
    {
        private readonly string _guiName;

        private Transform _targetParent;
        private bool _isShown;
        private CanvasGroup _blockedGroup;
        private bool _savedInteractable;
        private bool _savedBlocksRaycasts;

        public bool IsLoaded => LoadedInstance != null;
        public override bool IsShown => _isShown;

        /// <summary>
        /// 关闭后在池中保留的秒数。0 表示立即销毁，负值表示常驻一个空闲实例。
        /// </summary>
        public virtual float AutoDestroyTime => UIManager.DefaultAutoDestroyTime;

        protected virtual bool HasBackMask => false;
        protected virtual bool BlocksInputBelow => HasBackMask;
        protected virtual bool ShouldCloseOnMaskClick => true;

        Transform IUIModule.ViewTransform => _rootGUI.Transform;
        bool IUIModule.HasBackMask => HasBackMask;
        bool IUIModule.BlocksInputBelow => BlocksInputBelow;
        bool IUIModule.IsInputBlocked => _blockedGroup != null;
        Action IUIModule.BackMaskClick => HasBackMask && ShouldCloseOnMaskClick ? Hide : null;

        protected BaseUIModule(string guiName)
        {
            _guiName = guiName;
        }

        /// <summary>打开或重新进入已有页面前检查是否允许进入。返回 false 时保留原栈。</summary>
        public virtual bool TryEnter()
        {
            return true;
        }

        /// <summary>栈顶页面可先处理返回，例如退出当前页签。返回 true 时不再出栈。</summary>
        public virtual bool TryHandleBack()
        {
            return false;
        }

        public override void Hide()
        {
            UIManager.Instance?.Close(this);
        }

        /// <summary>已有页面应用新的打开参数后刷新。若页面原先挂起，先恢复再刷新。</summary>
        protected virtual void OnReShow() { }

        /// <summary>暂时离开可见范围。此时已停用视图并移除显示期间的监听，保留页签和页面状态。</summary>
        protected virtual void OnSuspend() { }

        /// <summary>栈内页面重新可见并恢复监听后，补刷挂起期间可能变化的数据。</summary>
        protected virtual void OnResume() { }

        public void SetParent(Transform parent)
        {
            // 退出动画需要在原图层播放，结束后再移到回收层。
            _targetParent = parent;
            if (IsLoaded && !IsPlayingExitAnim && _rootGUI.Transform.parent != parent)
                _rootGUI.Transform.SetParent(parent, false);
        }

        public void SetInputBlocked(bool isBlocked)
        {
            if (isBlocked == (_blockedGroup != null))
                return;

            if (!isBlocked)
            {
                _blockedGroup.interactable = _savedInteractable;
                _blockedGroup.blocksRaycasts = _savedBlocksRaycasts;
                _blockedGroup = null;
                return;
            }

            _blockedGroup = LoadedInstance.GetOrAddComponent<CanvasGroup>();
            _savedInteractable = _blockedGroup.interactable;
            _savedBlocksRaycasts = _blockedGroup.blocksRaycasts;
            _blockedGroup.interactable = false;
            _blockedGroup.blocksRaycasts = false;

            EventSystem system = EventSystem.current;
            GameObject selected = system?.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(_rootGUI.Transform))
                system.SetSelectedGameObject(null);
        }

        async UniTask<bool> IUIModule.LoadAsync(Transform parent)
        {
            if (IsLoaded)
                return true;

            GameObject content = await InstantiateViewAsync(_guiName, parent);
            if (!TryBindLoadedView(content, _guiName))
                return false;

            CacheAnimationTriggers(content.transform);
            return true;
        }

        void IUIModule.Show(Action<IUIModule> applyArgs)
        {
            applyArgs?.Invoke(this);
            _isShown = true;
            if (!IsInitialized)
            {
                OnInit();
                IsInitialized = true;
            }

            if (IsPlayingExitAnim)
                StopExitAnim();

            SetInputBlocked(false);
            _rootGUI.Transform.SetParent(_targetParent, false);
            _rootGUI.Transform.SetActive(true);
            SetListening(true);
            OnShow();
            NotifySubModulesParentVisibility();
            PlayEnterAnim();
        }

        void IUIModule.ReShow(Action<IUIModule> applyArgs)
        {
            applyArgs?.Invoke(this);
            OnReShow();
        }

        void IUIModule.Suspend()
        {
            SetInputBlocked(true);
            _isShown = false;
            _rootGUI.Transform.SetActive(false);
            SetListening(false);
            OnSuspend();
            NotifySubModulesParentVisibility();
        }

        void IUIModule.Resume()
        {
            _isShown = true;
            _rootGUI.Transform.SetActive(true);
            SetListening(true);
            OnResume();
            NotifySubModulesParentVisibility();
        }

        void IUIModule.HideView(bool shouldPlayExitAnim)
        {
            SetInputBlocked(true);
            bool shouldAnimate = _isShown && shouldPlayExitAnim;
            _isShown = false;
            try
            {
                SetListening(false);
                OnHide();
                NotifySubModulesParentVisibility();
                if (shouldAnimate)
                    PlayExitAnim();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.HideView failed. Prefab={_guiName}: {exception}", Channel.UI);
                _pendingExitAnimCount = 0;
            }

            if (!IsPlayingExitAnim)
                DeactivateView();
        }

        protected override void ResetViewState()
        {
            _isShown = false;
            _blockedGroup = null;
            ResetAnimState();
        }

        private void DeactivateView()
        {
            _rootGUI.Transform.SetActive(false);
            SetParent(_targetParent);
        }
    }
}
