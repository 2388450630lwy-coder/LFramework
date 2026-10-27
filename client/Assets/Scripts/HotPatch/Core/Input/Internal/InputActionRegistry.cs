using System.Collections.Generic;
using Game.Logger;
using UnityEngine.InputSystem;

namespace Game.Core.Internal
{
    internal sealed class InputActionRegistry
    {
        private InputActionAsset _asset;
        private readonly Dictionary<InputActionId, InputAction> _actions = new Dictionary<InputActionId, InputAction>();
        private readonly Dictionary<InputContextId, InputActionMap> _maps = new Dictionary<InputContextId, InputActionMap>();
        private readonly List<InputActionId> _enabledActionIds = new List<InputActionId>();

        public InputActionAsset Asset
        {
            get { return _asset; }
        }

        public IReadOnlyList<InputActionId> EnabledActionIds
        {
            get { return _enabledActionIds; }
        }

        public void Initialize(InputActionAsset asset)
        {
            _asset = asset;
            _actions.Clear();
            _maps.Clear();
            _enabledActionIds.Clear();

            if (_asset == null)
                return;

            IReadOnlyList<InputActionCatalogEntry> entries = InputActionCatalog.AllEntries;
            for (int i = 0; i < entries.Count; i++)
            {
                InputActionCatalogEntry entry = entries[i];
                InputActionMap map = _asset.FindActionMap(entry.MapName, throwIfNotFound: false);
                if (map == null)
                {
                    GameLogger.LogError($"InputActionRegistry.Initialize failed, map not found. Map={entry.MapName}");
                    continue;
                }

                if (!_maps.ContainsKey(entry.Context))
                    _maps.Add(entry.Context, map);

                InputAction action = map.FindAction(entry.ActionName, throwIfNotFound: false);
                if (action == null)
                {
                    GameLogger.LogError($"InputActionRegistry.Initialize failed, action not found. Map={entry.MapName}, Action={entry.ActionName}");
                    continue;
                }

                if (_actions.ContainsKey(entry.ActionId))
                {
                    GameLogger.LogError($"InputActionRegistry.Initialize failed, duplicate action id. ActionId={entry.ActionId}");
                    continue;
                }

                _actions.Add(entry.ActionId, action);
            }
        }

        public bool TryGetAction(InputActionId actionId, out InputAction action)
        {
            return _actions.TryGetValue(actionId, out action);
        }

        public bool TryGetMap(InputContextId contextId, out InputActionMap map)
        {
            return _maps.TryGetValue(contextId, out map);
        }

        public void EnableMap(InputContextId contextId)
        {
            if (!TryGetMap(contextId, out InputActionMap map))
                return;

            map.Enable();
            RefreshEnabledActionIds();
        }

        public void DisableMap(InputContextId contextId)
        {
            if (!TryGetMap(contextId, out InputActionMap map))
                return;

            map.Disable();
            RefreshEnabledActionIds();
        }

        public bool IsMapEnabled(InputContextId contextId)
        {
            if (!TryGetMap(contextId, out InputActionMap map))
                return false;

            return map.enabled;
        }

        public void Dispose()
        {
            _enabledActionIds.Clear();
            _actions.Clear();
            _maps.Clear();

            if (_asset == null)
                return;

            _asset.Disable();
            _asset = null;
        }

        private void RefreshEnabledActionIds()
        {
            _enabledActionIds.Clear();

            foreach (KeyValuePair<InputActionId, InputAction> pair in _actions)
            {
                InputAction action = pair.Value;
                if (action != null && action.enabled)
                    _enabledActionIds.Add(pair.Key);
            }
        }
    }
}
