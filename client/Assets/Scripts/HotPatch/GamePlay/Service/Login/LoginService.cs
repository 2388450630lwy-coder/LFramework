using System;
using Cysharp.Threading.Tasks;
using Fantasy;
using Game.Core;
using Game.Core.Network;
using Game.GamePlay.Model;
using Game.Logger;

namespace Game.GamePlay.Service
{
    public class LoginService : GameService<LoginService>
    {
        public async UniTask<bool> LoginAsync(string account, string password)
        {
            try
            {
                LoginModel.Instance.BeginLogin(account);
                using var request = C2G_Login.Create();
                request.Account = account;
                request.Password = password;
                using G2C_Login response = await RpcHelper.CallAsync<C2G_Login, G2C_Login>(request);

                LoginModel.Instance.ApplyResponse(account, response.ErrorCode, response.Token);
                GameLogger.Log($"LoginService login success. Account={account}", Logger.Channel.NetWork);
                return true;
            }
            catch (RpcException error)
            {
                LoginModel.Instance.ApplyResponse(account, error.ErrorCode, null);
                GameLogger.LogWarning($"LoginService login failed. Account={account}, ErrorCode={error.ErrorCode}", Logger.Channel.NetWork);
                return false;
            }
            catch (TimeoutException error)
            {
                LoginModel.Instance.ApplyNetworkFailure(account);
                GameLogger.LogError($"LoginService.LoginAsync timeout. State={LoginModel.Instance.State}, " + $"ErrorType={error.GetType().Name}", Logger.Channel.NetWork);
                return false;
            }
        }
    }
}
