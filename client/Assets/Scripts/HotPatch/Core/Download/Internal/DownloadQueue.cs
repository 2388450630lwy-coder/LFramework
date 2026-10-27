using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine.Networking;

namespace Game.Core.Internal
{
    internal interface IDownloadRequestInternal
    {
        void Abort();
    }

    internal sealed class DownloadQueue
    {
        private readonly Queue<DownloadWorkItem> _pendingQueue = new();
        private readonly Dictionary<long, DownloadWorkItem> _activeMap = new();
        private int _activeCount;
        private int _maxConcurrentDownloads;

        public int ActiveCount => _activeCount;
        public int PendingCount => _pendingQueue.Count;

        public DownloadQueue(int maxConcurrentDownloads)
        {
            SetMaxConcurrentDownloads(maxConcurrentDownloads);
        }

        public void SetMaxConcurrentDownloads(int maxConcurrentDownloads)
        {
            if (maxConcurrentDownloads <= 0)
                maxConcurrentDownloads = 1;

            _maxConcurrentDownloads = maxConcurrentDownloads;
        }

        public DownloadHandle Enqueue(DownloadWorkItem workItem)
        {
            if (workItem == null)
                return new DownloadHandle(0);

            _pendingQueue.Enqueue(workItem);
            TryStartNext();
            return new DownloadHandle(workItem.Id);
        }

        public void Update()
        {
            TryStartNext();
        }

        public bool Cancel(long downloadId)
        {
            if (downloadId <= 0)
                return false;

            if (_activeMap.TryGetValue(downloadId, out DownloadWorkItem activeItem))
            {
                AbortWorkItem(activeItem);
                CompleteWorkItem(activeItem, DownloadResult.Failure(downloadId, activeItem.Url, activeItem.SavePath, "Download cancelled."));
                return true;
            }

            if (!TryRemovePending(downloadId, out DownloadWorkItem pendingItem))
                return false;

            CompleteWorkItem(pendingItem, DownloadResult.Failure(downloadId, pendingItem.Url, pendingItem.SavePath, "Download cancelled."));
            return true;
        }

        public void CancelAll()
        {
            while (_pendingQueue.Count > 0)
            {
                DownloadWorkItem pendingItem = _pendingQueue.Dequeue();
                CompleteWorkItem(pendingItem, DownloadResult.Failure(pendingItem.Id, pendingItem.Url, pendingItem.SavePath, "Download cancelled."));
            }

            if (_activeMap.Count == 0)
                return;

            var activeItems = new List<DownloadWorkItem>(_activeMap.Values);
            for (int i = 0; i < activeItems.Count; i++)
            {
                DownloadWorkItem activeItem = activeItems[i];
                AbortWorkItem(activeItem);
                CompleteWorkItem(activeItem, DownloadResult.Failure(activeItem.Id, activeItem.Url, activeItem.SavePath, "Download cancelled."));
            }
        }

        private void TryStartNext()
        {
            while (_activeCount < _maxConcurrentDownloads && _pendingQueue.Count > 0)
            {
                DownloadWorkItem workItem = _pendingQueue.Dequeue();
                if (workItem.IsCompleted)
                    continue;

                _activeMap[workItem.Id] = workItem;
                _activeCount++;
                RunWorkItemAsync(workItem).Forget();
            }
        }

        private async UniTaskVoid RunWorkItemAsync(DownloadWorkItem workItem)
        {
            DownloadResult result = DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, "Unknown download error.");
            UnityWebRequest request = null;

