using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Core.Internal
{
    internal static class InputTextFocusDetector
    {
        public static bool IsTextInputFocused()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
                return false;

            return eventSystem.currentSelectedGameObject.GetComponent(InputBindingNames.TextInputComponentName) != null;
        }
    }
}
