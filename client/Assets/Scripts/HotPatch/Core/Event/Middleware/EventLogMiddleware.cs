using Game.Logger;

namespace Game.Core
{
    public sealed class EventLogMiddleware : IEventMiddleware
    {
        public void OnBeforeBroadcast(in EventContext context)
        {
            GameLogger.Log($"BroadcastEvent begin. Event={context.EventName}, Subscribers={context.SubscriberCount}");
        }

        public void OnAfterBroadcast(in EventContext context)
        {
            GameLogger.Log($"BroadcastEvent end. Event={context.EventName}");
        }
    }
}
