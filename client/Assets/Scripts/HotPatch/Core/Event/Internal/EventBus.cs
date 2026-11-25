using System;
using System.Buffers;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class EventListenerEntry
    {
        public Delegate Handler;
        public object Owner;
        public int Priority;
        public bool IsOnce;
        public bool HasInvokedOnce;
    }

    internal sealed class TypedEventBus
    {
        private readonly Dictionary<Type, List<EventListenerEntry>> _listeners = new();
        private readonly List<Type> _emptyTypes = new();

        public TypedEventBus()
        {
        }

        public bool Register<TEvent>(Action<TEvent> handler, object owner, int priority, bool isOnce)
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
                EventListenerEntry entry = entries[i];
                if (!entry.Handler.Equals(handler))
                    continue;

                entries.RemoveAt(i);

                if (entries.Count == 0)
                    _listeners.Remove(eventType);

                return;
            }
        }

        public void UnregisterOwner(object owner)
        {
            if (owner == null)
                return;

            _emptyTypes.Clear();

            foreach (KeyValuePair<Type, List<EventListenerEntry>> pair in _listeners)
            {
                List<EventListenerEntry> entries = pair.Value;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    if (!ReferenceEquals(entries[i].Owner, owner))
                        continue;

                    entries.RemoveAt(i);
                }

                if (entries.Count == 0)
                    _emptyTypes.Add(pair.Key);
            }

            for (int i = 0; i < _emptyTypes.Count; i++)
                _listeners.Remove(_emptyTypes[i]);
        }

        public int Broadcast<TEvent>(TEvent eventData, Action<EventListenerEntry, Exception> onHandlerError)
        {
            Type eventType = typeof(TEvent);
            if (!_listeners.TryGetValue(eventType, out List<EventListenerEntry> entries))
                return 0;

            int invokeCount = 0;
            int count = entries.Count;
            EventListenerEntry[] snapshot = ArrayPool<EventListenerEntry>.Shared.Rent(count);
            entries.CopyTo(snapshot, 0);

            try
            {
                for (int i = 0; i < count; i++)
                {
                    EventListenerEntry entry = snapshot[i];
                    if (entry.Handler is not Action<TEvent> handler)
                        continue;

                    if (entry.IsOnce && !TryConsumeOnce(eventType, entries, entry))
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
                }
            }
            finally
            {
                ArrayPool<EventListenerEntry>.Shared.Return(snapshot, clearArray: true);
            }

            return invokeCount;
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

#if UNITY_EDITOR
        public void CollectSubscriptions(List<EventSubscriptionInfo> subscriptions)
        {
            foreach (KeyValuePair<Type, List<EventListenerEntry>> pair in _listeners)
            {
                string eventName = pair.Key.Name;
                List<EventListenerEntry> entries = pair.Value;
                for (int i = 0; i < entries.Count; i++)
                {
                    EventListenerEntry entry = entries[i];
                    subscriptions.Add(new EventSubscriptionInfo(eventName, entry.Handler, entry.Owner, entry.Priority));
                }
            }
        }
#endif

        public void Clear()
        {
            _listeners.Clear();
        }

        private bool TryConsumeOnce(Type eventType, List<EventListenerEntry> entries, EventListenerEntry entry)
        {
            if (entry.HasInvokedOnce)
                return false;

            entry.HasInvokedOnce = true;
            if (entries.Remove(entry) && entries.Count == 0)
                _listeners.Remove(eventType);

            return true;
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

    internal sealed class IntEventBus
    {
        private readonly Dictionary<int, List<EventListenerEntry>> _listeners = new();
        private readonly List<int> _emptyIds = new();

        public IntEventBus()
        {
        }

        public bool Register(int eventId, Delegate handler, object owner, int priority, bool isOnce)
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
                EventListenerEntry entry = entries[i];
                if (!entry.Handler.Equals(handler))
                    continue;

                entries.RemoveAt(i);

                if (entries.Count == 0)
                    _listeners.Remove(eventId);

                return;
            }
        }

        public void UnregisterOwner(object owner)
        {
            if (owner == null)
                return;

            _emptyIds.Clear();

            foreach (KeyValuePair<int, List<EventListenerEntry>> pair in _listeners)
            {
                List<EventListenerEntry> entries = pair.Value;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    if (!ReferenceEquals(entries[i].Owner, owner))
                        continue;

                    entries.RemoveAt(i);
                }

                if (entries.Count == 0)
                    _emptyIds.Add(pair.Key);
            }

            for (int i = 0; i < _emptyIds.Count; i++)
                _listeners.Remove(_emptyIds[i]);
        }

        public int Broadcast(int eventId, GameEventArgs args, Action<EventListenerEntry, Exception> onHandlerError)
        {
            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return 0;

            int invokeCount = 0;
            int count = entries.Count;
            EventListenerEntry[] snapshot = ArrayPool<EventListenerEntry>.Shared.Rent(count);
            entries.CopyTo(snapshot, 0);

            try
            {
                for (int i = 0; i < count; i++)
                {
                    EventListenerEntry entry = snapshot[i];
                    if (entry.IsOnce && !TryConsumeOnce(eventId, entries, entry))
                        continue;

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
                }
            }
            finally
            {
                ArrayPool<EventListenerEntry>.Shared.Return(snapshot, clearArray: true);
            }

            return invokeCount;
        }

        public int GetSubscriberCount(int eventId)
        {
            if (!_listeners.TryGetValue(eventId, out List<EventListenerEntry> entries))
                return 0;

            return entries.Count;
        }

#if UNITY_EDITOR
        public void CollectSubscriptions(List<EventSubscriptionInfo> subscriptions)
        {
            foreach (KeyValuePair<int, List<EventListenerEntry>> pair in _listeners)
            {
                string eventName = pair.Key.ToString();
                List<EventListenerEntry> entries = pair.Value;
                for (int i = 0; i < entries.Count; i++)
                {
                    EventListenerEntry entry = entries[i];
                    subscriptions.Add(new EventSubscriptionInfo(eventName, entry.Handler, entry.Owner, entry.Priority));
                }
            }
        }
#endif

        public void Clear()
        {
            _listeners.Clear();
        }

        private bool TryConsumeOnce(int eventId, List<EventListenerEntry> entries, EventListenerEntry entry)
        {
            if (entry.HasInvokedOnce)
                return false;

            entry.HasInvokedOnce = true;
            if (entries.Remove(entry) && entries.Count == 0)
                _listeners.Remove(eventId);

            return true;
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
