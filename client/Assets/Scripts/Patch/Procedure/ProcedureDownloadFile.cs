using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

namespace Patch
{
    public class ProcedureDownloadFile : ProcedureBase
    {
        private const float SpeedSampleInterval = 0.2f;

        private long _lastUpdateDownloadedSize;
        private float _lastUpdateTime;
        private long _totalDownloadBytes;
        private float _currentSpeed;
        private bool _hasDownloadError;

        protected override void OnExecute()
        {
            string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.DownloadFileLoadTitle);
            Debug.Log(loadTitle);
            InitialCtrl.SetLoadTitle(loadTitle);
            InitialCtrl.SetProgress(0f);
            BeginDownload().Forget();
        }

        protected override void OnExit()
        {
            UnsubscribeAllDownloaders();
        }

        private float UpdateDownloadSpeed(float currentTime, long currentBytes)
        {
            float interval = currentTime - _lastUpdateTime;
            if (interval >= SpeedSampleInterval)
            {
                long sizeDiff = currentBytes - _lastUpdateDownloadedSize;
                _currentSpeed = sizeDiff > 0 ? sizeDiff / interval : 0f;
                _lastUpdateTime = currentTime;
                _lastUpdateDownloadedSize = currentBytes;
            }

            return _currentSpeed;
        }

        private async UniTaskVoid BeginDownload()
        {
            _totalDownloadBytes = 0;
            _lastUpdateDownloadedSize = 0;
            _currentSpeed = 0f;
            _hasDownloadError = false;
            _lastUpdateTime = Time.realtimeSinceStartup;

            var downloaders = ProcedureSession.ResourceDownloaderOperations.ToArray();
            foreach (var downloader in downloaders)
                _totalDownloadBytes += downloader.TotalDownloadBytes;

            for (int i = 0; i < downloaders.Length; i++)
            {
                if (_hasDownloadError)
                    return;

                int packageIndex = i;
                var downloader = downloaders[i];
                downloader.DownloadErrorCallback += OnDownloadErrorCallBack;
                downloader.DownloadUpdateCallback = _ => OnDownloadProcessCallback(packageIndex);

                downloader.BeginDownload();
                await downloader;

                downloader.DownloadErrorCallback -= OnDownloadErrorCallBack;
                downloader.DownloadUpdateCallback = null;

                if (_hasDownloadError)
                    return;

                if (downloader.Status != EOperationStatus.Succeed)
                {
                    ShowDownloadErrorMessageBox(downloader.Error);
                    return;
                }
            }

            InitialCtrl.SetProgress(1f);
            ProcedureProcess.ChangeProcedure<ProcedureDownloadOver>(ProcedureName.ProcedureDownloadOver);
        }

        private void UnsubscribeAllDownloaders()
        {
            foreach (var downloader in ProcedureSession.ResourceDownloaderOperations)
            {
                if (downloader == null)
                    continue;

                downloader.DownloadErrorCallback -= OnDownloadErrorCallBack;
                downloader.DownloadUpdateCallback = null;
            }
        }

        private void CancelAllDownloaders()
        {
            foreach (var downloader in ProcedureSession.ResourceDownloaderOperations)
            {
                if (downloader == null)
                    continue;

                downloader.DownloadErrorCallback -= OnDownloadErrorCallBack;
                downloader.DownloadUpdateCallback = null;
                downloader.CancelDownload();
            }
        }

        private long GetCurrentDownloaderBytes()
        {
            long bytes = 0;
            foreach (var downloader in ProcedureSession.ResourceDownloaderOperations)
                bytes += downloader.CurrentDownloadBytes;
            return bytes;
        }

        private float GetTotalProgress(long currentBytes)
        {
            if (_totalDownloadBytes <= 0)
                return 1f;

            return (float)currentBytes / _totalDownloadBytes;
        }

        private void OnDownloadErrorCallBack(DownloadErrorData data)
        {
            ShowDownloadErrorMessageBox(data.FileName);
        }

        private void ShowDownloadErrorMessageBox(string errorInfo)
        {
            if (_hasDownloadError)
                return;

            _hasDownloadError = true;
            CancelAllDownloaders();

            InitialCtrl.ShowMessageBox(
                PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
                PatchBootstrapL10n.Get(PatchLocalizationKey.DownloadFileFailedMessage, errorInfo),
                () =>
                {
                    ProcedureProcess.ChangeProcedure<ProcedureCreateDownloader>(
                        ProcedureName.ProcedureCreateDownloader);
                },
                () => { ProcedureProcess.QuitApplication(); });
        }

        private void OnDownloadProcessCallback(int packageIndex)
        {
            if (_hasDownloadError)
                return;

            float now = Time.realtimeSinceStartup;
            long currentBytes = GetCurrentDownloaderBytes();
            float progress = GetTotalProgress(currentBytes);
            float speed = UpdateDownloadSpeed(now, currentBytes);

            int packageCount = ProcedureSession.ResourceDownloaderOperations.Count;
            string descriptionText = PatchBootstrapL10n.Get(
                PatchLocalizationKey.DownloadFileProgressTitle,
                packageIndex + 1,
                packageCount,
                Utility.File.GetByteLengthString(currentBytes),
                Utility.File.GetByteLengthString(_totalDownloadBytes),
                Utility.File.GetByteLengthString((long)speed));

            InitialCtrl.SetLoadTitle(descriptionText);
            InitialCtrl.SetProgress(progress);
        }
    }
}
