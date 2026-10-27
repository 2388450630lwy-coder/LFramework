#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;

namespace Patch
{
    /// <summary>
    /// 编辑器下直接打开 GameApp 场景 Play 时，补全 YooAsset 初始化（完整 Patch 流程已初始化则跳过）。
    /// </summary>
    public static class PatchEditorDirectPlayHelper
    {
        private const string DefaultPackageName = "Res";

        public static bool IsReady { get; private set; } = true;

        public static bool Succeeded { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapAfterSceneLoad()
        {
            if (!Application.isPlaying)
                return;

            if (!ShouldBootstrapActiveScene())
                return;

            IsReady = false;
            Succeeded = true;

            var runnerObject = new GameObject("[PatchEditorDirectPlay]");
            runnerObject.hideFlags = HideFlags.HideAndDontSave;
            runnerObject.AddComponent<PatchEditorDirectPlayRunner>();
        }

        internal static IEnumerator EnsureResourcesCoroutine()
        {
            if (!Application.isPlaying)
                yield break;

            PatchResourcesConfig resourcesConfig = PatchSettingsUtils.ResourcesAreaSettings;
            if (resourcesConfig == null)
            {
                Debug.LogError("[PatchEditorDirectPlay] PatchResourcesConfig 未加载。");
                Succeeded = false;
                yield break;
            }

            string sceneName = resourcesConfig.GameSceneName;
            if (!string.Equals(SceneManager.GetActiveScene().name, sceneName, StringComparison.Ordinal))
                yield break;

            IReadOnlyList<string> packageNames = PatchSettingsUtils.GetResPackageNames();
            if (packageNames == null || packageNames.Count == 0)
            {
                Debug.LogError("[PatchEditorDirectPlay] 未配置资源包名。");
                Succeeded = false;
                yield break;
            }

            if (YooAssets.Initialized && AreAllPackagesReady(packageNames))
            {
                EnsureDefaultPackage(packageNames);
                yield break;
            }

            IReadOnlyList<string> packagesToInit = packageNames;
            if (!PatchSettingsUtils.PatchHybridConfig.EnableHyBridCLR)
                packagesToInit = FilterPackagesWithoutDll(packageNames);

            if (!YooAssets.Initialized)
                YooAssets.Initialize();

            for (int i = 0; i < packagesToInit.Count; i++)
            {
                string packageName = packagesToInit[i];
                if (TryGetInitializedPackage(packageName, out _))
                    continue;

                InitializationOperation operation = StartInitializeEditorPackage(packageName);
                if (operation == null)
                {
                    Debug.LogError($"[PatchEditorDirectPlay] Package [{packageName}] 初始化失败: unsupported");
                    Succeeded = false;
                    yield break;
                }

                while (!operation.IsDone)
                    yield return null;

                if (operation.Status != EOperationStatus.Succeed)
                {
                    Debug.LogError($"[PatchEditorDirectPlay] Package [{packageName}] 初始化失败: {operation.Error}");
                    Succeeded = false;
                    yield break;
                }

                Debug.Log($"[PatchEditorDirectPlay] Package [{packageName}] initialized.");
            }

            for (int i = 0; i < packagesToInit.Count; i++)
            {
                string packageName = packagesToInit[i];
                ResourcePackage package = YooAssets.GetPackage(packageName);
                if (package != null && package.PackageValid)
                    continue;

                yield return UpdatePackageManifestCoroutine(packageName);
                if (!Succeeded)
                    yield break;
            }

            EnsureDefaultPackage(PatchSettingsUtils.GetResPackageNames());
        }

        internal static void MarkBootstrapFinished()
        {
            IsReady = true;
        }

        private static bool ShouldBootstrapActiveScene()
        {
            PatchResourcesConfig resourcesConfig = PatchSettingsUtils.ResourcesAreaSettings;
            if (resourcesConfig == null)
                return false;

            return string.Equals(
                SceneManager.GetActiveScene().name,
                resourcesConfig.GameSceneName,
                StringComparison.Ordinal);
        }

        private static void EnsureDefaultPackage(IReadOnlyList<string> packageNames)
        {
            if (!YooAssets.Initialized)
                return;

            string packageName = packageNames != null && packageNames.Count > 0
                ? packageNames[0]
                : DefaultPackageName;
            ResourcePackage package = YooAssets.TryGetPackage(packageName);
            if (package != null)
                YooAssets.SetDefaultPackage(package);
        }

        private static bool TryGetInitializedPackage(string packageName, out ResourcePackage package)
        {
            package = null;
            if (!YooAssets.Initialized)
                return false;

            package = YooAssets.TryGetPackage(packageName);
            return package != null && package.InitializeStatus == EOperationStatus.Succeed;
        }

        private static List<string> FilterPackagesWithoutDll(IReadOnlyList<string> packageNames)
        {
            var filtered = new List<string>(packageNames.Count);
            for (int i = 0; i < packageNames.Count; i++)
            {
                string name = packageNames[i];
                if (name == "DLL")
                    continue;
                filtered.Add(name);
            }

            return filtered;
        }

        private static bool AreAllPackagesReady(IReadOnlyList<string> packageNames)
        {
            if (!YooAssets.Initialized)
                return false;

            for (int i = 0; i < packageNames.Count; i++)
            {
                string packageName = packageNames[i];
                if (!PatchSettingsUtils.PatchHybridConfig.EnableHyBridCLR && packageName == "DLL")
                    continue;

                if (!TryGetInitializedPackage(packageName, out ResourcePackage package))
                    return false;

                if (!package.PackageValid)
                    return false;
            }

            return true;
        }

        private static IEnumerator UpdatePackageManifestCoroutine(string packageName)
        {
            ResourcePackage package = YooAssets.GetPackage(packageName);
            if (package == null)
            {
                Debug.LogError($"[PatchEditorDirectPlay] Package [{packageName}] 不存在，无法更新清单。");
                Succeeded = false;
                yield break;
            }

            RequestPackageVersionOperation versionOperation = package.RequestPackageVersionAsync();
            while (!versionOperation.IsDone)
                yield return null;

            if (versionOperation.Status != EOperationStatus.Succeed)
            {
                Debug.LogError(
                    $"[PatchEditorDirectPlay] Package [{packageName}] 请求版本失败: {versionOperation.Error}");
                Succeeded = false;
                yield break;
            }

            string packageVersion = versionOperation.PackageVersion;
            UpdatePackageManifestOperation manifestOperation = package.UpdatePackageManifestAsync(packageVersion);
            while (!manifestOperation.IsDone)
                yield return null;

            if (manifestOperation.Status != EOperationStatus.Succeed)
            {
                Debug.LogError(
                    $"[PatchEditorDirectPlay] Package [{packageName}] 更新清单失败: {manifestOperation.Error}");
                Succeeded = false;
                yield break;
            }

            Debug.Log($"[PatchEditorDirectPlay] Package [{packageName}] manifest updated.");
        }

        private static InitializationOperation StartInitializeEditorPackage(string packageName)
        {
            ResourcePackage package = YooAssets.TryGetPackage(packageName);
            if (package == null)
                package = YooAssets.CreatePackage(packageName);

            var buildResult = EditorSimulateModeHelper.SimulateBuild(packageName);
            var createParameters = new EditorSimulateModeParameters
            {
                EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(
                    buildResult.PackageRootDirectory)
            };

            return package.InitializeAsync(createParameters);
        }
    }

    [DefaultExecutionOrder(-10000)]
    internal sealed class PatchEditorDirectPlayRunner : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return PatchEditorDirectPlayHelper.EnsureResourcesCoroutine();
            PatchEditorDirectPlayHelper.MarkBootstrapFinished();
            Destroy(gameObject);
        }
    }
}
#endif
