

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy.Network.Interface;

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

            return await network.CallRpcWithResultAsync<TRequest, TResponse>(request, timeoutSeconds, cancellationToken);
        }
    }
}
