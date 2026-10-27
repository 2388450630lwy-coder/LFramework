using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

namespace Patch
{
	public class ProcedureDownloadOver : ProcedureBase
	{
	    protected override void OnExecute()
	    {
	        string loadTitle = PatchBootstrapL10n.Get(PatchLocalizationKey.DownloadOverCompleteTitle);
	        Debug.Log(loadTitle);
	        InitialCtrl.SetLoadTitle(loadTitle);
	        DownloadOver().Forget();
	    }

	    private async UniTaskVoid DownloadOver()
	    {
	        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));
	        ProcedureProcess.ChangeProcedure<ProcedureClearCache>(ProcedureName.ProcedureClearCache);
	    }
	}
}