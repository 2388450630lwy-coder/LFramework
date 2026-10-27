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
}
