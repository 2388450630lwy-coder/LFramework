using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class DownloadManager : GameSingleObject<DownloadManager>
    {
        public const int DefaultMaxConcurrentDownloads = 3;

        private DownloadQueue _downloadQueue;
        private long _nextDownloadId;
        private int _maxConcurrentDownloads = DefaultMaxConcurrentDownloads;

        public int ActiveDownloadCount => _downloadQueue?.ActiveCount ?? 0;
        public int PendingDownloadCount => _downloadQueue?.PendingCount ?? 0;

        protected override void OnInit()
        {
            _downloadQueue = new DownloadQueue(_maxConcurrentDownloads);
        }

        protected override void OnUpdate()
        {
            _downloadQueue?.Update();
        }

        protected override void OnRelease()
        {
            _downloadQueue?.CancelAll();
            _downloadQueue = null;
            _nextDownloadId = 0;
        }

        public void SetMaxConcurrentDownloads(int maxConcurrentDownloads)
        {
            if (maxConcurrentDownloads <= 0)
            {
                GameLogger.LogError($"DownloadManager.SetMaxConcurrentDownloads failed, invalid value. Value={maxConcurrentDownloads}", Game.Logger.Channel.Resource);
                return;
            }

            _maxConcurrentDownloads = maxConcurrentDownloads;
            _downloadQueue?.SetMaxConcurrentDownloads(maxConcurrentDownloads);
        }

        public UniTask<DownloadResult> DownloadFileAsync(string url, string savePath, DownloadRequestConfig config = null,
            Action<float> progressCallback = null, CancellationToken cancellationToken = default)
        {
            if (!TryCreateWorkItem(url, savePath, config, null, progressCallback, cancellationToken, out DownloadWorkItem workItem, out _))
                return UniTask.FromResult(DownloadResult.Failure(0, url, savePath, "Download enqueue failed."));

            _downloadQueue.Enqueue(workItem);
            return workItem.Task;
        }

        public DownloadHandle DownloadFile(string url, string savePath, Action<DownloadResult> callback,
            Action<float> progressCallback = null, DownloadRequestConfig config = null)
        {
            if (!TryCreateWorkItem(url, savePath, config, callback, progressCallback, CancellationToken.None, out DownloadWorkItem workItem, out DownloadHandle handle))
                return new DownloadHandle(0);

            return _downloadQueue.Enqueue(workItem);
        }

        public bool Cancel(long downloadId)
        {
            if (_downloadQueue == null)
                return false;

            return _downloadQueue.Cancel(downloadId);
        }

        public void CancelAll()
        {
            _downloadQueue?.CancelAll();
        }

        private bool TryCreateWorkItem(string url, string savePath, DownloadRequestConfig config, Action<DownloadResult> callback,
            Action<float> progressCallback, CancellationToken cancellationToken, out DownloadWorkItem workItem, out DownloadHandle handle)
        {
            workItem = null;
            handle = new DownloadHandle(0);

            if (_downloadQueue == null)
            {
                GameLogger.LogError("DownloadManager.TryCreateWorkItem failed, manager is not initialized.", Game.Logger.Channel.Resource);
                return false;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                GameLogger.LogError("DownloadManager.TryCreateWorkItem failed, url is null or empty.", Game.Logger.Channel.Resource);
                return false;
            }

            if (string.IsNullOrWhiteSpace(savePath))
            {
                GameLogger.LogError("DownloadManager.TryCreateWorkItem failed, save path is null or empty.", Game.Logger.Channel.Resource);
                return false;
            }

            DownloadRequestConfig resolvedConfig = config?.Clone() ?? new DownloadRequestConfig();
            resolvedConfig.Validate();

            long downloadId = Interlocked.Increment(ref _nextDownloadId);
            workItem = new DownloadWorkItem(downloadId, url.Trim(), savePath.Trim(), resolvedConfig, callback, progressCallback, cancellationToken);
            handle = new DownloadHandle(downloadId);
            return true;
        }
    }
}
