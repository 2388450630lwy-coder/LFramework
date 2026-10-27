namespace Game.Core
{
    public abstract class FsmState<TOwner>
    {
        internal void Init(IFsm<TOwner> fsm)
        {
            OnInit(fsm);
        }

        internal void Enter(IFsm<TOwner> fsm)
        {
            OnEnter(fsm);
        }

        internal void Update(IFsm<TOwner> fsm, float elapseSeconds, float realElapseSeconds)
        {
            OnUpdate(fsm, elapseSeconds, realElapseSeconds);
        }

        internal void Leave(IFsm<TOwner> fsm, bool isShutdown)
        {
            OnLeave(fsm, isShutdown);
        }

        internal void Destroy(IFsm<TOwner> fsm)
        {
            OnDestroy(fsm);
        }

        protected virtual void OnInit(IFsm<TOwner> fsm)
        {
        }

        protected virtual void OnEnter(IFsm<TOwner> fsm)
        {
        }

        protected virtual void OnUpdate(IFsm<TOwner> fsm, float elapseSeconds, float realElapseSeconds)
        {
        }

        protected virtual void OnLeave(IFsm<TOwner> fsm, bool isShutdown)
        {
        }

        protected virtual void OnDestroy(IFsm<TOwner> fsm)
        {
        }

        protected void ChangeState<TState>(IFsm<TOwner> fsm) where TState : FsmState<TOwner>
        {
            fsm?.ChangeState<TState>();
        }
    }
}
