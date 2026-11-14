using System;
using System.Threading;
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
        private readonly CancellationTokenSource _lifetimeCancellation = new();
        private bool _isDisposed;

        public bool IsBusy { get; private set; }

        protected override void OnInit()
        {
            EventManager.Instance.RegisterEvent<NetworkStateChangedEvent>(this, OnNetworkStateChanged);
        }

        public override void Dispose()
        {
            _isDisposed = true;
            EventManager.Instance?.UnregisterEvent(this);
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        public async UniTask<bool> RegisterAsync(string account, string password)
        {
            if (_isDisposed || IsBusy || PlayerService.Instance.IsBusy)
                return false;

            IsBusy = true;
            try
            {
                var request = new C2G_Register { Account = account, Password = password };
                RpcResult<G2C_Register> result = await RpcHelper.CallWithResultAsync<C2G_Register, G2C_Register>(request,
                    cancellationToken: _lifetimeCancellation.Token);
                if (!result.IsSuccess)
                    return false;
                using G2C_Register response = result.Response;
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        public UniTask<bool> LoginAsync(string account, string password)
        {
            return LoginAsync(account, password, isTestLogin: false);
        }

        public UniTask<bool> TestLoginAsync(string account)
        {
            return LoginAsync(account, string.Empty, isTestLogin: true);
        }

        private async UniTask<bool> LoginAsync(string account, string password, bool isTestLogin)
        {
            if (_isDisposed || IsBusy || PlayerService.Instance.IsBusy)
                return false;

            IsBusy = true;
            try
            {
                PlayerModel.Instance.Reset();
                LoginModel.Instance.BeginLogin(account);
                var request = new C2G_Login { Account = account, Password = password, IsTestLogin = isTestLogin };
                RpcResult<G2C_Login> result = await RpcHelper.CallWithResultAsync<C2G_Login, G2C_Login>(request,
                    cancellationToken: _lifetimeCancellation.Token);
                if (!result.IsSuccess)
                {
                    if (result.IsClientOffline)
                        LoginModel.Instance.ApplyNetworkFailure(account);
                    else
                        LoginModel.Instance.ApplyResponse(account, result.ErrorCode, null);
                    return false;
                }
                using G2C_Login response = result.Response;

                PlayerModel.Instance.Apply(response.Player);
                LoginModel.Instance.ApplyResponse(account, response.ErrorCode, response.Token);
                GameLogger.Log($"LoginService login success. Account={account}", Logger.Channel.NetWork);
                return true;
            }
            catch (OperationCanceledException)
            {
                if (!_isDisposed)
                    LoginModel.Instance.ApplyNetworkFailure(account);
                return false;
            }
            catch (TimeoutException error)
            {
                LoginModel.Instance.ApplyNetworkFailure(account);
                GameLogger.LogError($"LoginService.LoginAsync timeout. State={LoginModel.Instance.State}, " + $"ErrorType={error.GetType().Name}", Logger.Channel.NetWork);
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OnNetworkStateChanged(NetworkStateChangedEvent change)
        {
            if (change.PreviousState == NetworkConnectionState.Connected
                && change.CurrentState != NetworkConnectionState.Connected)
            {
                LoginModel.Instance.CancelLogin();
                PlayerModel.Instance.Reset();
            }
        }
    }
}
