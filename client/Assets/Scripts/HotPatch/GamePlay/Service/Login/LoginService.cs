using System;
using System.Threading;
using cfg;
using Cysharp.Threading.Tasks;
using Fantasy;
using Game.Core;
using Game.Core.Network;
using Game.GamePlay.Model;
using Game.Logger;

namespace Game.GamePlay.Service
{
    internal enum AuthenticationResult
    {
        Succeeded,
        RetryableFailure,
        Rejected,
    }

    public class LoginService : GameService<LoginService>
    {
        private readonly CancellationTokenSource _lifetimeCancellation = new();
        private bool _isDisposed;

        public override void Dispose()
        {
            _isDisposed = true;
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        public async UniTask<bool> RegisterAsync(string account)
        {
            if (_isDisposed)
                return false;

            try
            {
                var request = new C2G_Register { Account = account };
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
        }

        internal async UniTask<AuthenticationResult> AuthenticateAsync(string account, long expectedPlayerId = 0)
        {
            if (_isDisposed)
                return AuthenticationResult.RetryableFailure;

            var network = NetWorkManager.Instance;
            CancellationToken token = _lifetimeCancellation.Token;
            try
            {
                if (!await network.ConnectGateAsync(token) || !network.IsConnected)
                    return AuthenticationResult.RetryableFailure;

                var session = network.Session;
                var sessionId = session.RuntimeId;
                var request = new C2G_Login { Account = account, IsTestLogin = UnityEngine.Application.isEditor };
                RpcResult<G2C_Login> result = expectedPlayerId == 0
                    ? await RpcHelper.CallWithResultAsync<C2G_Login, G2C_Login>(request, cancellationToken: token)
                    : await network.CallRpcWithResultAsync<C2G_Login, G2C_Login>(request, cancellationToken: token);
                using G2C_Login response = result.Response;
                if (token.IsCancellationRequested || network.Session != session || session.RuntimeId != sessionId
                    || !network.IsConnected)
                    return AuthenticationResult.RetryableFailure;

                if (!result.IsSuccess)
                {
                    return result.ErrorCode is ErrorCodes.ErrorInvalidAccount or ErrorCodes.ErrorInvalidPassword
                        or ErrorCodes.ErrorInvalidCredentials or ErrorCodes.ErrorLoginRequired
                        ? AuthenticationResult.Rejected : AuthenticationResult.RetryableFailure;
                }

                if (string.IsNullOrEmpty(response.Token) || response.Player == null || response.Player.PlayerId == 0
                    || (expectedPlayerId != 0 && response.Player.PlayerId != expectedPlayerId))
                    return AuthenticationResult.Rejected;

                PlayerModel.Instance.Apply(response.Player);
                LoginModel.Instance.ApplyAuthenticated(account, response.Token);
                return AuthenticationResult.Succeeded;
            }
            catch (OperationCanceledException)
            {
                return AuthenticationResult.RetryableFailure;
            }
            catch (TimeoutException)
            {
                return AuthenticationResult.RetryableFailure;
            }
            catch (Exception error)
            {
                GameLogger.LogError($"LoginService.AuthenticateAsync failed. Error={error}", Logger.Channel.NetWork);
                return AuthenticationResult.RetryableFailure;
            }
        }
    }
}
