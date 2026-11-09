using System;

namespace Game.Core.Network
{
    public sealed class RpcException : Exception
    {
        public uint ErrorCode { get; }
        public long RequestId { get; }
        public uint RequestOpCode { get; }
        public uint ResponseOpCode { get; }

        public RpcException(uint errorCode, uint requestOpCode, long requestId = 0, uint responseOpCode = 0)
            : this(errorCode, requestOpCode, requestId, responseOpCode, "RPC call failed.")
        {
        }

        public RpcException(uint errorCode, uint requestOpCode, long requestId, uint responseOpCode, string message)
            : base($"{message} ErrorCode={errorCode}, RequestId={requestId}, RequestOpCode={requestOpCode}, ResponseOpCode={responseOpCode}")
        {
            ErrorCode = errorCode;
            RequestId = requestId;
            RequestOpCode = requestOpCode;
            ResponseOpCode = responseOpCode;
        }
    }
}
