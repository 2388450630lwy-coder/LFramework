
using System;
using System.Threading;
using cfg;
using Cysharp.Threading.Tasks;
using Fantasy.Network.Interface;
using Game.Core;
using Game.GamePlay.UI;

namespace Game.Core.Network
{
    public static class RpcHelper
    {
        public static UniTask<TResponse> CallAsync<TRequest, TResponse>(TRequest request,
            int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            return CallRpcAsync<TRequest, TResponse>(request, timeoutSeconds, cancellationToken);
        }

        public static UniTask<RpcResult<TResponse>> CallWithResultAsync<TRequest, TResponse>(TRequest request,
            int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            return CallRpcWithResultAsync<TRequest, TResponse>(request, timeoutSeconds, cancellationToken);
        }

        public static async UniTask<TResponse> CallRpcAsync<TRequest, TResponse>(TRequest request,
            int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            RpcResult<TResponse> result = await CallRpcWithResultAsync<TRequest, TResponse>(request, timeoutSeconds,
                cancellationToken);
            return result.GetResultOrThrow();
        }

        public static async UniTask<RpcResult<TResponse>> CallRpcWithResultAsync<TRequest, TResponse>(TRequest request,
            int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            cancellationToken.ThrowIfCancellationRequested();
            NetWorkManager network = NetWorkManager.Instance;
            if (network == null || !await network.ConnectGateAsync(cancellationToken))
                return RpcResult<TResponse>.ClientOffline(request.OpCode());

            RpcResult<TResponse> result = await network.CallRpcWithResultAsync<TRequest, TResponse>(request, timeoutSeconds, cancellationToken);
            TryShowErrorToast(result);
            return result;
        }

        private static void TryShowErrorToast<TResponse>(RpcResult<TResponse> result)
            where TResponse : class, IResponse
        {
            if (result.IsClientOffline || result.IsSuccess || result.ErrorCode == 0)
                return;

            ConfigDataManager config = ConfigDataManager.Instance;
            if (config == null || !config.IsLoaded || config.TbErrorCode == null)
                return;

            ErrorCode errorCode = config.TbErrorCode.GetOrDefault((int)result.ErrorCode);
            if (errorCode == null || string.IsNullOrEmpty(errorCode.LocalizationKey))
                return;

            ToastHelper.InfoKey(errorCode.LocalizationKey);
        }
    }
}
