using System;
using cfg;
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
        public UniTask<bool> LoadAsync()
        {
            return CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new C2G_GetPlayer(), response => response.Player);
        }

        public UniTask<bool> UpdateNicknameAsync(string nickname)
        {
            return CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new C2G_UpdateNickname { Nickname = nickname },
                response => response.Player);
        }

        public UniTask<bool> SetAppearanceAsync(ItemType itemType, int appearanceId)
        {
            var request = new C2G_SetAppearance { ItemType = (int)itemType, AppearanceId = appearanceId };
            return CallAsync<C2G_SetAppearance, G2C_SetAppearance>(request, response => response.Player);
        }

        private async UniTask<bool> CallAsync<TRequest, TResponse>(TRequest request, Func<TResponse, PlayerProfile> getProfile)
            where TRequest : IRequest
            where TResponse : class, IResponse, IDisposable
        {
            if (LoginModel.Instance.State != LoginState.Succeeded || !NetWorkManager.Instance.IsConnected)
                return false;

            var network = NetWorkManager.Instance;
            var session = network.Session;
            var sessionId = session.RuntimeId;
            try
            {
                RpcResult<TResponse> result = await RpcHelper.CallWithResultAsync<TRequest, TResponse>(request);
                if (!result.IsSuccess)
                    return false;

                using TResponse response = result.Response;
                if (!network.IsConnected || network.Session != session || session.RuntimeId != sessionId
                    || LoginModel.Instance.State != LoginState.Succeeded)
                    return false;

                PlayerModel.Instance.Apply(getProfile(response));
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
    }
}
