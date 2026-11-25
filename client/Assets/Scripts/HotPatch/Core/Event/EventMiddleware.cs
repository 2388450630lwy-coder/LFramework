using Game.Logger;

namespace Game.Core
{
    public readonly struct EventContext
    {
        public string EventName { get; }
        public int SubscriberCount { get; }

        public EventContext(string eventName, int subscriberCount)
        {
            EventName = eventName;
            SubscriberCount = subscriberCount;
        }
    }

    public interface IEventMiddleware
    {
        void OnBeforeBroadcast(in EventContext context);
        void OnAfterBroadcast(in EventContext context);
    }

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
