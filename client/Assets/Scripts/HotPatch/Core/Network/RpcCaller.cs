using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Game.Logger;

namespace Game.Core.Network
{
    // 与 Fantasy Session 一样，调用和清理在 Unity 主线程执行。
    public sealed class RpcCaller : IDisposable
    {
        public const int DefaultTimeoutSeconds = 10;

        private readonly Dictionary<long, PendingRpcCall> _pendingCalls = new();
        private readonly int _defaultTimeoutSeconds;
        private long _nextRequestId;
        private bool _isDisposed;

        public RpcCaller(int defaultTimeoutSeconds = DefaultTimeoutSeconds)
        {
            if (defaultTimeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(defaultTimeoutSeconds));

            _defaultTimeoutSeconds = defaultTimeoutSeconds;
        }

        public long GenerateRequestId()
        {
            return Interlocked.Increment(ref _nextRequestId);
        }

        public UniTask<RpcResult<TResponse>> CallAsync<TRequest, TResponse>(Session session, TRequest request,
            int? timeoutSeconds = null)
            where TRequest : IRequest
            where TResponse : class, IResponse
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(RpcCaller));
            if (session == null)
                throw new ArgumentNullException(nameof(session));
            if (session.IsDisposed)
                throw new ObjectDisposedException(nameof(session));
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            int timeout = timeoutSeconds ?? _defaultTimeoutSeconds;
            if (timeout <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));

            // 此编号仅用于本地追踪，线上 RPC ID 的分配和响应匹配由 Session.Call 负责。
            long requestId = GenerateRequestId();
            uint requestOpCode = request.OpCode();
            long deadline = Stopwatch.GetTimestamp() + (long)timeout * Stopwatch.Frequency;
            var completion = new UniTaskCompletionSource<RpcResult<TResponse>>();
            var pendingCall = new PendingRpcCall(deadline,
                response => CompleteResponse(response, completion, requestId, requestOpCode),
                error => completion.TrySetException(error), () => completion.TrySetCanceled(),
                () => completion.TrySetException(new TimeoutException($"RPC call timed out. RequestId={requestId}, RequestOpCode={requestOpCode}, TimeoutSeconds={timeout}")));

            _pendingCalls.Add(requestId, pendingCall);
            ReceiveResponseAsync(session, request, requestId).Forget(error =>
                GameLogger.LogError($"RpcCaller.ReceiveResponseAsync failed. RequestId={requestId}, Error={error}", Game.Logger.Channel.NetWork));
            return completion.Task;
        }

        public void Update()
        {
            long now = Stopwatch.GetTimestamp();
            List<long> expiredRequestIds = null;
            foreach (KeyValuePair<long, PendingRpcCall> entry in _pendingCalls)
            {
                if (entry.Value.Deadline > now)
                    continue;

                expiredRequestIds ??= new List<long>();
                expiredRequestIds.Add(entry.Key);
            }

            if (expiredRequestIds == null)
                return;

            foreach (long requestId in expiredRequestIds)
            {
                if (_pendingCalls.Remove(requestId, out PendingRpcCall pendingCall))
                    pendingCall.Timeout();
            }
        }

        public void Clear()
        {
            var pendingCalls = new List<PendingRpcCall>(_pendingCalls.Values);
            _pendingCalls.Clear();
            foreach (PendingRpcCall pendingCall in pendingCalls)
                pendingCall.Cancel();
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            Clear();
        }

        private async UniTask ReceiveResponseAsync<TRequest>(Session session, TRequest request, long requestId)
            where TRequest : IRequest
        {
            IResponse response;
            try
            {
                response = await session.Call(request);
            }
            catch (Exception error)
            {
                if (!_pendingCalls.Remove(requestId, out PendingRpcCall failedCall))
                    return;

                if (session.IsDisposed)
                    failedCall.Cancel();
                else
                    failedCall.Fail(error);
                return;
            }

            if (_pendingCalls.Remove(requestId, out PendingRpcCall pendingCall))
            {
                pendingCall.Complete(response);
                return;
            }

            // 超时或清理后仍消费 Fantasy 的响应，避免迟到消息泄漏到对象池之外。
            response?.Dispose();
        }

        private static void CompleteResponse<TResponse>(IResponse response,
            UniTaskCompletionSource<RpcResult<TResponse>> completion, long requestId, uint requestOpCode)
            where TResponse : class, IResponse
        {
            if (response == null)
            {
                completion.TrySetException(new InvalidOperationException($"RPC response is null. RequestId={requestId}, RequestOpCode={requestOpCode}"));
                return;
            }

            uint responseOpCode = response.OpCode();
            if (response.ErrorCode != 0)
            {
                uint errorCode = response.ErrorCode;
                response.Dispose();
                completion.TrySetResult(RpcResult<TResponse>.Failure(errorCode, requestOpCode, requestId, responseOpCode));
                return;
            }

            if (response is not TResponse typedResponse)
            {
                string responseType = response.GetType().Name;
                response.Dispose();
                completion.TrySetException(new InvalidOperationException($"RPC response type mismatch. RequestId={requestId}, RequestOpCode={requestOpCode}, Expected={typeof(TResponse).Name}, Actual={responseType}"));
                return;
            }

            completion.TrySetResult(RpcResult<TResponse>.Success(typedResponse, requestOpCode, requestId));
        }

        private sealed class PendingRpcCall
        {
            public long Deadline { get; }
            public Action<IResponse> Complete { get; }
            public Action<Exception> Fail { get; }
            public Action Cancel { get; }
            public Action Timeout { get; }

            public PendingRpcCall(long deadline, Action<IResponse> complete, Action<Exception> fail, Action cancel,
                Action timeout)
            {
                Deadline = deadline;
                Complete = complete;
                Fail = fail;
                Cancel = cancel;
                Timeout = timeout;
            }
        }
    }
}
