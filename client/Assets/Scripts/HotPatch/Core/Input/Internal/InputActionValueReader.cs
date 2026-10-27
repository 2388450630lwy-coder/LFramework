using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core.Internal
{
    internal static class InputActionValueReader
    {
        public static void ReadActionValues(InputAction action, out Vector2 vector2Value, out float scalarValue)
        {
            vector2Value = Vector2.zero;
            scalarValue = 0f;

            if (action == null)
                return;

            if (IsVector2Action(action))
            {
                vector2Value = action.ReadValue<Vector2>();
                return;
            }

            scalarValue = action.ReadValue<float>();
        }

        public static void ReadContextValues(InputAction.CallbackContext context, out Vector2 vector2Value, out float scalarValue)
        {
            vector2Value = Vector2.zero;
            scalarValue = 0f;

            if (context.action == null)
                return;

            if (IsVector2Action(context.action))
            {
                vector2Value = context.ReadValue<Vector2>();
                return;
            }

            scalarValue = context.ReadValue<float>();
        }

        private static bool IsVector2Action(InputAction action)
        {
            return string.Equals(action.expectedControlType, "Vector2", StringComparison.OrdinalIgnoreCase);
        }
    }
}
