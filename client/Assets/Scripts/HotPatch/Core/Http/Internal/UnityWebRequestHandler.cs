using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine.Networking;

namespace Game.Core.Internal
{
    internal static class UnityWebRequestHandler
    {
        public static async UniTask<HttpResponse> SendAsync(string url, HttpMethod method, byte[] body, HttpRequestConfig config,
            IReadOnlyDictionary<string, string> defaultHeaders, CancellationToken cancellationToken,
            UnityWebRequest activeRequest = null)
        {
            if (string.IsNullOrEmpty(url))
                return HttpResponse.Failure(0, "Http request url is null or empty.");

            config ??= new HttpRequestConfig();
            config.Validate();

            UnityWebRequest request = activeRequest ?? CreateRequest(url, method, body, config);
            if (request == null)
                return HttpResponse.Failure(0, $"Http request create failed. Method={method}, Url={url}");

            ApplyHeaders(request, defaultHeaders, config.Headers);
            request.timeout = config.TimeoutSeconds;

            var stopwatch = Stopwatch.StartNew();
            try
            {
                await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
                stopwatch.Stop();

                Dictionary<string, string> responseHeaders = CollectResponseHeaders(request);
                if (request.result != UnityWebRequest.Result.Success)
                {
                    string errorMessage = string.IsNullOrEmpty(request.error)
                        ? $"Http request failed. Result={request.result}"
                        : request.error;
                    GameLogger.LogWarning($"Http request failed. Method={method}, Url={url}, Status={request.responseCode}, Error={errorMessage}, ElapsedMs={stopwatch.ElapsedMilliseconds}", Game.Logger.Channel.NetWork);
                    return HttpResponse.Failure(request.responseCode, errorMessage, responseHeaders);
                }

                byte[] rawData = request.downloadHandler?.data;
                string responseBody = request.downloadHandler?.text ?? string.Empty;
                GameLogger.Log($"Http request success. Method={method}, Url={url}, Status={request.responseCode}, ElapsedMs={stopwatch.ElapsedMilliseconds}", Game.Logger.Channel.NetWork);
                return HttpResponse.Success(request.responseCode, responseBody, rawData, responseHeaders);
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                GameLogger.LogWarning($"Http request cancelled. Method={method}, Url={url}, ElapsedMs={stopwatch.ElapsedMilliseconds}", Game.Logger.Channel.NetWork);
                return HttpResponse.Failure(0, "Request cancelled.");
            }
            catch (Exception error)
            {
                stopwatch.Stop();
                GameLogger.LogError($"Http request exception. Method={method}, Url={url}, Error={error}, ElapsedMs={stopwatch.ElapsedMilliseconds}", Game.Logger.Channel.NetWork);
                return HttpResponse.Failure(0, error.Message);
            }
            finally
            {
                if (activeRequest == null)
                    request.Dispose();
            }
        }

        private static UnityWebRequest CreateRequest(string url, HttpMethod method, byte[] body, HttpRequestConfig config)
        {
            switch (method)
            {
                case HttpMethod.Get:
                    return UnityWebRequest.Get(url);

                case HttpMethod.Post:
                    return CreateBodyRequest(url, "POST", body, config);

                case HttpMethod.Put:
                    return CreateBodyRequest(url, "PUT", body, config);

                case HttpMethod.Delete:
                    return UnityWebRequest.Delete(url);

                default:
                    GameLogger.LogError($"UnityWebRequestHandler unsupported method. Method={method}", Game.Logger.Channel.NetWork);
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

        private static void ApplyHeaders(UnityWebRequest request, IReadOnlyDictionary<string, string> defaultHeaders,
            IReadOnlyDictionary<string, string> requestHeaders)
        {
            if (defaultHeaders != null)
            {
                foreach (KeyValuePair<string, string> pair in defaultHeaders)
                {
                    if (string.IsNullOrEmpty(pair.Key))
                        continue;

                    request.SetRequestHeader(pair.Key, pair.Value ?? string.Empty);
                }
            }

            if (requestHeaders == null)
                return;

            foreach (KeyValuePair<string, string> pair in requestHeaders)
            {
                if (string.IsNullOrEmpty(pair.Key))
                    continue;

                request.SetRequestHeader(pair.Key, pair.Value ?? string.Empty);
            }
        }

        private static Dictionary<string, string> CollectResponseHeaders(UnityWebRequest request)
        {
            var responseHeaders = new Dictionary<string, string>();
            Dictionary<string, string> rawHeaders = request.GetResponseHeaders();
            if (rawHeaders == null)
                return responseHeaders;

            foreach (KeyValuePair<string, string> pair in rawHeaders)
                responseHeaders[pair.Key] = pair.Value;

            return responseHeaders;
        }

        public static byte[] EncodeUtf8(string text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<byte>();

            return Encoding.UTF8.GetBytes(text);
        }
    }
}
