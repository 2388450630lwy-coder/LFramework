using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine.Networking;

namespace Game.Core.Internal
{
    internal sealed class HttpRequestQueue
    {
        private readonly Queue<HttpWorkItem> _pendingQueue = new();
        private readonly Dictionary<long, HttpWorkItem> _activeMap = new();
        private int _activeCount;
        private int _maxConcurrentRequests;

        public int ActiveCount => _activeCount;
        public int PendingCount => _pendingQueue.Count;

        public HttpRequestQueue(int maxConcurrentRequests)
        {
            SetMaxConcurrentRequests(maxConcurrentRequests);
        }

        public void SetMaxConcurrentRequests(int maxConcurrentRequests)
        {
            if (maxConcurrentRequests <= 0)
                maxConcurrentRequests = 1;

            _maxConcurrentRequests = maxConcurrentRequests;
        }

        public HttpRequestHandle Enqueue(HttpWorkItem workItem)
        {
            if (workItem == null)
                return new HttpRequestHandle(0);

            _pendingQueue.Enqueue(workItem);
            TryStartNext();
            return new HttpRequestHandle(workItem.Id);
        }

        public void Update()
        {
            TryStartNext();
        }

        public bool Cancel(long requestId)
        {
            if (requestId <= 0)
                return false;

            if (_activeMap.TryGetValue(requestId, out HttpWorkItem activeItem))
            {
                AbortWorkItem(activeItem);
                CompleteWorkItem(activeItem, HttpResponse.Failure(0, "Request cancelled."));
                return true;
            }

            if (!TryRemovePending(requestId, out HttpWorkItem pendingItem))
                return false;

            CompleteWorkItem(pendingItem, HttpResponse.Failure(0, "Request cancelled."));
            return true;
        }

        public void CancelAll()
        {
            while (_pendingQueue.Count > 0)
            {
                HttpWorkItem pendingItem = _pendingQueue.Dequeue();
                CompleteWorkItem(pendingItem, HttpResponse.Failure(0, "Request cancelled."));
            }

            if (_activeMap.Count == 0)
                return;

            var activeItems = new List<HttpWorkItem>(_activeMap.Values);
            for (int i = 0; i < activeItems.Count; i++)
            {
                HttpWorkItem activeItem = activeItems[i];
                AbortWorkItem(activeItem);
                CompleteWorkItem(activeItem, HttpResponse.Failure(0, "Request cancelled."));
            }
        }

        private void TryStartNext()
        {
            while (_activeCount < _maxConcurrentRequests && _pendingQueue.Count > 0)
            {
                HttpWorkItem workItem = _pendingQueue.Dequeue();
                if (workItem.IsCompleted)
                    continue;

                _activeMap[workItem.Id] = workItem;
                _activeCount++;
                RunWorkItemAsync(workItem).Forget();
            }
        }

        private async UniTaskVoid RunWorkItemAsync(HttpWorkItem workItem)
        {
            HttpResponse response = HttpResponse.Failure(0, "Unknown http error.");
            UnityWebRequest request = null;

            try
            {
                request = CreateRequest(workItem);
                workItem.ActiveRequest = request;
                response = await UnityWebRequestHandler.SendAsync(workItem.Url, workItem.Method, workItem.Body, workItem.Config,
                    workItem.DefaultHeaders, workItem.CancellationToken, request);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"HttpRequestQueue.RunWorkItemAsync error. Id={workItem.Id}, Url={workItem.Url}, Error={error}", Game.Logger.Channel.NetWork);
                response = HttpResponse.Failure(0, error.Message);
            }
            finally
            {
                workItem.ActiveRequest = null;
                if (request != null)
                    request.Dispose();

                CompleteWorkItem(workItem, response);
            }
        }

        private static UnityWebRequest CreateRequest(HttpWorkItem workItem)
        {
            HttpRequestConfig config = workItem.Config ?? new HttpRequestConfig();
            config.Validate();

            switch (workItem.Method)
            {
                case HttpMethod.Get:
                    return UnityWebRequest.Get(workItem.Url);

                case HttpMethod.Post:
                    return CreateBodyRequest(workItem.Url, "POST", workItem.Body, config);

                case HttpMethod.Put:
                    return CreateBodyRequest(workItem.Url, "PUT", workItem.Body, config);

                case HttpMethod.Delete:
                    return UnityWebRequest.Delete(workItem.Url);

                default:
                    return null;
            }
        }

