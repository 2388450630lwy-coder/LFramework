using System;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using Game.GamePlay.Service;
using Game.Logger;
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

        public async UniTask<bool> LoginAsync(string account)
        {
            return await LoginService.Instance.LoginAsync(account);
        }

        private void OnLoginStateChanged(LoginStateChangedEvent evt)
        {
            if (IsShow && rootGUI != null)
                RefreshUI();
        }

        private async void OnClickEnterGame()
        {
            if (_isSubmitting || !rootGUI.ObjDirectLogin.activeSelf || LoginService.Instance.IsBusy)
                return;

            string account = rootGUI.InputAccount.text.Trim();
            if (string.IsNullOrEmpty(account))
                return;

            _isSubmitting = true;
            RefreshUI();
            try
            {
                if (await LoginAsync(account))
                    LocalDataPrefs.Global.SetString(LastAccountPrefsKey, account);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"LoginUIModule.LoginAsync failed. ErrorType={error.GetType().Name}", Game.Logger.Channel.UI);
            }
            finally
            {
                _isSubmitting = false;
                if (IsShow && !IsDestroy)
                    RefreshUI();
            }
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
