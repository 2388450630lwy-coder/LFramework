using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using YooAsset;

namespace Patch
{
	public class ProcedureDownloadFile : ProcedureBase
	{
	    private float _lastUpdateDownloadedSize;
	    private float _lastUpdateTime;
	    private long _completedDownloadBytes;
	    private long _totalDownloadBytes;

	    /// <summary>
	    /// 计算当前下载速度（无副作用，纯计算）。
	    /// </summary>
	    private float CalculateDownloadSpeed(float currentTime, long currentBytes)
	    {
	        float interval = currentTime - _lastUpdateTime;
	        if (interval <= 0) return 0;

	        float sizeDiff = currentBytes - _lastUpdateDownloadedSize;
	        return sizeDiff / interval;
	    }

	    protected override void OnExecute()
	    {
	        string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.DownloadFileLoadTitle);
	        Debug.Log(loadTitle);
	        InitialCtrl.SetLoadTitle(loadTitle);
	        BeginDownload().Forget();
	    }

	    private async UniTaskVoid BeginDownload()
	    {
	        _completedDownloadBytes = 0;
	        _totalDownloadBytes = 0;
	        _lastUpdateDownloadedSize = 0;
	        _lastUpdateTime = Time.realtimeSinceStartup;

	        var downloaders = ProcedureSession.ResourceDownloaderOperations;
	        foreach (var downloader in downloaders)
	            _totalDownloadBytes += downloader.TotalDownloadBytes;

	        for (int i = 0; i < downloaders.Count; i++)
	        {
	            var downloader = downloaders[i];
	            downloader.DownloadErrorCallback += OnDownloadErrorCallBack;
	            downloader.DownloadUpdateCallback = data => OnDownloadProcessCallback(data, i);

	            downloader.BeginDownload();
	            await downloader;

	            // 下载完成后取消事件订阅，防止重复注册
	            downloader.DownloadErrorCallback -= OnDownloadErrorCallBack;
	            downloader.DownloadUpdateCallback = null;

	            if (downloader.Status != EOperationStatus.Succeed)
	                return;

	            _completedDownloadBytes += downloader.TotalDownloadBytes;
	        }

	        ProcedureProcess.ChangeProcedure<ProcedureDownloadOver>(ProcedureName.ProcedureDownloadOver);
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

	        return (float)(_completedDownloadBytes + currentBytes) / _totalDownloadBytes;
	    }

	    private void OnDownloadErrorCallBack(DownloadErrorData data)
	    {
	        InitialCtrl.ShowMessageBox(
	            PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
	            PatchBootstrapL10n.Get(PatchLocalizationKey.DownloadFileFailedMessage, data.FileName),
	            () =>
	            {
	                ProcedureProcess.ChangeProcedure<ProcedureCreateDownloader>(ProcedureName.ProcedureCreateDownloader);
	            },
	            () => { ProcedureProcess.QuitApplication(); });
	    }

	    private void OnDownloadProcessCallback(DownloadUpdateData data, int packageIndex)
	    {
	        // 每帧只计算一次，避免重复遍历和副作用
	        float now = Time.realtimeSinceStartup;
	        long currentBytes = _completedDownloadBytes + GetCurrentDownloaderBytes();
	        float progress = GetTotalProgress(currentBytes);
	        float speed = CalculateDownloadSpeed(now, currentBytes);

	        // 更新状态（仅在此处更新）
	        _lastUpdateTime = now;
	        _lastUpdateDownloadedSize = currentBytes;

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

	        int needTime = 0;
	        if (speed > 0)
	            needTime = (int)((_totalDownloadBytes - currentBytes) / speed);

	        TimeSpan ts = new TimeSpan(0, 0, needTime);
	        string timeStr = ts.ToString(@"mm\:ss");
	        Debug.Log($"剩余时间 {timeStr}({Utility.File.GetByteLengthString((long)speed)}/s)");
	    }
	}
}
