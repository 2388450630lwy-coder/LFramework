using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed partial class EventManager : GameSingleObject<EventManager>
    {
        private const int MaxBroadcastDepth = 8;
        private const int MaxDeferredBroadcastCount = 256;

        private readonly Dictionary<int, string> _intEventNames = new();
        private static readonly Action<EventListenerEntry, Exception> _onHandlerError = OnHandlerError;

        private TypedEventBus _typedEventBus;
        private IntEventBus _intEventBus;
        private readonly List<IEventMiddleware> _middlewares = new();
        private readonly Queue<Action> _deferredBroadcasts = new();
        private readonly Dictionary<Type, int> _typedBroadcastDepth = new();
        private readonly Dictionary<int, int> _intBroadcastDepth = new();

        protected override void OnInit()
        {
            _typedEventBus = new TypedEventBus();
            _intEventBus = new IntEventBus();
            RegisterDefaultMiddlewares();
        }

        protected override void OnUpdate()
        {
            FlushDeferredBroadcasts();
        }

        protected override void OnRelease()
        {
            _deferredBroadcasts.Clear();
            _typedBroadcastDepth.Clear();
            _intBroadcastDepth.Clear();
            _middlewares.Clear();

            _typedEventBus?.Clear();
            _intEventBus?.Clear();

            _typedEventBus = null;
            _intEventBus = null;
        }

        public void AddMiddleware(IEventMiddleware middleware)
        {
            if (middleware == null)
                return;

            if (_middlewares.Contains(middleware))
                return;

            _middlewares.Add(middleware);
        }

        public void RemoveMiddleware(IEventMiddleware middleware)
        {
            if (middleware == null)
                return;

            _middlewares.Remove(middleware);
        }

        #region RegisterEvent - Typed

        public void RegisterEvent<TEvent>(Action<TEvent> handler, int priority = 0)
        {
            _typedEventBus.Register(handler, null, priority, false);
        }

        public void RegisterEvent<TEvent>(object owner, Action<TEvent> handler, int priority = 0)
        {
            _typedEventBus.Register(handler, owner, priority, false);
        }

        public void RegisterEventOnce<TEvent>(Action<TEvent> handler, int priority = 0)
        {
            _typedEventBus.Register(handler, null, priority, true);
        }

        #endregion

        #region UnregisterEvent - Typed

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
            _typedEventBus.Unregister(handler);
        }

        public void UnregisterEvent(object owner)
        {
            _typedEventBus.UnregisterOwner(owner);
            _intEventBus.UnregisterOwner(owner);
        }

        public bool HasEventListener<TEvent>(object owner)
        {
            return _typedEventBus.HasOwnerSubscription<TEvent>(owner);
        }

        #endregion

        #region BroadcastEvent - Typed

        public void BroadcastEvent<TEvent>(TEvent eventData)
        {
            Type eventType = typeof(TEvent);
            string eventName = eventType.Name;
            int subscriberCount = _typedEventBus.GetSubscriberCount<TEvent>();

            if (!BeginBroadcast(_typedBroadcastDepth, eventType, eventName))
                return;

            try
            {
                InvokeBeforeMiddleware(eventName, subscriberCount);
#if UNITY_EDITOR
                long? startTimestamp = BeginBroadcastRecording();
                int invokeCount = _typedEventBus.Broadcast(eventData, _onHandlerError);
                RecordBroadcast(eventName, invokeCount, startTimestamp);
#else
                _typedEventBus.Broadcast(eventData, _onHandlerError);
#endif
                InvokeAfterMiddleware(eventName, subscriberCount);
            }
            finally
            {
                EndBroadcast(_typedBroadcastDepth, eventType);
            }
        }

        public void BroadcastEventDeferred<TEvent>(TEvent eventData)
        {
            if (_deferredBroadcasts.Count >= MaxDeferredBroadcastCount)
            {
                GameLogger.LogError($"BroadcastEventDeferred queue overflow. Event={typeof(TEvent).Name}");
                return;
            }

            TEvent copy = eventData;
            _deferredBroadcasts.Enqueue(() => BroadcastEvent(copy));
        }

        #endregion

        #region RegisterEvent - Int

        public void RegisterEvent(GameEventId eventId, Action handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, null, priority, false);
        }

        public void RegisterEvent(GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, null, priority, false);
        }

        public void RegisterEvent(object owner, GameEventId eventId, Action handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, owner, priority, false);
        }

        public void RegisterEvent(object owner, GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, owner, priority, false);
        }

        public void RegisterEventOnce(GameEventId eventId, Action handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, null, priority, true);
        }

        public void RegisterEventOnce(GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intEventBus.Register((int)eventId, handler, null, priority, true);
        }

        #endregion

        #region UnregisterEvent - Int

        public void UnregisterEvent(GameEventId eventId, Action handler)
        {
            _intEventBus.Unregister((int)eventId, handler);
        }

        public void UnregisterEvent(GameEventId eventId, Action<GameEventArgs> handler)
        {
            _intEventBus.Unregister((int)eventId, handler);
        }

        #endregion

        #region BroadcastEvent - Int

        public void BroadcastEvent(GameEventId eventId)
        {
            BroadcastEventInternal((int)eventId, null);
        }

        public void BroadcastEvent(GameEventId eventId, GameEventArgs args)
        {
            BroadcastEventInternal((int)eventId, args);
        }

        #endregion

        private void BroadcastEventInternal(int eventId, GameEventArgs args)
        {
            string eventName = GetIntEventName(eventId);
            int subscriberCount = _intEventBus.GetSubscriberCount(eventId);

            if (!BeginBroadcast(_intBroadcastDepth, eventId, eventName))
                return;

            try
            {
                InvokeBeforeMiddleware(eventName, subscriberCount);
#if UNITY_EDITOR
                long? startTimestamp = BeginBroadcastRecording();
                int invokeCount = _intEventBus.Broadcast(eventId, args, _onHandlerError);
                RecordBroadcast(eventName, invokeCount, startTimestamp);
#else
                _intEventBus.Broadcast(eventId, args, _onHandlerError);
#endif
                InvokeAfterMiddleware(eventName, subscriberCount);
            }
            finally
            {
                EndBroadcast(_intBroadcastDepth, eventId);
            }
        }

        private void RegisterDefaultMiddlewares()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            AddMiddleware(new EventLogMiddleware());
            AddMiddleware(new ZeroSubscriberWarnMiddleware());
