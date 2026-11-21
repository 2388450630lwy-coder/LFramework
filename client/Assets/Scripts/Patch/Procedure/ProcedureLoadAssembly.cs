using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using HybridCLR;
using UnityEngine;
using YooAsset;

namespace Patch
{
    public class ProcedureLoadAssembly : ProcedureBase
    {
        protected override void OnExecute()
        {
            LoadAssembliesAsync().Forget();
        }

        private async UniTaskVoid LoadAssembliesAsync()
        {
            try
            {
                Assembly mainLogicAssembly = await ResolveMainLogicAssemblyAsync();
                if (mainLogicAssembly == null)
                    Debug.LogWarning("[ProcedureLoadAssembly] 未找到主逻辑程序集，后续入口调用可能失败。");

                ProcedureProcess.ChangeProcedure<ProcedureStartGame>(ProcedureName.ProcedureStartGame);
            }
            catch (Exception ex)
            {
                LoadAssemblyFail(ex.Message);
            }
        }

        private UniTask<Assembly> ResolveMainLogicAssemblyAsync()
        {
#if !UNITY_EDITOR
            if (PatchSettingsUtils.PatchHybridConfig.EnableHyBridCLR)
                return LoadHybridAssembliesAsync();
#endif
            return UniTask.FromResult(GetMainLogicAssembly());
        }

        /// <summary>
        /// 为 AOT 程序集加载原始元数据，使 HybridCLR 能以解释模式执行缺失的 AOT 泛型。
        /// </summary>
        private async UniTask LoadMetadataForAOTAssembliesAsync()
        {
            var aotDllNames = PatchSettingsUtils.PatchHybridConfig.AOTMetaAssemblies;
            if (aotDllNames == null || aotDllNames.Count == 0)
                return;

            foreach (var aotDllName in aotDllNames)
            {
                byte[] assemblyBytes = await LoadAssemblyBytesAsync(aotDllName);
                if (assemblyBytes == null || assemblyBytes.Length == 0)
                {
                    throw new Exception(
                        PatchBootstrapL10n.Get(PatchLocalizationKey.LoadAssemblyAotMetaFailed, aotDllName));
                }

                Debug.Log($"加载 AOT 元数据成功：{aotDllName}");

#if ENABLE_HYBRIDCLR
                HomologousImageMode mode = HomologousImageMode.SuperSet;
                LoadImageErrorCode err = (LoadImageErrorCode)RuntimeApi.LoadMetadataForAOTAssembly(assemblyBytes, mode);
                Debug.Log($"LoadMetadataForAOTAssembly: {aotDllName}, mode: {mode}, result: {err}");
#endif
            }
        }

        private async UniTask<Assembly> LoadHybridAssembliesAsync()
        {
            await LoadMetadataForAOTAssembliesAsync();

            Assembly mainLogicAssembly = null;
            var hotUpdateDllNames = PatchSettingsUtils.PatchHybridConfig.HotUpdateAssemblies;
            if (hotUpdateDllNames == null || hotUpdateDllNames.Count == 0)
                return null;

            string logicMainDllName = PatchSettingsUtils.PatchHybridConfig.LogicMainDllName;
            foreach (var hotUpdateDllName in hotUpdateDllNames)
            {
                Debug.Log($"加载热更程序集：{hotUpdateDllName}");
                byte[] assemblyBytes = await LoadAssemblyBytesAsync(hotUpdateDllName);
                if (assemblyBytes == null || assemblyBytes.Length == 0)
                {
                    throw new Exception(
                        PatchBootstrapL10n.Get(PatchLocalizationKey.LoadAssemblyHotUpdateFailed, hotUpdateDllName));
                }

                var assembly = Assembly.Load(assemblyBytes);
                string assemblySimpleName = assembly.GetName().Name;
                string assemblyDllName = $"{assemblySimpleName}.dll";
                Debug.Log($"程序集已加载：{assemblySimpleName}");

                if (string.Equals(logicMainDllName, hotUpdateDllName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(logicMainDllName, assemblyDllName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(logicMainDllName, assemblySimpleName, StringComparison.OrdinalIgnoreCase))
                {
                    mainLogicAssembly = assembly;
                }
            }

            return mainLogicAssembly;
        }

        private async UniTask<byte[]> LoadAssemblyBytesAsync(string assemblyName)
        {
            var package = YooAssets.TryGetPackage(ProcedureSession.DllPackageName);
            if (package == null)
                return null;

            var asyncHandle = package.LoadAssetAsync<TextAsset>(assemblyName);
            try
            {
                await asyncHandle.ToUniTask();
                if (asyncHandle.Status != EOperationStatus.Succeed)
                    return null;

                var textAsset = asyncHandle.AssetObject as TextAsset;
                return textAsset != null ? textAsset.bytes : null;
            }
            finally
            {
                asyncHandle.Release();
            }
        }

        private Assembly GetMainLogicAssembly()
        {
            string logicMainDllName = PatchSettingsUtils.PatchHybridConfig.LogicMainDllName;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string assemblySimpleName = assembly.GetName().Name;
                if (string.Equals(logicMainDllName, $"{assemblySimpleName}.dll", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(logicMainDllName, assemblySimpleName, StringComparison.OrdinalIgnoreCase))
                {
                    return assembly;
                }
            }
            return null;
        }

        private void LoadAssemblyFail(string message)
        {
            Debug.LogError(message);
            InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.LoadAssemblyFailedTitle));
            InitialCtrl.ShowMessageBox(
                PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
                PatchBootstrapL10n.Get(PatchLocalizationKey.LoadAssemblyRetryMessage, message),
                () => { ProcedureProcess.ChangeProcedure<ProcedureLoadAssembly>(ProcedureName.ProcedureLoadAssembly); },
                () => { ProcedureProcess.QuitApplication(); });
        }
    }
}
