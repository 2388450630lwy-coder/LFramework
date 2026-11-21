using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

namespace Patch
{
    public class ProcedureUpdateVersion : ProcedureBase
    {
        protected override void OnExecute()
        {
            InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateVersionLoadTitle));

            bool isEditorSimulate = false;
#if UNITY_EDITOR
            isEditorSimulate = ProcedureSession.ServerTypeEnum == PatchServerTypeEnum.Editor;
#endif
            if (!isEditorSimulate && Application.internetReachability == NetworkReachability.NotReachable)
            {
                Debug.LogError("The device is not connected to the network");
                string networkMessage = PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateVersionNetworkUnavailable);
                InitialCtrl.SetLoadTitle(networkMessage);
                InitialCtrl.ShowMessageBox(
                    PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
                    networkMessage,
                    RetryUpdateVersion,
                    () => { ProcedureProcess.QuitApplication(); });
                return;
            }

            GetStaticVersion().Forget();
        }

        private async UniTaskVoid GetStaticVersion()
        {
            InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateVersionRequestingTitle));
            await UniTask.Delay(TimeSpan.FromSeconds(0.5f));

            try
            {
                ProcedureSession.PackageVersions.Clear();
                foreach (string packageName in ProcedureSession.GamePackageNames)
                {
                    var package = YooAssets.GetPackage(packageName);
                    var operation = package.RequestPackageVersionAsync();
                    await operation.ToUniTask();

                    if (operation.Status != EOperationStatus.Succeed)
                    {
                        OnGetStaticVersionError(PatchBootstrapL10n.Get(
                            PatchLocalizationKey.UpdateManifestPackageFailed, packageName, operation.Error));
                        return;
                    }

                    ProcedureSession.PackageVersions[packageName] = operation.PackageVersion;
                    Debug.Log($"Package [{packageName}] version: {operation.PackageVersion}");
                }

                ProcedureProcess.ChangeProcedure<ProcedureUpdateManifest>(ProcedureName.ProcedureUpdateManifest);
            }
            catch (Exception ex)
            {
                OnGetStaticVersionError(ex.Message);
            }
        }

        private void OnGetStaticVersionError(string error)
        {
            Debug.LogError($"OnGetStaticVersionError {error}");

            InitialCtrl.ShowMessageBox(
                PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
                PatchBootstrapL10n.Get(PatchLocalizationKey.UpdateVersionRetryMessage, error),
                RetryUpdateVersion,
                () => { ProcedureProcess.QuitApplication(); });
        }

        private void RetryUpdateVersion()
        {
            ProcedureProcess.ChangeProcedure<ProcedureUpdateVersion>(ProcedureName.ProcedureUpdateVersion);
        }
    }
}
