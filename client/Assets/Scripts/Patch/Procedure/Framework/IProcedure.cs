namespace Patch
{
    public interface IProcedure
    {
        void Init(ProcedureSession session, ProcedureProcess process);
        void Execute();
        void Exit();
    }
}