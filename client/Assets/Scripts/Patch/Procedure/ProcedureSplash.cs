namespace Patch
{
	public class ProcedureSplash : ProcedureBase
	{
	    protected override void OnExecute()
	    {
	        //播放 Splash动画
	        //热更新阶段文本初始化
	        // 初始化加载
	        InitialCtrl.Initialize();
	        // 初始化资源包
	        ProcedureProcess.ChangeProcedure<ProcedureInitPackage>(ProcedureName.ProcedureInitPackage);
	    }
	}
}
