using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

namespace Patch
{
    public class ProcedureClearCache : ProcedureBase
    {
        protected override void OnExecute()
        {
            string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.ClearCacheLoadTitle);
            Debug.Log(loadTitle);
            InitialCtrl.SetLoadTitle(loadTitle);
            ClearAllPackages().Forget();
        }

        private async UniTaskVoid ClearAllPackages()
        {
            try
            {
                foreach (string packageName in ProcedureSession.GamePackageNames)
                {
                    var package = YooAssets.GetPackage(packageName);
                    var operation = package.ClearCacheFilesAsync(EFileClearMode.ClearUnusedBundleFiles);
                    await operation.ToUniTask();

                    if (operation.Status != EOperationStatus.Succeed)
                        Debug.LogError($"Clear cache failed for [{packageName}]: {operation.Error}");
                }

                InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.ClearCacheCompleteTitle));
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f));
                ProcedureProcess.ChangeProcedure<ProcedureLoadAssembly>(ProcedureName.ProcedureLoadAssembly);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Clear cache failed: {ex.Message}");
                InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.ClearCacheFailedTitle));
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f));
                ProcedureProcess.ChangeProcedure<ProcedureLoadAssembly>(ProcedureName.ProcedureLoadAssembly);
            }
        }
    }
}
