using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Debugger
{
    public class InputTouchInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Input Touch Information</b>");
            GUILayout.BeginVertical("box");
            {
                Touchscreen touchscreen = Touchscreen.current;
                DrawItem("Touchscreen Present", (touchscreen != null).ToString());
                DrawItem("Touch Count", ReadTouchCount(touchscreen));
                DrawItem("Touches", ReadTouches(touchscreen));
            }
            GUILayout.EndVertical();
        }

        private static string ReadTouchCount(Touchscreen touchscreen)
        {
            if (touchscreen == null)
                return 0.ToString();

            return touchscreen.touches.Count.ToString();
        }

        private static string ReadTouches(Touchscreen touchscreen)
        {
            if (touchscreen == null || touchscreen.touches.Count == 0)
                return string.Empty;

            var builder = new StringBuilder();
            for (int i = 0; i < touchscreen.touches.Count; i++)
            {
                TouchControl touch = touchscreen.touches[i];
                if (i > 0)
                    builder.Append("; ");

                builder.Append(ReadTouch(touch));
            }

            return builder.ToString();
        }

        private static string ReadTouch(TouchControl touch)
        {
            if (touch == null)
                return string.Empty;

            Vector2 position = touch.position.ReadValue();
            Vector2 delta = touch.delta.ReadValue();
            float pressure = touch.pressure.ReadValue();
            UnityEngine.InputSystem.TouchPhase phase = touch.phase.ReadValue();
            return $"{position}, {delta}, {pressure}, {phase}";
        }
    }
}
