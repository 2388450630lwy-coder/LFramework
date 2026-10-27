using Game.Logger;

namespace Game.Core
{
    public sealed class ZeroSubscriberWarnMiddleware : IEventMiddleware
    {
        public void OnBeforeBroadcast(in EventContext context)
        {
            if (context.SubscriberCount > 0)
                return;

            GameLogger.LogWarning($"BroadcastEvent with zero subscribers. Event={context.EventName}");
        }

        public void OnAfterBroadcast(in EventContext context)
        {
        }
    }
}
