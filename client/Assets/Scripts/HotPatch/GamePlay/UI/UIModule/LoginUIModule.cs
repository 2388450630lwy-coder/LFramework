using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class LoginUIModule : BaseUIModule<LoginGUI>
    {
        private bool _isSubmitting;
        public LoginUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
            var isTestMode = Application.isEditor;
            _rootGUI.ObjDirectLogin.SetActive(isTestMode);
            _rootGUI.ObjChannelLogin.SetActive(!isTestMode);
        }

        protected override void OnShow()
        {
            string account = LoginModel.Instance.Account;
            if (string.IsNullOrEmpty(account))
                account = LoginModel.Instance.LastAccount;
            _rootGUI.InputAccount.SetTextWithoutNotify(account);
            RefreshUI();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnAnnouncement.SetClick(OnClickAnnouncement);
            _rootGUI.BtnEnterGame.SetClick(OnClickEnterGame);
            _rootGUI.InputAccount.onSubmit.AddListener(OnAccountSubmit);
            RegisterEvent<LoginStateChangedEvent>(OnLoginStateChanged);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnAnnouncement.SetClick(null);
            _rootGUI.BtnEnterGame.SetClick(null);
            _rootGUI.InputAccount.onSubmit.RemoveListener(OnAccountSubmit);
            UnregisterEvent<LoginStateChangedEvent>(OnLoginStateChanged);
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        public async UniTask<bool> RegisterAsync(string account)
        {
            return await LoginModel.Instance.RegisterAsync(account);
        }

        private void OnLoginStateChanged(LoginStateChangedEvent evt)
        {
            if (IsShown && _rootGUI != null)
                RefreshUI();
        }

        private void OnClickAnnouncement()
        {
            UIManager.Instance.Navigate(UIModuleName.ANNOUNCEMENT_MODULE);
        }

        private void OnClickEnterGame()
        {
            if (_isSubmitting || !_rootGUI.ObjDirectLogin.activeSelf || LoginModel.Instance.State == LoginState.LoggingIn)
                return;

            string account = _rootGUI.InputAccount.text.Trim();
            if (string.IsNullOrEmpty(account))
                return;

            _isSubmitting = true;
            RefreshUI();
            LoginModel.Instance.LoginAsync(account).ContinueWith(isSuccess =>
            {
                _isSubmitting = false;
                if (IsShown && !IsDestroyed)
                    RefreshUI();

                if (isSuccess)
                    UIManager.Instance.Navigate(UIModuleName.LOBBY_MODULE);
            }).Forget();
        }

        private void OnAccountSubmit(string account)
        {
            OnClickEnterGame();
        }


        private void RefreshUI()
        {
            LoginState state = LoginModel.Instance.State;
            bool isBusy = _isSubmitting || state == LoginState.LoggingIn;
            bool canLogin = !isBusy && state != LoginState.Succeeded;
            _rootGUI.InputAccount.interactable = canLogin;
            _rootGUI.BtnEnterGame.interactable = canLogin;
        }
    }
}
