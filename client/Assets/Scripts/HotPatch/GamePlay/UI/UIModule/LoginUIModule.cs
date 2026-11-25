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
        }

        protected override void AddInitEventListener()
        {
            rootGUI.BtnEnterGame.SetClick(OnClickEnterGame);
            rootGUI.InputAccount.onSubmit.AddListener(OnAccountSubmit);
        }

        protected override void RemoveInitEventListener()
        {
            rootGUI.BtnEnterGame.SetClick(null);
            rootGUI.InputAccount.onSubmit.RemoveListener(OnAccountSubmit);
        }

        protected override void OnShow()
        {
            string account = LoginModel.Instance.Account;
            if (string.IsNullOrEmpty(account))
                account = LocalDataPrefs.Global.GetString(LastAccountPrefsKey);
            rootGUI.InputAccount.SetTextWithoutNotify(account);
            RefreshUI();
        }

        protected override void AddShowEventListener()
        {
            RegisterEvent<LoginStateChangedEvent>(OnLoginStateChanged);
        }

        protected override void RemoveShowEventListener()
        {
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
            if (IsShow && rootGUI != null)
                RefreshUI();
        }

        private void OnClickEnterGame()
        {
            if (_isSubmitting || !rootGUI.ObjDirectLogin.activeSelf || LoginModel.Instance.State == LoginState.LoggingIn)
                return;

            if (LoginModel.Instance.State == LoginState.Succeeded)
            {
                UIManager.Instance.Open(UIModuleName.LOBBY_MODULE, isClearActivates: true);
                return;
            }

            string account = rootGUI.InputAccount.text.Trim();
            if (string.IsNullOrEmpty(account))
                return;

            _isSubmitting = true;
            RefreshUI();
            LoginModel.Instance.LoginAsync(account).ContinueWith(isSuccess =>
            {
                _isSubmitting = false;
                if (IsShow && !IsDestroy)
                    RefreshUI();

                if (isSuccess)
                {
                    LocalDataPrefs.Global.SetString(LastAccountPrefsKey, account);
                    UIManager.Instance.Open(UIModuleName.LOBBY_MODULE, isClearActivates: true);
                }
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
