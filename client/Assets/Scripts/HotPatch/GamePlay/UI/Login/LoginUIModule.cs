using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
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
            if (_testLoginTriggered)
                return;

            _testLoginTriggered = true;
            TestLoginOnShowAsync().Forget();
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        private async UniTaskVoid TestLoginOnShowAsync()
        {
            if (!NetWorkManager.TryGetInstance(out _))
            {
                GameLogger.LogError("LoginUIModule test login skipped, NetWorkManager is not ready.", Game.Logger.Channel.NetWork);
                return;
            }

            bool success = await LoginAsync(TestAccount, TestPassword);
            GameLogger.Log(
                success
                    ? $"LoginUIModule test login OK. Account={TestAccount}"
                    : $"LoginUIModule test login failed. Account={TestAccount}",
                Game.Logger.Channel.NetWork);
        }

        public async UniTask<bool> LoginAsync(string account, string password)
        {
            if (!NetWorkManager.TryGetInstance(out var netWorkManager))
            {
                GameLogger.LogError("LoginUIModule.LoginAsync failed, NetWorkManager is not ready.", Game.Logger.Channel.NetWork);
                return false;
            }

            try
            {
                var response = await netWorkManager.LoginAsync(account, password);
                return response.ErrorCode == 0;
            }
            catch (System.Exception ex)
            {
                GameLogger.LogError($"LoginUIModule.LoginAsync exception. Error={ex}", Game.Logger.Channel.NetWork);
                return false;
            }
        }
    }
}
