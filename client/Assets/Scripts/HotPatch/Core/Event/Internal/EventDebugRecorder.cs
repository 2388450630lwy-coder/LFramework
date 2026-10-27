using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Game.Core
{
    public sealed class EventSubscriptionInfo
    {
        public string EventName;
        public string HandlerName;
        public string OwnerName;
        public int Priority;
    }

    public sealed class EventBroadcastRecord
    {
        public string EventName;
        public float Time;
        public int SubscriberCount;
        public double DurationMs;
    }

    internal sealed class EventDebugRecorder
    {
        private const int MaxBroadcastHistoryCount = 128;

        private readonly List<EventSubscriptionInfo> _subscriptions = new();
        private readonly List<EventBroadcastRecord> _broadcastHistory = new();

        public IReadOnlyList<EventSubscriptionInfo> Subscriptions => _subscriptions;
        public IReadOnlyList<EventBroadcastRecord> BroadcastHistory => _broadcastHistory;

        public void RecordSubscriptionAdded(string eventName, Delegate handler, object owner, int priority)
        {
            _subscriptions.Add(new EventSubscriptionInfo
            {
                EventName = eventName,
                HandlerName = handler.Method.Name,
                OwnerName = owner != null ? owner.GetType().Name : string.Empty,
                Priority = priority,
            });
        }

        public void RecordSubscriptionRemoved(string eventName, Delegate handler, object owner)
        {
            for (int i = _subscriptions.Count - 1; i >= 0; i--)
            {
                var info = _subscriptions[i];
                if (info.EventName != eventName)
                    continue;

                if (handler != null && info.HandlerName != handler.Method.Name)
                    continue;

                if (owner != null && info.OwnerName != owner.GetType().Name)
                    continue;

                _subscriptions.RemoveAt(i);

                if (handler != null)
                    return;
            }
        }

        public void RecordBroadcast(string eventName, int subscriberCount, double durationMs)
        {
            _broadcastHistory.Add(new EventBroadcastRecord
            {
                EventName = eventName,
                Time = UnityEngine.Time.realtimeSinceStartup,
                SubscriberCount = subscriberCount,
                DurationMs = durationMs,
            });

            if (_broadcastHistory.Count > MaxBroadcastHistoryCount)
                _broadcastHistory.RemoveAt(0);
        }

        public void Clear()
        {
            _subscriptions.Clear();
            _broadcastHistory.Clear();
        }
    }
}
