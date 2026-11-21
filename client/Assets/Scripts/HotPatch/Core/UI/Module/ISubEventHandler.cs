namespace Game.Core.UI.Module
{
    public interface ISubEventHandler
    {
        void OnSubEventTrigger(int eventId, params object[] args);
    }
}