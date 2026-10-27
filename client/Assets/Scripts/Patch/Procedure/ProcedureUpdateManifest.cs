using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using YooAsset;

namespace Patch
{
	public class ProcedureUpdateManifest : ProcedureBase
	{
	    protected override void OnExecute()
	    {
	        string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateManifestLoadTitle);
	        Debug.Log(loadTitle);
	        InitialCtrl.SetLoadTitle(loadTitle);
	        UpdateManifest().Forget();
	    }

	    private async UniTaskVoid UpdateManifest()
	    {
	        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));

	        try
	        {
	            foreach (string packageName in ProcedureSession.GamePackageNames)
	            {
	                string version = ProcedureSession.GetPackageVersion(packageName);
	                if (string.IsNullOrEmpty(version))
	                {
	                    OnUpdateManifestFailed(PatchBootstrapL10n.Get(
	                        PatchLocalizationKey.UpdateManifestMissingPackageVersion, packageName));
	                    return;
	                }

	                var package = YooAssets.GetPackage(packageName);
	                var operation = package.UpdatePackageManifestAsync(version);
	                await operation.ToUniTask();

	                if (operation.Status != EOperationStatus.Succeed)
	                {
	                    OnUpdateManifestFailed(PatchBootstrapL10n.Get(
	                        PatchLocalizationKey.UpdateManifestPackageFailed, packageName, operation.Error));
	                    return;
	                }

	                Debug.Log($"Package [{packageName}] manifest updated.");
	            }

	            Debug.Log("UpdateManifest Succeed");
	            ProcedureProcess.ChangeProcedure<ProcedureCreateDownloader>(ProcedureName.ProcedureCreateDownloader);
	        }
	        catch (Exception ex)
	        {
	            OnUpdateManifestFailed(ex.Message);
	        }
	    }

	    private void OnUpdateManifestFailed(string error)
	    {
	        Debug.LogError($"UpdateManifest Fail {error}");

	        InitialCtrl.ShowMessageBox(
	            PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
	            PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateManifestRetryMessage, error),
	            () =>
	            {
	                ProcedureProcess.ChangeProcedure<ProcedureUpdateManifest>(ProcedureName.ProcedureUpdateManifest);
	            },
	            () => { ProcedureProcess.QuitApplication(); });
	    }
	}
}
