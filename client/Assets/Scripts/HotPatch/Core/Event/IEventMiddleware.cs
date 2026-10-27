namespace Game.Core
{
    public interface IEventMiddleware
    {
        void OnBeforeBroadcast(in EventContext context);
        void OnAfterBroadcast(in EventContext context);
    }
}
