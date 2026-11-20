using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;

namespace Patch
{
	public class ProcedureStartGame : ProcedureBase
	{
	    protected override void OnExecute()
	    {
	        InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.StartGameLoadingTitle));
	        StartGame().Forget();
	    }

	    private async UniTaskVoid StartGame()
	    {
	        await UniTask.Delay(TimeSpan.FromSeconds(1f));
	        InitialCtrl.SetLoadTitle(PatchBootstrapL10n.Get(PatchLocalizationKey.StartGameLoadingSceneTitle));

	        if (await LoadGameScene())
	            InitialCtrl.Dispose();
	    }

	    private async UniTask<bool> LoadGameScene()
	    {
	        PatchResourcesConfig resourcesConfig = PatchSettingsUtils.PatchSettings.PatchResourcesConfig;
	        string sceneName = resourcesConfig.GameSceneName;
	        string packageName = resourcesConfig.ResPackageNames[0];

	        Debug.Log($"准备进入游戏场景: {sceneName}");

	        var package = YooAssets.GetPackage(packageName);
	        if (package == null)
	        {
	            Debug.LogError($"找不到名为 {packageName} 的资源包");
	            OnLoadGameSceneFailed(PatchBootstrapL10n.Get(PatchLocalizationKey.StartGamePackageNotFound, packageName));
	            return false;
	        }

	        YooAssets.SetDefaultPackage(package);

	        var handle = package.LoadSceneAsync(sceneName, LoadSceneMode.Single, LocalPhysicsMode.None, suspendLoad: true);

	        if (!handle.UnSuspend())
	        {
	            Debug.LogError($"无法激活场景加载: {sceneName}");
	            OnLoadGameSceneFailed(PatchBootstrapL10n.Get(PatchLocalizationKey.StartGameSceneSuspendFailed, sceneName));
	            handle.Release();
	            return false;
	        }

	        await handle.ToUniTask();

	        if (handle.Status != EOperationStatus.Succeed)
	        {
	            Debug.LogError($"加载场景失败: {sceneName}, 错误: {handle.LastError}");
	            OnLoadGameSceneFailed(PatchBootstrapL10n.Get(
	                PatchLocalizationKey.StartGameSceneLoadFailed, sceneName, handle.LastError));
	            handle.Release();
	            return false;
	        }

	        Debug.Log($"场景加载完成: {sceneName}");
	        return true;
	    }

	    private void OnLoadGameSceneFailed(string message)
	    {
	        InitialCtrl.ShowMessageBox(
	            PatchBootstrapL10n.Get(PatchLocalizationKey.CommonErrorTitle),
	            message,
	            () => { StartGame().Forget(); },
	            () => { ProcedureProcess.QuitApplication(); });
	    }
	}
}
