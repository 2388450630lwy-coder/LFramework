using Cysharp.Threading.Tasks;
using Game.Core;
using Game.GamePlay.Model;
using Game.GamePlay.UI;

namespace Game.GamePlay.Controller
{
    public static class LogoutController
    {
        public static async UniTask LogoutAsync()
        {
            if (ScenesManager.Instance.IsBusy)
                return;

            var login = LoginModel.Instance;
            if ((login.State == LoginState.Succeeded && NetWorkManager.Instance.IsConnected)
                || login.State == LoginState.SessionExpired)
            {
                login.ClearLoginData(LoginState.LoggingOut);
                NetWorkManager.Instance.Disconnect();
            }
            else if (login.State != LoginState.LoggingOut)
                return;

            if (await ScenesManager.Instance.LoadSingleAsync(SceneLocations.GameApp))
                GameInit.Instance.RestartGameCenter();
            else
                ToastHelper.WarningKey("ui.logout.return_failed", duration: 5f);
        }
    }
}
