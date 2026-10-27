using System;
using System.Collections.Generic;

namespace Game.Core.Internal
{
    internal sealed class InputActionHandlerRegistry
    {
        private readonly struct HandlerEntry
        {
            public object Owner { get; }
            public InputActionId ActionId { get; }
            public Action<InputActionTriggeredEvent> Handler { get; }
            public int Priority { get; }

            public HandlerEntry(object owner, InputActionId actionId, Action<InputActionTriggeredEvent> handler, int priority)
            {
                Owner = owner;
                ActionId = actionId;
                Handler = handler;
                Priority = priority;
            }
        }

        private readonly List<HandlerEntry> _handlers = new List<HandlerEntry>();

        public void Register(object owner, InputActionId actionId, Action<InputActionTriggeredEvent> handler, int priority)
        {
            if (owner == null || handler == null || actionId == InputActionId.None)
                return;

            _handlers.Add(new HandlerEntry(owner, actionId, handler, priority));
            _handlers.Sort(CompareHandlerPriority);
        }

        public void UnregisterOwner(object owner)
        {
            if (owner == null)
                return;

            for (int i = _handlers.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_handlers[i].Owner, owner))
                    _handlers.RemoveAt(i);
            }
        }

        public void Dispatch(InputActionTriggeredEvent eventData)
        {
            for (int i = 0; i < _handlers.Count; i++)
            {
                HandlerEntry entry = _handlers[i];
                if (entry.ActionId != eventData.ActionId || entry.Handler == null)
                    continue;

                entry.Handler.Invoke(eventData);
            }
        }

        public void Clear()
        {
            _handlers.Clear();
        }

        private static int CompareHandlerPriority(HandlerEntry left, HandlerEntry right)
        {
            return right.Priority.CompareTo(left.Priority);
        }
    }
}
