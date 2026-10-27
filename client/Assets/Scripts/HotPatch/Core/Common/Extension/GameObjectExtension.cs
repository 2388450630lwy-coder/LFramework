using UnityEngine;

namespace Game.Core
{
    public static class GameObjectExtension
    {
        public static bool IsActiveSelf(this GameObject go)
        {
            return go != null && go.activeSelf;
        }

        public static void SetSelfActive(this GameObject go, bool value)
        {
            if (go == null)
                return;

            go.SetActive(value);
        }

        public static void SetActiveByScale(this GameObject go, bool isShow, float ratio = 1f)
        {
            if (go == null)
                return;

            go.transform.localScale = isShow ? Vector3.one * ratio : Vector3.zero;
        }

        public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            if (go == null)
                return null;

            T component = go.GetComponent<T>();
            if (component != null)
                return component;

            return go.AddComponent<T>();
        }

        public static T FindComponent<T>(this GameObject go, string path) where T : Component
        {
            if (go == null)
                return null;

            return go.transform.FindComponent<T>(path);
        }

        public static bool TryFindComponent<T>(this GameObject go, string path, out T component) where T : Component
        {
            component = go.FindComponent<T>(path);
            return component != null;
        }

        public static GameObject FindGameObject(this GameObject go, string path)
        {
            if (go == null)
                return null;

            return go.transform.FindGameObject(path);
        }

        public static bool TryFindGameObject(this GameObject go, string path, out GameObject child)
        {
            child = go.FindGameObject(path);
            return child != null;
        }
    }
}