#endif
        }

        private void FlushDeferredBroadcasts()
        {
            int safetyCount = _deferredBroadcasts.Count;
            while (_deferredBroadcasts.Count > 0 && safetyCount-- > 0)
            {
                Action action = _deferredBroadcasts.Dequeue();
                action?.Invoke();
            }
        }

        private bool BeginBroadcast<TKey>(Dictionary<TKey, int> depthByEvent, TKey key, string eventName)
        {
            depthByEvent.TryGetValue(key, out int depth);
            if (depth >= MaxBroadcastDepth)
            {
                GameLogger.LogError($"BroadcastEvent recursion detected. Event={eventName}, Depth={depth}");
                return false;
            }

            depthByEvent[key] = depth + 1;
            return true;
        }

        private void EndBroadcast<TKey>(Dictionary<TKey, int> depthByEvent, TKey key)
        {
            if (!depthByEvent.TryGetValue(key, out int depth))
                return;

            depth--;
            if (depth <= 0)
                depthByEvent.Remove(key);
            else
                depthByEvent[key] = depth;
        }

        private void InvokeBeforeMiddleware(string eventName, int subscriberCount)
        {
            var context = new EventContext(eventName, subscriberCount);

            for (int i = 0; i < _middlewares.Count; i++)
                _middlewares[i].OnBeforeBroadcast(in context);
        }

        private void InvokeAfterMiddleware(string eventName, int subscriberCount)
        {
            var context = new EventContext(eventName, subscriberCount);

            for (int i = 0; i < _middlewares.Count; i++)
                _middlewares[i].OnAfterBroadcast(in context);
        }

        private string GetIntEventName(int eventId)
        {
            if (_intEventNames.TryGetValue(eventId, out string eventName))
                return eventName;

            eventName = eventId.ToString();
            _intEventNames[eventId] = eventName;
            return eventName;
        }

        private static void OnHandlerError(EventListenerEntry entry, Exception exception)
        {
            string handlerName = entry.Handler?.Method.Name ?? "Unknown";
            GameLogger.LogError($"BroadcastEvent handler error. Handler={handlerName}, Error={exception}");
        }
    }
}
