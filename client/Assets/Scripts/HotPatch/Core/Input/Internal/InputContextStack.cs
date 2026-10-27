using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class InputContextStack
    {
        private readonly struct ContextEntry
        {
            public InputContextId ContextId { get; }
            public int Priority { get; }

            public ContextEntry(InputContextId contextId, int priority)
            {
                ContextId = contextId;
                Priority = priority;
            }
        }

        private readonly InputActionRegistry _registry;
        private readonly List<ContextEntry> _stack = new List<ContextEntry>();

        public InputContextStack(InputActionRegistry registry)
        {
            _registry = registry;
        }

        public InputContextId TopContext
        {
            get
            {
                if (_stack.Count == 0)
                    return InputContextId.None;

                return _stack[_stack.Count - 1].ContextId;
            }
        }

        public IReadOnlyList<InputContextId> GetSnapshot()
        {
            var snapshot = new InputContextId[_stack.Count];
            for (int i = 0; i < _stack.Count; i++)
                snapshot[i] = _stack[i].ContextId;

            return snapshot;
        }

        public bool Push(InputContextId contextId, int priority)
        {
            if (contextId == InputContextId.None)
            {
                GameLogger.LogError("InputContextStack.Push failed, context is None.");
                return false;
            }

            for (int i = 0; i < _stack.Count; i++)
            {
                if (_stack[i].ContextId != contextId)
                    continue;

                _stack[i] = new ContextEntry(contextId, priority);
                return false;
            }

            _stack.Add(new ContextEntry(contextId, priority));
            _registry.EnableMap(contextId);
            return true;
        }

        public bool Pop(InputContextId contextId)
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i].ContextId != contextId)
                    continue;

                _stack.RemoveAt(i);
                _registry.DisableMap(contextId);
                return true;
            }

            GameLogger.LogWarning($"InputContextStack.Pop ignored, context not found. Context={contextId}");
            return false;
        }

        public bool ReplaceTop(InputContextId contextId)
        {
            if (_stack.Count == 0)
                return Push(contextId, 0);

            InputContextId previous = _stack[_stack.Count - 1].ContextId;
            if (previous == contextId)
                return false;

            _registry.DisableMap(previous);
            _stack[_stack.Count - 1] = new ContextEntry(contextId, _stack[_stack.Count - 1].Priority);
            _registry.EnableMap(contextId);
            return true;
        }

        public void Clear()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
                _registry.DisableMap(_stack[i].ContextId);

            _stack.Clear();
        }
    }
}
