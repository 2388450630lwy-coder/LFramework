using UnityEngine;

namespace Game.Core
{
    public static class ComponentExtension
    {
        public static void SetActive(this Component component, bool value)
        {
            if (component == null)
                return;

            component.gameObject.SetActive(value);
        }

        public static bool IsActiveSelf(this Component component)
        {
            return component != null && component.gameObject.activeSelf;
        }

        public static T GetOrAddComponent<T>(this Component component) where T : Component
        {
            if (component == null)
                return null;

            return component.gameObject.GetOrAddComponent<T>();
        }
    }
}
