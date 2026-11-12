using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy.Network.Interface;

namespace Game.Core.Network
{
    public static class RpcExtensions
    {
        public static async UniTask<TResponse> CallRpcAsync<TRequest, TResponse>(this NetWorkManager network,
            TRequest request, int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            RpcResult<TResponse> result = await network.CallRpcWithResultAsync<TRequest, TResponse>(request,
                timeoutSeconds, cancellationToken);
            return result.GetResultOrThrow();
        }

        public static UniTask<RpcResult<TResponse>> CallRpcWithResultAsync<TRequest, TResponse>(this NetWorkManager network,
            TRequest request, int? timeoutSeconds = null, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            if (network == null)
                throw new ArgumentNullException(nameof(network));
            if (network.State == NetworkConnectionState.Disposed)
                throw new ObjectDisposedException(nameof(NetWorkManager));
            cancellationToken.ThrowIfCancellationRequested();
            if (!network.IsConnected)
                throw new InvalidOperationException("RPC client is not connected.");

            return network.RpcCaller.CallAsync<TRequest, TResponse>(network.Session, request, timeoutSeconds,
                cancellationToken);
        }
    }
}
