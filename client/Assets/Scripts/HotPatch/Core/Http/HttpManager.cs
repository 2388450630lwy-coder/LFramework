using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class HttpManager : GameSingleObject<HttpManager>
    {
        public const int DefaultMaxConcurrentRequests = 6;
        private readonly Dictionary<string, string> _defaultHeaders = new();
        private HttpRequestQueue _requestQueue;
        private string _baseUrl;
        private long _nextRequestId;
        private int _maxConcurrentRequests = DefaultMaxConcurrentRequests;

        public int ActiveRequestCount => _requestQueue?.ActiveCount ?? 0;
        public int PendingRequestCount => _requestQueue?.PendingCount ?? 0;

        protected override void OnInit()
        {
            _requestQueue = new HttpRequestQueue(_maxConcurrentRequests);
        }

        protected override void OnUpdate()
        {
            _requestQueue?.Update();
        }

        protected override void OnRelease()
        {
            _requestQueue?.CancelAll();
            _requestQueue = null;
            _defaultHeaders.Clear();
            _baseUrl = null;
            _nextRequestId = 0;
        }

        public void SetBaseUrl(string baseUrl)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? null : baseUrl.Trim();
        }

        public void SetDefaultHeader(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                GameLogger.LogError("HttpManager.SetDefaultHeader failed, key is null or empty.", Game.Logger.Channel.NetWork);
                return;
            }

            _defaultHeaders[key] = value ?? string.Empty;
        }

        public void RemoveDefaultHeader(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            _defaultHeaders.Remove(key);
        }

        public void SetMaxConcurrentRequests(int maxConcurrentRequests)
        {
            if (maxConcurrentRequests <= 0)
            {
                GameLogger.LogError($"HttpManager.SetMaxConcurrentRequests failed, invalid value. Value={maxConcurrentRequests}", Game.Logger.Channel.NetWork);
                return;
            }

            _maxConcurrentRequests = maxConcurrentRequests;
            _requestQueue?.SetMaxConcurrentRequests(maxConcurrentRequests);
        }

        public UniTask<HttpResponse> GetAsync(string url, HttpRequestConfig config = null, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Get, url, null, config, cancellationToken);
        }

        public UniTask<HttpResponse> PostAsync(string url, byte[] body, HttpRequestConfig config = null, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Post, url, body, config, cancellationToken);
        }

        public UniTask<HttpResponse> PostJsonAsync(string url, string json, HttpRequestConfig config = null, CancellationToken cancellationToken = default)
        {
            byte[] body = UnityWebRequestHandler.EncodeUtf8(json);
            return SendAsync(HttpMethod.Post, url, body, config, cancellationToken);
        }

        public UniTask<HttpResponse> PutAsync(string url, byte[] body, HttpRequestConfig config = null, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Put, url, body, config, cancellationToken);
        }

        public UniTask<HttpResponse> DeleteAsync(string url, HttpRequestConfig config = null, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Delete, url, null, config, cancellationToken);
        }

        public HttpRequestHandle Get(string url, Action<HttpResponse> callback, HttpRequestConfig config = null)
        {
            return EnqueueRequest(HttpMethod.Get, url, null, callback, config, CancellationToken.None);
        }

        public HttpRequestHandle Post(string url, byte[] body, Action<HttpResponse> callback, HttpRequestConfig config = null)
        {
            return EnqueueRequest(HttpMethod.Post, url, body, callback, config, CancellationToken.None);
        }

        public HttpRequestHandle PostJson(string url, string json, Action<HttpResponse> callback, HttpRequestConfig config = null)
        {
            byte[] body = UnityWebRequestHandler.EncodeUtf8(json);
            return EnqueueRequest(HttpMethod.Post, url, body, callback, config, CancellationToken.None);
        }

        public bool Cancel(long requestId)
        {
            if (_requestQueue == null)
                return false;

            return _requestQueue.Cancel(requestId);
        }

        public void CancelAll()
        {
            _requestQueue?.CancelAll();
        }

        private UniTask<HttpResponse> SendAsync(HttpMethod method, string url, byte[] body, HttpRequestConfig config,
            CancellationToken cancellationToken)
        {
            if (!TryCreateWorkItem(method, url, body, config, null, cancellationToken, out HttpWorkItem workItem, out _))
                return UniTask.FromResult(HttpResponse.Failure(0, "Http request enqueue failed."));

            _requestQueue.Enqueue(workItem);
            return workItem.Task;
        }

        private HttpRequestHandle EnqueueRequest(HttpMethod method, string url, byte[] body, Action<HttpResponse> callback,
            HttpRequestConfig config, CancellationToken cancellationToken)
        {
            if (!TryCreateWorkItem(method, url, body, config, callback, cancellationToken, out HttpWorkItem workItem, out HttpRequestHandle handle))
                return new HttpRequestHandle(0);

            return _requestQueue.Enqueue(workItem);
        }

        private bool TryCreateWorkItem(HttpMethod method, string url, byte[] body, HttpRequestConfig config,
            Action<HttpResponse> callback, CancellationToken cancellationToken, out HttpWorkItem workItem,
            out HttpRequestHandle handle)
        {
            workItem = null;
            handle = new HttpRequestHandle(0);

            if (_requestQueue == null)
            {
                GameLogger.LogError("HttpManager.TryCreateWorkItem failed, manager is not initialized.", Game.Logger.Channel.NetWork);
                return false;
            }

            string resolvedUrl = BuildUrl(url);
            if (string.IsNullOrEmpty(resolvedUrl))
            {
                GameLogger.LogError("HttpManager.TryCreateWorkItem failed, url is null or empty.", Game.Logger.Channel.NetWork);
                return false;
            }

            HttpRequestConfig resolvedConfig = PrepareConfig(config);
            long requestId = Interlocked.Increment(ref _nextRequestId);
            workItem = new HttpWorkItem(requestId, resolvedUrl, method, body, resolvedConfig, _defaultHeaders, callback, cancellationToken);
            handle = new HttpRequestHandle(requestId);
            return true;
        }

        private HttpRequestConfig PrepareConfig(HttpRequestConfig config)
        {
            HttpRequestConfig resolvedConfig = config?.Clone() ?? new HttpRequestConfig();
            resolvedConfig.Validate();
            return resolvedConfig;
        }

        private string BuildUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            url = url.Trim();
            if (string.IsNullOrEmpty(_baseUrl))
                return url;

            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }

            string baseUrl = _baseUrl.TrimEnd('/');
            string relativeUrl = url.TrimStart('/');
            return $"{baseUrl}/{relativeUrl}";
        }
    }
}
