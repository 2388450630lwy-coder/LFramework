using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;

namespace Game.Core.UI.Module
{
    /// <summary>
    /// 子模块由父页面管理。父页面可见且子模块自身开启时才显示，实际可见性变化时触发 OnShow / OnHide。
    /// </summary>
    public abstract class SubUIModule<T> : UIViewModule<T>, ISubUIModule where T : BaseGUI, new()
    {
        private bool _isParentShown;
        private bool _isSelfShown;

        public bool IsLoading { get; private set; }
        public override bool IsShown => _isParentShown && _isSelfShown;

        public void Setup(Transform root, bool isParentShown, bool isSelfShown = true)
        {
            _isParentShown = isParentShown;
            _isSelfShown = isSelfShown;
            BindGui(root);
            InitializeModule();
        }

        public async UniTask<bool> LoadAsync(string prefabAddress, Transform parent, bool isParentShown)
        {
            if (IsDestroyed || IsLoading || IsInitialized)
                return false;

            _isParentShown = isParentShown;
            IsLoading = true;
            GameObject content;
            try
            {
                content = await InstantiateViewAsync(prefabAddress, parent);
            }
            finally
            {
                IsLoading = false;
            }

            if (!TryBindLoadedView(content, prefabAddress, parent))
                return false;

            // 切换成功后由父模块调用 Show，加载期间保留当前页签。
            InitializeModule();
            return true;
        }

        public void OnParentVisibilityChanged(bool isParentShown)
        {
            _isParentShown = isParentShown;
            SyncVisibilityState();
        }

        public void Show()
        {
            SetSelfShown(true);
        }

        public override void Hide()
        {
            SetSelfShown(false);
        }

        private void SetSelfShown(bool isShown)
        {
            if (!IsInitialized || _isSelfShown == isShown)
                return;

            _isSelfShown = isShown;
            _rootGUI.Transform.SetActive(isShown);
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
            if (IsListening)
                OnShow();
            else
                Show();
        }

        protected override void ResetViewState()
        {
            _isParentShown = false;
            _isSelfShown = false;
            IsLoading = false;
        }

        private void InitializeModule()
        {
            IsInitialized = true;
            OnInit();
            _rootGUI.Transform.SetActive(_isSelfShown);
        }

        private void SyncVisibilityState()
        {
            if (IsDestroyed || !IsInitialized || IsListening == IsShown)
                return;

            SetListening(IsShown);
            if (IsListening)
                OnShow();
            else
                OnHide();

            NotifySubModulesParentVisibility();
        }
    }
}
