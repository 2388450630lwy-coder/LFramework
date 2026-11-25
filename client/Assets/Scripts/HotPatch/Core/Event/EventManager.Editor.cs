#if UNITY_EDITOR

using System;
using System.Diagnostics;

namespace Game.Core
{
    public sealed partial class EventManager
    {
        private const double TimestampToMilliseconds = 1000d;

        public static event Action<string, int, double> BroadcastRecorded;

        public void CollectSubscriptions(Action<string, Delegate, object, int> collect)
        {
            _typedEventBus?.CollectSubscriptions(collect);
            _intEventBus?.CollectSubscriptions(collect);
        }

        private void RecordBroadcast(string eventName, int invokeCount)
        {
            if (BroadcastRecorded == null)
                return;

            long startTimestamp = Stopwatch.GetTimestamp();
            BroadcastRecorded(eventName, invokeCount, GetElapsedMilliseconds(startTimestamp));
        }

        private static double GetElapsedMilliseconds(long startTimestamp)
        {
            return (Stopwatch.GetTimestamp() - startTimestamp) * TimestampToMilliseconds / Stopwatch.Frequency;
        }
    }
}

#endif
