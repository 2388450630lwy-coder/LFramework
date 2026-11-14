using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy;
using Fantasy.Network.Interface;
using Game.Core;
using Game.Core.Network;
using Game.GamePlay.Model;

namespace Game.GamePlay.Service
{
    public sealed class PlayerService : GameService<PlayerService>
    {
        private readonly CancellationTokenSource _lifetimeCancellation = new();
        private bool _isDisposed;

        public bool IsBusy { get; private set; }

        public override void Dispose()
        {
            _isDisposed = true;
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        public UniTask<bool> LoadAsync()
        {
            return CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new C2G_GetPlayer(), response => response.Player);
        }

        public UniTask<bool> UpdateNicknameAsync(string nickname)
        {
            return CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new C2G_UpdateNickname { Nickname = nickname },
                response => response.Player);
        }

        private async UniTask<bool> CallAsync<TRequest, TResponse>(TRequest request, Func<TResponse, PlayerProfile> getProfile)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            if (_isDisposed || IsBusy || LoginService.Instance.IsBusy)
                return false;
            PlayerModel model = PlayerModel.Instance;
            if (LoginModel.Instance.State != LoginState.Succeeded || !NetWorkManager.Instance.IsConnected)
                return false;

            IsBusy = true;
            try
            {
                RpcResult<TResponse> result = await RpcHelper.CallWithResultAsync<TRequest, TResponse>(request,
                    cancellationToken: _lifetimeCancellation.Token);
                if (!result.IsSuccess)
                {
                    if (result.ErrorCode == 1005)
                    {
                        LoginModel.Instance.CancelLogin();
                        model.Reset();
                    }
                    return false;
                }
                TResponse response = result.Response;
                try
                {
                    model.Apply(getProfile(response));
                }
                finally
                {
                    response.Dispose();
                }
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
    }
}
