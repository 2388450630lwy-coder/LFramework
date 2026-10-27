
namespace Game.Core.UI.Module
{
    public interface ISubEventHandler
    {
        void OnSubEventTrigger(int eventID, params object[] objs);
    }
}