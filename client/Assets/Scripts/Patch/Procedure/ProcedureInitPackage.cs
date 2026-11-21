using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

namespace Patch
{
    public class ProcedureInitPackage : ProcedureBase
    {
        protected override void OnExecute()
        {
            InitPackage().Forget();
        }

        private async UniTaskVoid InitPackage()
        {
            await UniTask.WaitForSeconds(0.1f);

            try
            {
                if (!YooAssets.Initialized)
                    YooAssets.Initialize();

                IReadOnlyList<string> packageNames = ProcedureSession.GamePackageNames;
                if (packageNames == null || packageNames.Count == 0)
                {
                    OnInitPackageFailed(PatchBootstrapL10n.Get(PatchLocalizationKey.InitPackageNoPackages));
                    return;
                }

                if (AreAllPackagesInitialized(packageNames))
                {
                    OnInitSuccess();
                    return;
                }

                foreach (string packageName in packageNames)
                {
                    var package = YooAssets.TryGetPackage(packageName);
                    if (package != null)
                    {
                        if (package.InitializeStatus == EOperationStatus.Succeed)
                            continue;

                        DestroyOperation destroyOperation = package.DestroyAsync();
                        await destroyOperation.ToUniTask();
                        YooAssets.RemovePackage(package);
                    }

                    InitializationOperation initializationOperation = await InitializePackage(packageName);
                    if (initializationOperation == null)
                    {
                        OnInitPackageFailed(PatchBootstrapL10n.Get(
                            PatchLocalizationKey.InitPackageUnsupportedServerMode, packageName));
                        return;
                    }

                    if (initializationOperation.Status != EOperationStatus.Succeed)
                    {
                        OnInitPackageFailed(PatchBootstrapL10n.Get(
                            PatchLocalizationKey.InitPackagePackageFailed, packageName, initializationOperation.Error));
                        return;
                    }

                    Debug.Log($"Package [{packageName}] initialized.");
                }

                OnInitSuccess();
            }
            catch (Exception ex)
            {
                OnInitPackageFailed(ex.Message);
            }
        }

        private static bool AreAllPackagesInitialized(IReadOnlyList<string> packageNames)
        {
            foreach (string packageName in packageNames)
            {
                var package = YooAssets.TryGetPackage(packageName);
                if (package == null || package.InitializeStatus != EOperationStatus.Succeed)
                    return false;
            }
            return true;
        }

        private async UniTask<InitializationOperation> InitializePackage(string packageName)
        {
            switch (ProcedureSession.ServerTypeEnum)
            {
                case PatchServerTypeEnum.Editor:
#if UNITY_EDITOR
                    return await InitializeEditorPackage(packageName);
#else
                    return await InitializeHostPlayPackage(packageName);
#endif
                case PatchServerTypeEnum.Intranet:
                case PatchServerTypeEnum.Extranet:
                case PatchServerTypeEnum.Formal:
                    return await InitializeHostPlayPackage(packageName);
                default:
                    return null;
            }
        }

        private static async UniTask<InitializationOperation> InitializeEditorPackage(string packageName)
        {
            var package = YooAssets.TryGetPackage(packageName);
            if (package == null)
                package = YooAssets.CreatePackage(packageName);

            var buildResult = EditorSimulateModeHelper.SimulateBuild(packageName);
            var packageRoot = buildResult.PackageRootDirectory;
            var createParameters = new EditorSimulateModeParameters
            {
                EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(packageRoot)
            };

            InitializationOperation initializationOperation = package.InitializeAsync(createParameters);
            await initializationOperation.ToUniTask();
            return initializationOperation;
        }

        private static async UniTask<InitializationOperation> InitializeHostPlayPackage(string packageName)
        {
            var package = YooAssets.TryGetPackage(packageName);
            if (package == null)
                package = YooAssets.CreatePackage(packageName);

            string hostBase = PatchSettingsUtils.GetResDownLoadPath(packageName);
            IRemoteServices remoteServices = new RemoteServices(hostBase, hostBase);
            var createParameters = new HostPlayModeParameters
            {
                BuildinFileSystemParameters = FileSystemParameters.CreateDefaultBuildinFileSystemParameters(),
                CacheFileSystemParameters = FileSystemParameters.CreateDefaultCacheFileSystemParameters(remoteServices)
            };

            InitializationOperation initializationOperation = package.InitializeAsync(createParameters);
            await initializationOperation.ToUniTask();
            return initializationOperation;
        }

        private void OnInitSuccess()
        {
            Debug.Log("All resource packages initialized.");
            ProcedureProcess.ChangeProcedure<ProcedureUpdateVersion>(ProcedureName.ProcedureUpdateVersion);
        }

        private void OnInitPackageFailed(string message)
        {
            Debug.LogError(message);
            InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.InitPackageFailedTitle));
            InitialCtrl.ShowMessageBox(
                PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
                PatchBootstrapL10n.Get(PatchLocalizationKey.InitPackageRetryMessage, message),
                () => { Retry(); },
                () => { ProcedureProcess.QuitApplication(); });
        }

        private void Retry()
        {
            InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.InitPackageRetryTitle));
            InitPackage().Forget();
        }

        private class RemoteServices : IRemoteServices
        {
            private readonly string _defaultHostServer;
            private readonly string _fallbackHostServer;

            public RemoteServices(string defaultHostServer, string fallbackHostServer)
            {
                _defaultHostServer = defaultHostServer.TrimEnd('/');
                _fallbackHostServer = fallbackHostServer.TrimEnd('/');
            }

            string IRemoteServices.GetRemoteMainURL(string fileName)
            {
                return $"{_defaultHostServer}/{fileName}";
            }

            string IRemoteServices.GetRemoteFallbackURL(string fileName)
            {
                return $"{_fallbackHostServer}/{fileName}";
            }
        }
    }
}
