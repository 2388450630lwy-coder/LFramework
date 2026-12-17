using System;
using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    /// <summary>挂起保留数据，关闭清空数据。</summary>
    public abstract class BaseUIModule<T> : UIViewModule<T>, IUIModule where T : BaseGUI, new()
    {
        private readonly string _guiName;
        private readonly UIAnimation _animation;

        private Action _syncModel;
        private Transform _targetParent;
        private bool _isShown;

        public bool IsPlayingExitAnim => _animation.IsPlayingExit;
        public bool IsLoaded => LoadedInstance != null;
        public override bool IsShown => _isShown;

        /// <summary>回池保留秒数。0 立即销毁，负值常驻一个空闲实例。</summary>
        public virtual float AutoDestroyTime => UIModulePool.DefaultAutoDestroyTime;

        protected virtual bool HasBackMask => false;

        IUIData IUIModule.UIData
        {
            get => UIData;
            set => UIData = value;
        }

        Transform IUIModule.ViewTransform => _rootGUI.Transform;
        bool IUIModule.HasBackMask => HasBackMask;

        protected BaseUIModule(string guiName)
        {
            _guiName = guiName;
            _animation = new UIAnimation(DeactivateView);
        }

        public virtual bool TryEnter(IUIData data)
        {
            return true;
        }

        public override void Hide()
        {
            UIManager.Instance?.Close(this);
        }

        public void SetParent(Transform parent)
        {
            // 退出动画结束后再移入回收层。
            _targetParent = parent;
            if (IsLoaded && !IsPlayingExitAnim && _rootGUI.Transform.parent != parent)
                _rootGUI.Transform.SetParent(parent, false);
        }

        async UniTask<bool> IUIModule.LoadAsync(Transform parent)
        {
            if (IsLoaded)
                return true;

            GameObject content = await UIAssetLoader.InstantiatePrefabAsync(_guiName, parent);
            if (!TryBindLoadedView(content, _guiName))
                return false;

            _animation.Bind(content.transform, _rootGUI.Main);
            return true;
        }

        void IUIModule.Show(IUIData data)
        {
            UIData = data;
            _isShown = true;
            if (!IsInitialized)
            {
                OnInit();
                IsInitialized = true;
            }

            if (IsPlayingExitAnim)
                _animation.StopExit();

            _rootGUI.Transform.SetParent(_targetParent, false);
            ActivateView(shouldSyncModel: false);
            _animation.PlayEnter();
        }

        void IUIModule.Refresh(IUIData data)
        {
            // Free 浮层不经过导航栈，刷新失败时也要还原数据。
            var previousData = UIData;
            UIData = data;
            try
            {
                OnShow();
            }
            catch
            {
                UIData = previousData;
                GameLogger.LogError("Refresh OnShow Failed", Channel.UI);
            }
        }

        void IUIModule.Suspend()
        {
            if (!_isShown)
                return;

            _isShown = false;
            _rootGUI.Transform.SetActive(false);
            SetListening(false);
            SetSubModulesVisible(_isShown);
        }

        void IUIModule.Resume(IUIData data)
        {
            if (_isShown)
                return;

            if (data != null)
                UIData = data;

            _isShown = true;
            ActivateView(shouldSyncModel: data == null);
        }

        void IUIModule.Close(bool shouldPlayExitAnim)
        {
            bool isShownAtClose = _isShown;
            _isShown = false;
            try
            {
                SetListening(false);
                OnHide();
                if (isShownAtClose)
                    SetSubModulesVisible(_isShown);

                if (isShownAtClose && shouldPlayExitAnim)
                    _animation.PlayExit();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BaseUIModule.Close failed. Prefab={_guiName}: {exception}", Channel.UI);
                _animation.StopExit();
            }
            finally
            {
                UIData = null;
            }

            if (!IsPlayingExitAnim)
                DeactivateView();
        }

        protected override void ResetViewState()
        {
            _isShown = false;
            _animation.Clear();
        }

        /// <summary>无参恢复时同步挂起期间的模型变化。</summary>
        protected void BindModelEvent<TEvent>(Action<TEvent> handler, Action sync)
        {
            RegisterEvent(handler);
            _syncModel += sync;
        }

        private void ActivateView(bool shouldSyncModel)
        {
            _rootGUI.Transform.SetActive(true);
            try
            {
                SetListening(true);
                if (shouldSyncModel)
                    _syncModel?.Invoke();
                else
                    OnShow();
            }
            finally
            {
                _syncModel = null;
            }

            SetSubModulesVisible(_isShown);
        }

        private void DeactivateView()
        {
            _rootGUI.Transform.SetActive(false);
            SetParent(_targetParent);
        }
    }
}
