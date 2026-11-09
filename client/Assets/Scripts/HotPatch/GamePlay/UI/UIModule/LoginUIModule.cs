using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using Game.GamePlay.Service;
using Game.Logger;

namespace Game.GamePlay.UI
{
    public class LoginUIModule : BaseUIModule<LoginGUI>
    {
        private const string TestAccount = "demo";
        private const string TestPassword = "demo";
        private bool _testLoginTriggered;

        public LoginUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            RegisterEvent<LoginStateChangedEvent>(OnLoginStateChanged);
            RefreshUI();

            if (_testLoginTriggered)
                return;

            _testLoginTriggered = true;
            TestLoginOnShowAsync().Forget();
        }

        protected override void OnHide()
        {
            UnregisterAllEvents();
        }

        protected override void OnDispose()
        {
        }

        private async UniTaskVoid TestLoginOnShowAsync()
        {
            bool success = await LoginAsync(TestAccount, TestPassword);
            GameLogger.Log(success ? $"LoginUIModule test login OK. Account={TestAccount}"
                : $"LoginUIModule test login failed. Account={TestAccount}", Game.Logger.Channel.NetWork);
        }

        public async UniTask<bool> LoginAsync(string account, string password)
        {
            return await LoginModel.Instance.LoginAsync(account, password);
        }

        private void OnLoginStateChanged(LoginStateChangedEvent evt)
        {
            if (IsShow && rootGUI != null)
                RefreshUI();
        }

        private void RefreshUI()
        {
        }
    }
}
