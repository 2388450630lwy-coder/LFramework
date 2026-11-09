using System;
using Fantasy.Network.Interface;

namespace Game.Core.Network
{
    public sealed class RpcResult<TResponse> where TResponse : class, IResponse
    {
        // Fantasy 的错误码是 uint；离线状态单独表示，不占用服务端错误码。
        public bool IsClientOffline { get; }
        public bool IsSuccess => !IsClientOffline && ErrorCode == 0;
        public uint ErrorCode { get; }
        public long RequestId { get; }
        public uint RequestOpCode { get; }
        public uint ResponseOpCode { get; }

        // 成功时响应由调用方释放；失败或迟到的响应由 RpcCaller 释放。
        public TResponse Response { get; }

        private RpcResult(TResponse response, uint errorCode, uint requestOpCode, long requestId,
            uint responseOpCode, bool isClientOffline)
        {
            Response = response;
            ErrorCode = errorCode;
            RequestId = requestId;
            RequestOpCode = requestOpCode;
            ResponseOpCode = responseOpCode;
            IsClientOffline = isClientOffline;
        }

        public static RpcResult<TResponse> Success(TResponse response, uint requestOpCode, long requestId = 0)
        {
            return new RpcResult<TResponse>(response, 0, requestOpCode, requestId, response.OpCode(), false);
        }

        public static RpcResult<TResponse> Failure(uint errorCode, uint requestOpCode, long requestId = 0,
            uint responseOpCode = 0)
        {
            return new RpcResult<TResponse>(null, errorCode, requestOpCode, requestId, responseOpCode, false);
        }

        internal static RpcResult<TResponse> ClientOffline(uint requestOpCode)
        {
            return new RpcResult<TResponse>(null, 0, requestOpCode, 0, 0, true);
        }

        public void ThrowIfError()
        {
            if (IsClientOffline)
                throw new InvalidOperationException($"RPC client is offline. RequestOpCode={RequestOpCode}");

            if (!IsSuccess)
                throw new RpcException(ErrorCode, RequestOpCode, RequestId, ResponseOpCode);
        }

        public TResponse GetResultOrThrow()
        {
            ThrowIfError();
            return Response;
        }
    }
}
