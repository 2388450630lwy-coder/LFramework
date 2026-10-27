namespace Patch
{
	public abstract class ProcedureBase : IProcedure
	{
	    protected ProcedureSession ProcedureSession;
	    protected ProcedureProcess ProcedureProcess;

	    public void Init(ProcedureSession session, ProcedureProcess process)
	    {
	        ProcedureSession = session;
	        ProcedureProcess = process;
	        OnInit();
	    }
		
	    public void Execute()
	    {
	        OnExecute();
	    }

	    public void Exit()
	    {
	        OnExit();
	    }

	    protected virtual void OnInit() { }
	    protected abstract void OnExecute();
	    protected virtual void OnExit() { }


    }
}
