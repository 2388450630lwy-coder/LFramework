using System;
using System.Collections.Generic;
using System.Diagnostics;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public sealed class EventManager : GameSingleObject<EventManager>
    {
        private const int MaxBroadcastDepth = 8;
        private const int MaxDeferredBroadcastCount = 256;

        private TypedEventBus _typedBus;
        private IntEventBus _intBus;
        private readonly EventDebugRecorder _debugRecorder = new();
        private readonly List<IEventMiddleware> _middlewares = new();
        private readonly Queue<Action> _deferredBroadcasts = new();
        private readonly List<EventListenerEntry> _onceEntries = new();
        private readonly Dictionary<object, int> _broadcastDepthMap = new();

        protected override void OnInit()
        {
            _typedBus = new TypedEventBus(_debugRecorder);
            _intBus = new IntEventBus(_debugRecorder);
            RegisterDefaultMiddlewares();
        }

        protected override void OnUpdate()
        {
            FlushDeferredBroadcasts();
        }

        protected override void OnRelease()
        {
            _deferredBroadcasts.Clear();
            _onceEntries.Clear();
            _broadcastDepthMap.Clear();
            _middlewares.Clear();

            _typedBus?.Clear();
            _intBus?.Clear();
            _debugRecorder.Clear();

            _typedBus = null;
            _intBus = null;
        }

        public IReadOnlyList<EventSubscriptionInfo> GetSubscriptionSnapshot()
        {
            return _debugRecorder.Subscriptions;
        }

        public IReadOnlyList<EventBroadcastRecord> GetBroadcastHistory()
        {
            return _debugRecorder.BroadcastHistory;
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
            _typedBus.Register(handler, null, priority, false);
        }

        public void RegisterEvent<TEvent>(object owner, Action<TEvent> handler, int priority = 0)
        {
            _typedBus.Register(handler, owner, priority, false);
        }

        public void RegisterEventOnce<TEvent>(Action<TEvent> handler, int priority = 0)
        {
            _typedBus.Register(handler, null, priority, true);
        }

        #endregion

        #region UnregisterEvent - Typed

        public void UnregisterEvent<TEvent>(Action<TEvent> handler)
        {
            _typedBus.Unregister(handler);
        }

        public void UnregisterEvent(object owner)
        {
            _typedBus.UnregisterOwner(owner);
            _intBus.UnregisterOwner(owner);
        }

        public bool HasEventListener<TEvent>(object owner)
        {
            return _typedBus.HasOwnerSubscription<TEvent>(owner);
        }

        #endregion

        #region BroadcastEvent - Typed

        public void BroadcastEvent<TEvent>(TEvent eventData)
        {
            string eventName = typeof(TEvent).Name;
            int subscriberCount = _typedBus.GetSubscriberCount<TEvent>();

            if (!BeginBroadcast(eventName, subscriberCount))
                return;

            var stopwatch = Stopwatch.StartNew();

            try
            {
                InvokeBeforeMiddleware(eventName, subscriberCount);
                int invokeCount = _typedBus.Broadcast(eventData, OnHandlerError, _onceEntries);
                _typedBus.RemoveOnceEntries<TEvent>(_onceEntries);
                _debugRecorder.RecordBroadcast(eventName, invokeCount, stopwatch.Elapsed.TotalMilliseconds);
                InvokeAfterMiddleware(eventName, subscriberCount);
            }
            finally
            {
                EndBroadcast(eventName);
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
            _intBus.Register((int)eventId, handler, null, priority, false);
        }

        public void RegisterEvent(GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intBus.Register((int)eventId, handler, null, priority, false);
        }

        public void RegisterEvent(object owner, GameEventId eventId, Action handler, int priority = 0)
        {
            _intBus.Register((int)eventId, handler, owner, priority, false);
        }

        public void RegisterEvent(object owner, GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intBus.Register((int)eventId, handler, owner, priority, false);
        }

        public void RegisterEventOnce(GameEventId eventId, Action handler, int priority = 0)
        {
            _intBus.Register((int)eventId, handler, null, priority, true);
        }

        public void RegisterEventOnce(GameEventId eventId, Action<GameEventArgs> handler, int priority = 0)
        {
            _intBus.Register((int)eventId, handler, null, priority, true);
        }

        #endregion

        #region UnregisterEvent - Int

        public void UnregisterEvent(GameEventId eventId, Action handler)
        {
            _intBus.Unregister((int)eventId, handler);
        }

        public void UnregisterEvent(GameEventId eventId, Action<GameEventArgs> handler)
        {
            _intBus.Unregister((int)eventId, handler);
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
            string eventName = eventId.ToString();
            int subscriberCount = _intBus.GetSubscriberCount(eventId);

            if (!BeginBroadcast(eventName, subscriberCount))
                return;

            var stopwatch = Stopwatch.StartNew();

            try
            {
                InvokeBeforeMiddleware(eventName, subscriberCount);
                int invokeCount = _intBus.Broadcast(eventId, args, OnHandlerError, _onceEntries);
                _intBus.RemoveOnceEntries(eventId, _onceEntries);
                _debugRecorder.RecordBroadcast(eventName, invokeCount, stopwatch.Elapsed.TotalMilliseconds);
                InvokeAfterMiddleware(eventName, subscriberCount);
            }
            finally
            {
                EndBroadcast(eventName);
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

        private bool BeginBroadcast(string eventName, int subscriberCount)
        {
            if (!_broadcastDepthMap.TryGetValue(eventName, out int depth))
                depth = 0;

            if (depth >= MaxBroadcastDepth)
            {
                GameLogger.LogError($"BroadcastEvent recursion detected. Event={eventName}, Depth={depth}");
                return false;
            }

            _broadcastDepthMap[eventName] = depth + 1;
            return true;
        }

        private void EndBroadcast(string eventName)
        {
            if (!_broadcastDepthMap.TryGetValue(eventName, out int depth))
                return;

            depth--;
            if (depth <= 0)
                _broadcastDepthMap.Remove(eventName);
            else
                _broadcastDepthMap[eventName] = depth;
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

        private void OnHandlerError(EventListenerEntry entry, Exception exception)
        {
            string handlerName = entry.Handler?.Method.Name ?? "Unknown";
            GameLogger.LogError($"BroadcastEvent handler error. Handler={handlerName}, Error={exception}");
        }
    }
}