        private static UnityWebRequest CreateBodyRequest(string url, string method, byte[] body, HttpRequestConfig config)
        {
            var request = new UnityWebRequest(url, method);
            byte[] payload = body ?? Array.Empty<byte>();
            request.uploadHandler = new UploadHandlerRaw(payload);
            request.downloadHandler = new DownloadHandlerBuffer();

            if (!string.IsNullOrEmpty(config.ContentType))
                request.SetRequestHeader("Content-Type", config.ContentType);

            return request;
        }

        private void CompleteWorkItem(HttpWorkItem workItem, HttpResponse response)
        {
            if (workItem == null || workItem.IsCompleted)
                return;

            workItem.IsCompleted = true;
            if (_activeMap.Remove(workItem.Id))
                _activeCount = Math.Max(0, _activeCount - 1);

            try
            {
                workItem.Complete(response);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"HttpRequestQueue.CompleteWorkItem callback error. Id={workItem.Id}, Error={error}", Game.Logger.Channel.NetWork);
            }
            finally
            {
                workItem.Dispose();
                TryStartNext();
            }
        }

        private static void AbortWorkItem(HttpWorkItem workItem)
        {
            if (workItem == null)
                return;

            workItem.Cancel();
            workItem.ActiveRequest?.Abort();
        }

        private bool TryRemovePending(long requestId, out HttpWorkItem workItem)
        {
            workItem = null;
            if (_pendingQueue.Count == 0)
                return false;

            int count = _pendingQueue.Count;
            var retainedItems = new Queue<HttpWorkItem>(count);
            bool removed = false;

            for (int i = 0; i < count; i++)
            {
                HttpWorkItem pendingItem = _pendingQueue.Dequeue();
                if (!removed && pendingItem.Id == requestId)
                {
                    workItem = pendingItem;
                    removed = true;
                    continue;
                }

                retainedItems.Enqueue(pendingItem);
            }

            while (retainedItems.Count > 0)
                _pendingQueue.Enqueue(retainedItems.Dequeue());

            return removed;
        }
    }

    internal sealed class HttpWorkItem : IHttpRequestInternal, IDisposable
    {
        private readonly CancellationTokenSource _linkedCancellationTokenSource;
        private readonly UniTaskCompletionSource<HttpResponse> _completionSource = new();

        public long Id { get; }
        public string Url { get; }
        public HttpMethod Method { get; }
        public byte[] Body { get; }
        public HttpRequestConfig Config { get; }
        public IReadOnlyDictionary<string, string> DefaultHeaders { get; }
        public Action<HttpResponse> Callback { get; }
        public CancellationToken CancellationToken => _linkedCancellationTokenSource.Token;
        public bool IsCompleted { get; set; }
        public UnityWebRequest ActiveRequest { get; set; }

        public HttpWorkItem(long id, string url, HttpMethod method, byte[] body, HttpRequestConfig config,
            IReadOnlyDictionary<string, string> defaultHeaders, Action<HttpResponse> callback,
            CancellationToken externalCancellationToken)
        {
            Id = id;
            Url = url;
            Method = method;
            Body = body;
            Config = config;
            DefaultHeaders = defaultHeaders;
            Callback = callback;
            _linkedCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);
        }

        public UniTask<HttpResponse> Task => _completionSource.Task;

        public void Abort()
        {
            Cancel();
            ActiveRequest?.Abort();
        }

        public void Cancel()
        {
            if (_linkedCancellationTokenSource.IsCancellationRequested)
                return;

            _linkedCancellationTokenSource.Cancel();
        }

        public void Complete(HttpResponse response)
        {
            Callback?.Invoke(response);
            _completionSource.TrySetResult(response);
        }

        public void Dispose()
        {
            _linkedCancellationTokenSource.Dispose();
        }
    }
}
