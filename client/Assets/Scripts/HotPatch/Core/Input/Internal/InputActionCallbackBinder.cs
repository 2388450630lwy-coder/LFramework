using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Game.Core.Internal
{
    internal sealed class InputActionCallbackBinder
    {
        private readonly InputActionRegistry _registry;
        private readonly Action<InputActionId, InputPhase, InputAction.CallbackContext> _dispatch;
        private readonly Dictionary<InputActionId, BindingEntry> _bindings = new Dictionary<InputActionId, BindingEntry>();

        public InputActionCallbackBinder(InputActionRegistry registry, Action<InputActionId, InputPhase, InputAction.CallbackContext> dispatch)
        {
            _registry = registry;
            _dispatch = dispatch;
        }

        public void BindAll()
        {
            IReadOnlyList<InputActionCatalogEntry> entries = InputActionCatalog.AllEntries;
            for (int i = 0; i < entries.Count; i++)
            {
                InputActionId actionId = entries[i].ActionId;
                if (_bindings.ContainsKey(actionId))
                    continue;

                if (!_registry.TryGetAction(actionId, out InputAction action) || action == null)
                    continue;

                BindingEntry entry = CreateBinding(actionId);
                action.started += entry.Started;
                action.performed += entry.Performed;
                action.canceled += entry.Canceled;
                _bindings.Add(actionId, entry);
            }
        }

        public void UnbindAll()
        {
            foreach (KeyValuePair<InputActionId, BindingEntry> pair in _bindings)
            {
                if (!_registry.TryGetAction(pair.Key, out InputAction action) || action == null)
                    continue;

                action.started -= pair.Value.Started;
                action.performed -= pair.Value.Performed;
                action.canceled -= pair.Value.Canceled;
            }

            _bindings.Clear();
        }

        private BindingEntry CreateBinding(InputActionId actionId)
        {
            return new BindingEntry(
                context => _dispatch(actionId, InputPhase.Started, context),
                context => _dispatch(actionId, InputPhase.Performed, context),
                context => _dispatch(actionId, InputPhase.Canceled, context));
        }

        private sealed class BindingEntry
        {
            public Action<InputAction.CallbackContext> Started { get; }
            public Action<InputAction.CallbackContext> Performed { get; }
            public Action<InputAction.CallbackContext> Canceled { get; }

            public BindingEntry(
                Action<InputAction.CallbackContext> started,
                Action<InputAction.CallbackContext> performed,
                Action<InputAction.CallbackContext> canceled)
            {
                Started = started;
                Performed = performed;
                Canceled = canceled;
            }
        }
    }
}
