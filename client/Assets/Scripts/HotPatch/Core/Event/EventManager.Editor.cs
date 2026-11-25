#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class EventManager
    {
        private const double TimestampToMilliseconds = 1000d;

        public static event Action<string, int, double> BroadcastRecorded;

        public void CollectSubscriptions(List<EventSubscriptionInfo> subscriptions)
        {
            subscriptions.Clear();
            _typedEventBus?.CollectSubscriptions(subscriptions);
            _intEventBus?.CollectSubscriptions(subscriptions);
        }

        private static long? BeginBroadcastRecording()
        {
            return BroadcastRecorded != null ? Stopwatch.GetTimestamp() : null;
        }

        private static void RecordBroadcast(string eventName, int invokeCount, long? startTimestamp)
        {
            var recorder = BroadcastRecorded;
            if (!startTimestamp.HasValue || recorder == null)
                return;

            double durationMs = (Stopwatch.GetTimestamp() - startTimestamp.Value) * TimestampToMilliseconds
                / Stopwatch.Frequency;
            try
            {
                recorder(eventName, invokeCount, durationMs);
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"BroadcastRecorded observer error. Event={eventName}, Error={exception}");
            }
        }
    }

    public readonly struct EventSubscriptionInfo
    {
        public readonly string EventName;
        public readonly string HandlerName;
        public readonly string OwnerName;
        public readonly int Priority;

        internal EventSubscriptionInfo(string eventName, Delegate handler, object owner, int priority)
        {
            EventName = eventName;
            HandlerName = handler.Method.Name;
            OwnerName = owner != null ? owner.GetType().Name : string.Empty;
            Priority = priority;
        }
    }
}

#endif
