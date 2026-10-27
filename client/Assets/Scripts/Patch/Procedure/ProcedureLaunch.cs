using UnityEngine;

namespace Patch
{
	public class ProcedureLaunch : ProcedureBase
	{
	    protected override void OnInit()
	    {
	    }

	    protected override void OnExecute()
	    {
	        Application.targetFrameRate = 60;
	        ProcedureProcess?.ChangeProcedure<ProcedureSplash>(ProcedureName.ProcedureSplash);
	    }

	    protected override void OnExit()
	    {
	    }
	}
}
