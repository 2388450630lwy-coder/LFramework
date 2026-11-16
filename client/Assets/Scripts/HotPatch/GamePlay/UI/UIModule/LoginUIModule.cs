using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class LoginUIModule : BaseUIModule<LoginGUI>
    {
        private const string LastAccountPrefsKey = "LoginLastAccount";

        private bool _isSubmitting;

        public LoginUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            var isTestMode = Application.isEditor;
            rootGUI.ObjDirectLogin.SetActive(isTestMode);
            rootGUI.ObjChannelLogin.SetActive(!isTestMode);
            rootGUI.BtnEnterGame.SetClick(OnClickEnterGame);
            rootGUI.InputAccount.onSubmit.AddListener(OnAccountSubmit);
        }

        protected override void OnShow()
        {
            RegisterEvent<LoginStateChangedEvent>(OnLoginStateChanged);
            string account = LoginModel.Instance.Account;
            if (string.IsNullOrEmpty(account))
                account = LocalDataPrefs.Global.GetString(LastAccountPrefsKey);
            rootGUI.InputAccount.SetTextWithoutNotify(account);
            RefreshUI();
        }

        protected override void OnHide()
        {
            UnregisterAllEvents();
        }

        protected override void OnDispose()
        {
            UnregisterAllEvents();
            rootGUI.BtnEnterGame.SetClick(null);
            rootGUI.InputAccount.onSubmit.RemoveListener(OnAccountSubmit);
        }

        public async UniTask<bool> RegisterAsync(string account)
        {
            return await LoginModel.Instance.RegisterAsync(account);
        }

        private void OnLoginStateChanged(LoginStateChangedEvent evt)
        {
            if (IsShow && rootGUI != null)
                RefreshUI();
        }

        private void OnClickEnterGame()
        {
            if (_isSubmitting || !rootGUI.ObjDirectLogin.activeSelf || LoginModel.Instance.State == LoginState.LoggingIn)
                return;

            string account = rootGUI.InputAccount.text.Trim();
            if (string.IsNullOrEmpty(account))
                return;

            _isSubmitting = true;
            RefreshUI();
            LoginModel.Instance.LoginAsync(account).ContinueWith(isSuccess =>
            {
                if (isSuccess)
                {
                    LocalDataPrefs.Global.SetString(LastAccountPrefsKey, account);
                    UIManager.Instance.Open(UIModuleName.LOBBY_MODULE);
                }

                _isSubmitting = false;
                if (IsShow && !IsDestroy)
                    RefreshUI();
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
            rootGUI.InputAccount.interactable = canLogin;
            rootGUI.BtnEnterGame.interactable = canLogin;
        }
    }
}
