using Cysharp.Threading.Tasks;
using Game.Core.UI.View;
using UnityEngine;

namespace Game.Core.UI.Module
{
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
                content = await UIAssetLoader.InstantiatePrefabAsync(prefabAddress, parent);
            }
            finally
            {
                IsLoading = false;
            }

            if (!TryBindLoadedView(content, prefabAddress, parent))
                return false;

            InitializeModule();
            return true;
        }

        public void Show()
        {
            SetSelfShown(true);
        }

        public void Show(IUIData data)
        {
            UIData = data;
            if (IsListening)
                OnShow();
            else
                Show();
        }

        public override void Hide()
        {
            SetSelfShown(false);
            UIData = null;
        }

        protected override void ResetViewState()
        {
            _isParentShown = false;
            _isSelfShown = false;
            IsLoading = false;
        }

        public void OnParentVisibilityChanged(bool isParentShown)
        {
            _isParentShown = isParentShown;
            UpdateVisibility();
        }

        private void InitializeModule()
        {
            IsInitialized = true;
            OnInit();
            _rootGUI.Transform.SetActive(_isSelfShown);
        }

        private void SetSelfShown(bool isShown)
        {
            if (!IsInitialized || _isSelfShown == isShown)
                return;

            _isSelfShown = isShown;
            _rootGUI.Transform.SetActive(isShown);
            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            if (IsDestroyed || !IsInitialized)
                return;

            bool isVisible = IsShown;
            if (isVisible == IsListening)
                return;

            SetListening(isVisible);
            if (IsListening)
                OnShow();
            else
                OnHide();

            SetSubModulesVisible(IsShown);
        }
    }
}
