using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core.Internal
{
    internal sealed class InputActionStateTracker
    {
        private readonly struct ActionRuntimeState
        {
            public bool IsPressed { get; }
            public bool WasPressedThisFrame { get; }
            public bool WasReleasedThisFrame { get; }
            public float HoldDuration { get; }
            public Vector2 Vector2Value { get; }
            public float ScalarValue { get; }

            public ActionRuntimeState(bool isPressed, bool wasPressedThisFrame, bool wasReleasedThisFrame, float holdDuration,
                Vector2 vector2Value, float scalarValue)
            {
                IsPressed = isPressed;
                WasPressedThisFrame = wasPressedThisFrame;
                WasReleasedThisFrame = wasReleasedThisFrame;
                HoldDuration = holdDuration;
                Vector2Value = vector2Value;
                ScalarValue = scalarValue;
            }
        }

        private readonly Dictionary<InputActionId, ActionRuntimeState> _states = new Dictionary<InputActionId, ActionRuntimeState>();
        private readonly HashSet<InputActionId> _consumedActions = new HashSet<InputActionId>();
        private readonly Dictionary<InputActionId, double> _pressStartTimes = new Dictionary<InputActionId, double>();

        public void Update(InputActionRegistry registry, InputBlockerRegistry blockers, bool canPollInput)
        {
            _consumedActions.Clear();
            _states.Clear();

            if (registry == null || !canPollInput)
            {
                _pressStartTimes.Clear();
                return;
            }

            double currentTime = Time.timeAsDouble;
            IReadOnlyList<InputActionId> actionIds = registry.EnabledActionIds;
            for (int i = 0; i < actionIds.Count; i++)
            {
                InputActionId actionId = actionIds[i];
                if (blockers != null && blockers.IsBlocked(actionId))
                    continue;

                if (!registry.TryGetAction(actionId, out InputAction action) || action == null)
                    continue;

                bool isPressed = action.IsPressed();
                bool wasPressedThisFrame = action.WasPressedThisFrame();
                bool wasReleasedThisFrame = action.WasReleasedThisFrame();

                if (wasPressedThisFrame)
                    _pressStartTimes[actionId] = currentTime;

                if (wasReleasedThisFrame)
                    _pressStartTimes.Remove(actionId);

                float holdDuration = 0f;
                if (isPressed && _pressStartTimes.TryGetValue(actionId, out double pressStartTime))
                    holdDuration = (float)(currentTime - pressStartTime);

                InputActionValueReader.ReadActionValues(action, out Vector2 vector2Value, out float scalarValue);
                _states[actionId] = new ActionRuntimeState(isPressed, wasPressedThisFrame, wasReleasedThisFrame, holdDuration,
                    vector2Value, scalarValue);
            }
        }

        public void Consume(InputActionId actionId)
        {
            if (!TryGetRuntimeState(actionId, out ActionRuntimeState state))
                return;

            _consumedActions.Add(actionId);
            _states[actionId] = new ActionRuntimeState(state.IsPressed, false, state.WasReleasedThisFrame, state.HoldDuration,
                state.Vector2Value, state.ScalarValue);
        }

        public void ResetAll()
        {
            _states.Clear();
            _consumedActions.Clear();
            _pressStartTimes.Clear();
        }

        public bool IsPressed(InputActionId actionId)
        {
            return TryGetRuntimeState(actionId, out ActionRuntimeState state) && state.IsPressed;
        }

        public bool WasPressedThisFrame(InputActionId actionId)
        {
            if (_consumedActions.Contains(actionId))
                return false;

            return TryGetRuntimeState(actionId, out ActionRuntimeState state) && state.WasPressedThisFrame;
        }

        public bool WasReleasedThisFrame(InputActionId actionId)
        {
            return TryGetRuntimeState(actionId, out ActionRuntimeState state) && state.WasReleasedThisFrame;
        }

        public float GetHoldDuration(InputActionId actionId)
        {
            if (!TryGetRuntimeState(actionId, out ActionRuntimeState state))
                return 0f;

            return state.HoldDuration;
        }

        public Vector2 GetVector2(InputActionId actionId)
        {
            if (!TryGetRuntimeState(actionId, out ActionRuntimeState state))
                return Vector2.zero;

            return state.Vector2Value;
        }

        public float GetScalar(InputActionId actionId)
        {
            if (!TryGetRuntimeState(actionId, out ActionRuntimeState state))
                return 0f;

            return state.ScalarValue;
        }

        private bool TryGetRuntimeState(InputActionId actionId, out ActionRuntimeState state)
        {
            return _states.TryGetValue(actionId, out state);
        }
    }
}
