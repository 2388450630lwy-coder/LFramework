using UnityEngine;
using UnityEngine.InputSystem;

namespace Debugger
{
    public class InputSummaryInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Input Summary Information</b>");
            GUILayout.BeginVertical("box");
            {
                DrawItem("Device Orientation", Screen.orientation.ToString());
                DrawItem("Mouse Present", (Mouse.current != null).ToString());
                DrawItem("Mouse Position", ReadMousePosition());
                DrawItem("Mouse Scroll Delta", ReadMouseScrollDelta());
                DrawItem("Any Key", ReadAnyKeyPressed());
                DrawItem("Any Key Down", ReadAnyKeyDown());
                DrawItem("Keyboard Present", (Keyboard.current != null).ToString());
                DrawItem("Gamepad Present", (Gamepad.current != null).ToString());
                DrawItem("Touchscreen Present", (Touchscreen.current != null).ToString());
            }
            GUILayout.EndVertical();
        }

        private static string ReadMousePosition()
        {
            if (Mouse.current == null)
                return Vector2.zero.ToString();

            return Mouse.current.position.ReadValue().ToString();
        }

        private static string ReadMouseScrollDelta()
        {
            if (Mouse.current == null)
                return Vector2.zero.ToString();

            return Mouse.current.scroll.ReadValue().ToString();
        }

        private static string ReadAnyKeyPressed()
        {
            if (Keyboard.current == null)
                return false.ToString();

            return Keyboard.current.anyKey.isPressed.ToString();
        }

        private static string ReadAnyKeyDown()
        {
            if (Keyboard.current == null)
                return false.ToString();

            return Keyboard.current.anyKey.wasPressedThisFrame.ToString();
        }
    }
}
