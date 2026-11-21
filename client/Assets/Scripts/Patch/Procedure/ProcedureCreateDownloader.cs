using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using YooAsset;

namespace Patch
{
	public class ProcedureCreateDownloader : ProcedureBase
	{
	    protected override void OnExecute()
	    {
	        string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.CreateDownloaderLoadTitle);
	        Debug.Log(loadTitle);
	        InitialCtrl.SetLoadTitle(loadTitle);
	        CreateDownloader().Forget();
	    }

	    private async UniTask CreateDownloader()
	    {
	        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));

	        ProcedureSession.ResourceDownloaderOperations.Clear();

	        const int downloadingMaxNum = 10;
	        const int failedTryAgain = 3;
	        int totalDownloadCount = 0;
	        long totalDownloadBytes = 0;

	        foreach (string packageName in ProcedureSession.GamePackageNames)
	        {
	            var package = YooAssets.GetPackage(packageName);
	            var downloader = package.CreateResourceDownloader(downloadingMaxNum, failedTryAgain);
	            if (downloader.TotalDownloadCount <= 0)
	                continue;

	            ProcedureSession.ResourceDownloaderOperations.Add(downloader);
	            totalDownloadCount += downloader.TotalDownloadCount;
	            totalDownloadBytes += downloader.TotalDownloadBytes;
	        }

	        if (totalDownloadCount == 0)
	        {
	            Debug.Log("Not Found any download files !");
	            ProcedureProcess.ChangeProcedure<ProcedureDownloadOver>(ProcedureName.ProcedureDownloadOver);
	            return;
	        }

	        Debug.Log($"Found total {totalDownloadCount} files that need download ！");

	        float sizeMb = totalDownloadBytes / 1048576f;
	        sizeMb = Mathf.Clamp(sizeMb, 0.1f, float.MaxValue);
	        string totalSizeMb = sizeMb.ToString("f1");

	        InitialCtrl.ShowMessageBox(
	            PatchBootstrapL10n.Get(PatchLocalizationKey.CommonNoticeTitle),
	            PatchBootstrapL10n.Get(PatchLocalizationKey.CreateDownloaderPatchPrompt, totalDownloadCount, totalSizeMb),
	            () => { StartDownFile(); },
	            () => { ProcedureProcess.QuitApplication(); },
	            confirmButtonKey: PatchLocalizationKey.HotfixDownloadButton);
	    }

	    private void StartDownFile()
	    {
	        ProcedureProcess.ChangeProcedure<ProcedureDownloadFile>(ProcedureName.ProcedureDownloadFile);
	    }
	}
}
