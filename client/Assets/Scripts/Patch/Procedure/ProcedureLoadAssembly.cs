using HybridCLR;
using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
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
#if !UNITY_EDITOR
	            if (PatchSettingsUtils.PatchHybridConfig.EnableHyBridCLR)
	                await LoadMetadataForAOTAssembliesAsync();
#endif

	            Assembly mainLogicAssembly;
	            if (!PatchSettingsUtils.PatchHybridConfig.EnableHyBridCLR ||
	                ProcedureSession.ServerTypeEnum == PatchServerTypeEnum.Editor)
					mainLogicAssembly = GetMainLogicAssembly();
	            else
	            	mainLogicAssembly = await LoadHotUpdateAssembliesAsync();

	            if (mainLogicAssembly == null)
	                Debug.LogWarning("[ProcedureLoadAssembly] 未找到主逻辑程序集，后续入口调用可能失败。");

	            ProcedureProcess.ChangeProcedure<ProcedureStartGame>(ProcedureName.ProcedureStartGame);
	        }
	        catch (Exception ex)
	        {
	            LoadAssemblyFail(ex.Message);
	        }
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
	            var textAsset = await LoadAssemblyAssetAsync(aotDllName);
	            if (textAsset == null)
	                throw new Exception($"加载 AOT 元数据失败：{aotDllName}");

	            Debug.Log($"加载 AOT 元数据成功：{textAsset.name}");

#if ENABLE_HYBRIDCLR
	            HomologousImageMode mode = HomologousImageMode.SuperSet;
	            LoadImageErrorCode err = (LoadImageErrorCode)RuntimeApi.LoadMetadataForAOTAssembly(textAsset.bytes, mode);
	            Debug.Log($"LoadMetadataForAOTAssembly: {textAsset.name}, mode: {mode}, result: {err}");
#endif
	        }
	    }

	    private async UniTask<Assembly> LoadHotUpdateAssembliesAsync()
	    {
	        Assembly mainLogicAssembly = null;
	        var hotUpdateDllNames = PatchSettingsUtils.PatchHybridConfig.HotUpdateAssemblies;

	        foreach (var hotUpdateDllName in hotUpdateDllNames)
	        {
	            Debug.Log($"加载热更程序集：{hotUpdateDllName}");
	            var textAsset = await LoadAssemblyAssetAsync(hotUpdateDllName);
	            if (textAsset == null)
	                throw new Exception($"加载热更程序集失败：{hotUpdateDllName}");

	            var assembly = Assembly.Load(textAsset.bytes);
	            Debug.Log($"程序集已加载：{assembly.GetName().Name}");

	            if (string.Compare(PatchSettingsUtils.PatchHybridConfig.LogicMainDllName, textAsset.name,
	                StringComparison.Ordinal) == 0)
	            {
	                mainLogicAssembly = assembly;
	            }
	        }

	        return mainLogicAssembly;
	    }

	    private async UniTask<TextAsset> LoadAssemblyAssetAsync(string assemblyName)
	    {
	        var package = YooAssets.GetPackage(ProcedureSession.DllPackageName);
	        if (package == null)
	        {
	            var handle = YooAssets.LoadAssetSync<TextAsset>(assemblyName);
	            return handle?.AssetObject as TextAsset;
	        }

	        var asyncHandle = package.LoadAssetAsync<TextAsset>(assemblyName);
	        await asyncHandle.ToUniTask();
	        return asyncHandle.AssetObject as TextAsset;
	    }

	    private Assembly GetMainLogicAssembly()
	    {
	        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
	        {
	            if (string.Compare(PatchSettingsUtils.PatchHybridConfig.LogicMainDllName,
	                $"{assembly.GetName().Name}.dll", StringComparison.Ordinal) == 0)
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