            try
            {
                result = await SendFileDownloadAsync(workItem, activeRequest => request = activeRequest);
            }
            catch (OperationCanceledException)
            {
                result = DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, "Download cancelled.");
            }
            catch (Exception error)
            {
                GameLogger.LogError($"DownloadQueue.RunWorkItemAsync error. Id={workItem.Id}, Url={workItem.Url}, Error={error}", Game.Logger.Channel.Resource);
                result = DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, error.Message);
            }
            finally
            {
                workItem.ActiveRequest = null;
                if (request != null)
                    request.Dispose();

                CompleteWorkItem(workItem, result);
            }
        }

        private static async UniTask<DownloadResult> SendFileDownloadAsync(DownloadWorkItem workItem, Action<UnityWebRequest> onRequestCreated)
        {
            if (string.IsNullOrWhiteSpace(workItem.Url))
                return DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, "Download url is null or empty.");

            if (string.IsNullOrWhiteSpace(workItem.SavePath))
                return DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, "Download save path is null or empty.");

            string savePath = workItem.SavePath;
            string directory = Path.GetDirectoryName(savePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            DownloadRequestConfig config = workItem.Config ?? new DownloadRequestConfig();
            config.Validate();

            var request = UnityWebRequest.Get(workItem.Url);
            onRequestCreated?.Invoke(request);
            workItem.ActiveRequest = request;
            request.downloadHandler = new DownloadHandlerFile(savePath);
            request.timeout = config.TimeoutSeconds;

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                workItem.CancellationToken.ThrowIfCancellationRequested();
                workItem.ReportProgress(request.downloadProgress);
                await UniTask.Yield();
            }

            workItem.ReportProgress(1f);

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = string.IsNullOrEmpty(request.error)
                    ? $"Download failed. Result={request.result}"
                    : request.error;
                GameLogger.LogWarning($"Download failed. Id={workItem.Id}, Url={workItem.Url}, Error={errorMessage}", Game.Logger.Channel.Resource);
                return DownloadResult.Failure(workItem.Id, workItem.Url, workItem.SavePath, errorMessage);
            }

            long bytesReceived = (long)request.downloadedBytes;
            GameLogger.Log($"Download success. Id={workItem.Id}, Url={workItem.Url}, SavePath={savePath}, Bytes={bytesReceived}", Game.Logger.Channel.Resource);
            return DownloadResult.Success(workItem.Id, workItem.Url, savePath, bytesReceived);
        }

        private void CompleteWorkItem(DownloadWorkItem workItem, DownloadResult result)
        {
            if (workItem == null || workItem.IsCompleted)
                return;

            workItem.IsCompleted = true;
            if (_activeMap.Remove(workItem.Id))
                _activeCount = Math.Max(0, _activeCount - 1);

            try
            {
                workItem.Complete(result);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"DownloadQueue.CompleteWorkItem callback error. Id={workItem.Id}, Error={error}", Game.Logger.Channel.Resource);
            }
            finally
            {
                workItem.Dispose();
                TryStartNext();
            }
        }

        private static void AbortWorkItem(DownloadWorkItem workItem)
        {
            if (workItem == null)
                return;

            workItem.Cancel();
            workItem.ActiveRequest?.Abort();
        }

        private bool TryRemovePending(long downloadId, out DownloadWorkItem workItem)
        {
            workItem = null;
            if (_pendingQueue.Count == 0)
                return false;

            int count = _pendingQueue.Count;
            var retainedItems = new Queue<DownloadWorkItem>(count);
            bool removed = false;

            for (int i = 0; i < count; i++)
            {
                DownloadWorkItem pendingItem = _pendingQueue.Dequeue();
                if (!removed && pendingItem.Id == downloadId)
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

    internal sealed class DownloadWorkItem : IDownloadRequestInternal, IDisposable
    {
        private readonly CancellationTokenSource _linkedCancellationTokenSource;
        private readonly UniTaskCompletionSource<DownloadResult> _completionSource = new();
        private float _lastReportedProgress = -1f;

        public long Id { get; }
        public string Url { get; }
        public string SavePath { get; }
        public DownloadRequestConfig Config { get; }
        public Action<DownloadResult> Callback { get; }
        public Action<float> ProgressCallback { get; }
        public CancellationToken CancellationToken => _linkedCancellationTokenSource.Token;
        public bool IsCompleted { get; set; }
        public UnityWebRequest ActiveRequest { get; set; }

        public DownloadWorkItem(long id, string url, string savePath, DownloadRequestConfig config,
            Action<DownloadResult> callback, Action<float> progressCallback, CancellationToken externalCancellationToken)
        {
            Id = id;
            Url = url;
            SavePath = savePath;
            Config = config;
            Callback = callback;
            ProgressCallback = progressCallback;
            _linkedCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);
        }

        public UniTask<DownloadResult> Task => _completionSource.Task;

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

        public void ReportProgress(float progress)
        {
            if (ProgressCallback == null)
                return;

            if (Math.Abs(progress - _lastReportedProgress) < 0.001f)
                return;

            _lastReportedProgress = progress;
            ProgressCallback.Invoke(progress);
        }

        public void Complete(DownloadResult result)
        {
            Callback?.Invoke(result);
            _completionSource.TrySetResult(result);
        }

        public void Dispose()
        {
            _linkedCancellationTokenSource.Dispose();
        }
    }
}
