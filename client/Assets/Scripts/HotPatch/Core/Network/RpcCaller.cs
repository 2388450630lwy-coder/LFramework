using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core.Network
{
    // 与 Fantasy Session 一样，调用和清理在 Unity 主线程执行。
    public sealed class RpcCaller : IDisposable
    {
        public const int DefaultTimeoutSeconds = 10;

        private readonly Dictionary<long, PendingRpcCall> _pendingCalls = new();
        private long _nextRequestId;
        private bool _isDisposed;

        public int DefaultTimeout { get; internal set; }
        public bool ProtocolLogging { get; internal set; }
        public int PendingCount => _pendingCalls.Count;
        public long SuccessCount { get; private set; }
        public long BusinessFailureCount { get; private set; }
        public long TimeoutCount { get; private set; }
        public long CancellationCount { get; private set; }

        public RpcCaller(int defaultTimeoutSeconds = DefaultTimeoutSeconds)
        {
            if (defaultTimeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(defaultTimeoutSeconds));

            DefaultTimeout = defaultTimeoutSeconds;
        }

        public long GenerateRequestId()
        {
            return Interlocked.Increment(ref _nextRequestId);
        }

        public UniTask<RpcResult<TResponse>> CallAsync<TRequest, TResponse>(Session session, TRequest request,
            int? timeoutSeconds = null, CancellationToken cancellationToken = default)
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
            cancellationToken.ThrowIfCancellationRequested();

            int timeout = timeoutSeconds ?? DefaultTimeout;
            if (timeout <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));

            // 此编号仅用于本地追踪，线上 RPC ID 和响应匹配由 Session.Call 负责。
            long requestId = GenerateRequestId();
            uint requestOpCode = request.OpCode();
            long startedAt = Stopwatch.GetTimestamp();
            long deadline = startedAt + (long)timeout * Stopwatch.Frequency;
            var completion = new UniTaskCompletionSource<RpcResult<TResponse>>();
            var pendingCall = new PendingRpcCall(deadline, cancellationToken,
                response => CompleteResponse(response, completion, requestId, requestOpCode),
                error => completion.TrySetException(error), () => completion.TrySetCanceled(cancellationToken),
                () => completion.TrySetException(new TimeoutException($"RPC call timed out. RequestId={requestId}, RequestOpCode={requestOpCode}, TimeoutSeconds={timeout}")));

            _pendingCalls.Add(requestId, pendingCall);
            if (ProtocolLogging)
                GameLogger.Log($"RPC Send. Session={session.RuntimeId}, RequestId={requestId}, OpCode={requestOpCode}, TimeoutSeconds={timeout}", Channel.NetWork);
            ReceiveResponseAsync(session, request, requestId, requestOpCode, startedAt).Forget(error =>
                GameLogger.LogError($"RpcCaller.ReceiveResponseAsync failed. RequestId={requestId}, Error={error}", Channel.NetWork));
            return completion.Task;
        }

        public void Update()
        {
            long now = Stopwatch.GetTimestamp();
            List<long> endedRequestIds = null;
            foreach (KeyValuePair<long, PendingRpcCall> entry in _pendingCalls)
            {
                if (!entry.Value.CancellationToken.IsCancellationRequested && entry.Value.Deadline > now)
                    continue;

                endedRequestIds ??= new List<long>();
                endedRequestIds.Add(entry.Key);
            }

            if (endedRequestIds == null)
                return;

            foreach (long requestId in endedRequestIds)
            {
                if (!_pendingCalls.Remove(requestId, out PendingRpcCall pendingCall))
                    continue;

                if (pendingCall.CancellationToken.IsCancellationRequested)
                {
                    CancellationCount++;
                    pendingCall.Cancel();
                }
                else
                {
                    TimeoutCount++;
                    pendingCall.Timeout();
                }
            }
        }

        public void Clear()
        {
            var pendingCalls = new List<PendingRpcCall>(_pendingCalls.Values);
            _pendingCalls.Clear();
            CancellationCount += pendingCalls.Count;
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

        private async UniTask ReceiveResponseAsync<TRequest>(Session session, TRequest request, long requestId,
            uint requestOpCode, long startedAt) where TRequest : IRequest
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
                {
                    CancellationCount++;
                    failedCall.Cancel();
                }
                else
                {
                    failedCall.Fail(error);
                }
                return;
            }

            if (ProtocolLogging)
            {
                double elapsedMs = (Stopwatch.GetTimestamp() - startedAt) * 1000d / Stopwatch.Frequency;
                GameLogger.Log($"RPC Receive. Session={session.RuntimeId}, RequestId={requestId}, OpCode={requestOpCode}, ElapsedMs={elapsedMs:F1}", Channel.NetWork);
            }

            if (_pendingCalls.Remove(requestId, out PendingRpcCall pendingCall))
            {
                pendingCall.Complete(response);
                return;
            }

            // Session.Call 无公开单请求取消接口；继续消费超时/取消后的迟到响应。
            response?.Dispose();
        }

        private void CompleteResponse<TResponse>(IResponse response,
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
                BusinessFailureCount++;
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

            SuccessCount++;
            completion.TrySetResult(RpcResult<TResponse>.Success(typedResponse, requestOpCode, requestId));
        }

        private sealed class PendingRpcCall
        {
            public long Deadline { get; }
            public CancellationToken CancellationToken { get; }
            public Action<IResponse> Complete { get; }
            public Action<Exception> Fail { get; }
            public Action Cancel { get; }
            public Action Timeout { get; }

            public PendingRpcCall(long deadline, CancellationToken cancellationToken, Action<IResponse> complete,
                Action<Exception> fail, Action cancel, Action timeout)
            {
                Deadline = deadline;
                CancellationToken = cancellationToken;
                Complete = complete;
                Fail = fail;
                Cancel = cancel;
                Timeout = timeout;
            }
        }
    }
}
