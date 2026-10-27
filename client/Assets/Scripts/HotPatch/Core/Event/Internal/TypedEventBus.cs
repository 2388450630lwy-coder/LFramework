using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class TypedEventBus
    {
        private readonly Dictionary<Type, List<EventListenerEntry>> _listeners = new();
        private readonly EventDebugRecorder _debugRecorder;

        public TypedEventBus(EventDebugRecorder debugRecorder)
        {
            _debugRecorder = debugRecorder;
        }

        public bool Register<TEvent>( Action<TEvent> handler, object owner, int priority, bool isOnce)
        {
            if (handler == null)
                return false;

            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
            {
                entries = new List<EventListenerEntry>();
                _listeners[eventType] = entries;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Handler.Equals(handler))
                {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    GameLogger.LogWarning($"RegisterEvent duplicate ignored. Event={eventType.Name}, Handler={handler.Method.Name}");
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
            _debugRecorder.RecordSubscriptionAdded(eventType.Name, handler, owner, priority);
            return true;
        }

        public void Unregister<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
                return;

            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!entries[i].Handler.Equals(handler))
                    continue;

                entries.RemoveAt(i);
                _debugRecorder.RecordSubscriptionRemoved(eventType.Name, handler, null);

                if (entries.Count == 0)
                    _listeners.Remove(eventType);

                return;
            }
        }

        public void UnregisterOwner(object owner)
        {
            if (owner == null)
                return;

            var emptyTypes = new List<Type>();

            foreach (KeyValuePair<Type, List<EventListenerEntry>> pair in _listeners)
            {
                List<EventListenerEntry> entries = pair.Value;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    if (!ReferenceEquals(entries[i].Owner, owner))
                        continue;

                    EventListenerEntry removed = entries[i];
                    entries.RemoveAt(i);
                    _debugRecorder.RecordSubscriptionRemoved(pair.Key.Name, removed.Handler, owner);
                }

                if (entries.Count == 0)
                    emptyTypes.Add(pair.Key);
            }

            for (int i = 0; i < emptyTypes.Count; i++)
                _listeners.Remove(emptyTypes[i]);
        }

        public int Broadcast<TEvent>( TEvent eventData, Action<EventListenerEntry, Exception> onHandlerError,
            List<EventListenerEntry> onceEntries)
        {
            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return 0;

            int invokeCount = 0;
            var snapshot = entries.ToArray();

            for (int i = 0; i < snapshot.Length; i++)
            {
                EventListenerEntry entry = snapshot[i];
                if (entry.Handler is not Action<TEvent> handler)
                    continue;

                try
                {
                    handler.Invoke(eventData);
                    invokeCount++;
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

        public void RemoveOnceEntries<TEvent>(List<EventListenerEntry> onceEntries)
        {
            if (onceEntries.Count == 0)
                return;

            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return;

            for (int i = 0; i < onceEntries.Count; i++)
            {
                EventListenerEntry onceEntry = onceEntries[i];
                for (int j = entries.Count - 1; j >= 0; j--)
                {
                    if (!entries[j].Handler.Equals(onceEntry.Handler))
                        continue;

                    entries.RemoveAt(j);
                    _debugRecorder.RecordSubscriptionRemoved(eventType.Name, onceEntry.Handler, onceEntry.Owner);
                    break;
                }
            }

            if (entries.Count == 0)
                _listeners.Remove(eventType);

            onceEntries.Clear();
        }

        public int GetSubscriberCount<TEvent>()
        {
            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return 0;

            return entries.Count;
        }

        public bool HasOwnerSubscription<TEvent>(object owner)
        {
            if (owner == null)
                return false;

            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return false;

            for (int i = 0; i < entries.Count; i++)
            {
                if (ReferenceEquals(entries[i].Owner, owner))
                    return true;
            }

            return false;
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
