using UnityEngine;

namespace Game.Core
{
    public readonly struct InputActionTriggeredEvent
    {
        public InputActionId ActionId { get; }
        public InputPhase Phase { get; }
        public Vector2 Vector2Value { get; }
        public float ScalarValue { get; }
        public InputDeviceType ActiveDevice { get; }
        public ControlSchemeId ActiveScheme { get; }

        public InputActionTriggeredEvent(InputActionId actionId, InputPhase phase, Vector2 vector2Value, float scalarValue,
            InputDeviceType activeDevice, ControlSchemeId activeScheme)
        {
            ActionId = actionId;
            Phase = phase;
            Vector2Value = vector2Value;
            ScalarValue = scalarValue;
            ActiveDevice = activeDevice;
            ActiveScheme = activeScheme;
        }
    }
}
