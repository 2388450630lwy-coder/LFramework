using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class IntEventBus
    {
        private readonly Dictionary<int, List<EventListenerEntry>> _listeners = new();
        private readonly EventDebugRecorder _debugRecorder;

        public IntEventBus(EventDebugRecorder debugRecorder)
        {
            _debugRecorder = debugRecorder;
        }

        public bool Register( int eventId, Delegate handler, object owner, int priority, bool isOnce)
        {
            if (handler == null)
                return false;

            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
            {
                entries = new List<EventListenerEntry>();
                _listeners[eventId] = entries;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Handler.Equals(handler))
                {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    GameLogger.LogWarning($"RegisterEvent duplicate ignored. EventId={eventId}, Handler={handler.Method.Name}");
#endif
                    return false;
                }
            }

            var entry = new EventListenerEntry
            {
                Handler = handler,
                Owner = owner,
                Priority = priority,
                IsOnce = isOnce,
            };

            InsertByPriority(entries, entry);
            _debugRecorder.RecordSubscriptionAdded(eventId.ToString(), handler, owner, priority);
            return true;
        }

        public void Unregister(int eventId, Delegate handler)
        {
            if (handler == null)
                return;

            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!entries[i].Handler.Equals(handler))
                    continue;

                entries.RemoveAt(i);
                _debugRecorder.RecordSubscriptionRemoved(eventId.ToString(), handler, null);

                if (entries.Count == 0)
                    _listeners.Remove(eventId);

                return;
            }
        }

        public void UnregisterOwner(object owner)
        {
            if (owner == null)
                return;

            var emptyIds = new List<int>();

            foreach (KeyValuePair<int, List<EventListenerEntry>> pair in _listeners)
            {
                List<EventListenerEntry> entries = pair.Value;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    if (!ReferenceEquals(entries[i].Owner, owner))
                        continue;

                    EventListenerEntry removed = entries[i];
                    entries.RemoveAt(i);
                    _debugRecorder.RecordSubscriptionRemoved(pair.Key.ToString(), removed.Handler, owner);
                }

                if (entries.Count == 0)
                    emptyIds.Add(pair.Key);
            }

            for (int i = 0; i < emptyIds.Count; i++)
                _listeners.Remove(emptyIds[i]);
        }

        public int Broadcast( int eventId, GameEventArgs args, Action<EventListenerEntry, Exception> onHandlerError,
            List<EventListenerEntry> onceEntries)
        {
            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return 0;

            int invokeCount = 0;
            var snapshot = entries.ToArray();

            for (int i = 0; i < snapshot.Length; i++)
            {
                EventListenerEntry entry = snapshot[i];

                try
                {
                    if (entry.Handler is Action handler)
                    {
                        handler.Invoke();
                        invokeCount++;
                    }
                    else if (entry.Handler is Action<GameEventArgs> argsHandler)
                    {
                        argsHandler.Invoke(args);
                        invokeCount++;
                    }
                }
                catch (Exception ex)
                {
                    onHandlerError?.Invoke(entry, ex);
                }

                if (entry.IsOnce)
                    onceEntries.Add(entry);
            }

            return invokeCount;
        }

        public void RemoveOnceEntries(int eventId, List<EventListenerEntry> onceEntries)
        {
            if (onceEntries.Count == 0)
                return;

            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return;

            for (int i = 0; i < onceEntries.Count; i++)
            {
                EventListenerEntry onceEntry = onceEntries[i];
                for (int j = entries.Count - 1; j >= 0; j--)
                {
                    if (!entries[j].Handler.Equals(onceEntry.Handler))
                        continue;

                    entries.RemoveAt(j);
                    _debugRecorder.RecordSubscriptionRemoved(eventId.ToString(), onceEntry.Handler, onceEntry.Owner);
                    break;
                }
            }

            if (entries.Count == 0)
                _listeners.Remove(eventId);

            onceEntries.Clear();
        }

        public int GetSubscriberCount(int eventId)
        {
            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return 0;

            return entries.Count;
        }

        public void Clear()
        {
            _listeners.Clear();
        }

        private static void InsertByPriority(List<EventListenerEntry> entries, EventListenerEntry entry)
        {
            int insertIndex = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entry.Priority <= entries[i].Priority)
                    continue;

                insertIndex = i;
                break;
            }

            entries.Insert(insertIndex, entry);
        }
    }
}
