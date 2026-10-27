using UnityEngine;

namespace Game.Core
{
    public static class TransformExtension
    {
        public static void SetActiveByScale(this Transform trans, bool isShow, float ratio = 1f)
        {
            if (trans == null)
                return;

            trans.localScale = isShow ? Vector3.one * ratio : Vector3.zero;
        }

        public static void SetSelfActive(this Transform trans, bool value)
        {
            if (trans == null || trans.gameObject == null)
                return;

            trans.gameObject.SetActive(value);
        }

        public static bool IsActiveSelf(this Transform trans)
        {
            return trans != null && trans.gameObject != null && trans.gameObject.activeSelf;
        }

        public static void ResetLocal(this Transform trans)
        {
            if (trans == null)
                return;

            trans.localPosition = Vector3.zero;
            trans.localRotation = Quaternion.identity;
            trans.localScale = Vector3.one;
        }

        public static T GetOrAddComponent<T>(this Transform trans) where T : Component
        {
            if (trans == null)
                return null;

            return trans.gameObject.GetOrAddComponent<T>();
        }

        public static T FindComponent<T>(this Transform trans, string path) where T : Component
        {
            if (trans == null || string.IsNullOrEmpty(path))
                return null;

            Transform child = trans.Find(path);
            if (child == null)
                return null;

            return child.GetComponent<T>();
        }

        public static bool TryFindComponent<T>(this Transform trans, string path, out T component) where T : Component
        {
            component = trans.FindComponent<T>(path);
            return component != null;
        }

        public static GameObject FindGameObject(this Transform trans, string path)
        {
            if (trans == null || string.IsNullOrEmpty(path))
                return null;

            Transform child = trans.Find(path);
            return child != null ? child.gameObject : null;
        }

        public static bool TryFindGameObject(this Transform trans, string path, out GameObject child)
        {
            child = trans.FindGameObject(path);
            return child != null;
        }

        public static void DestroyChildrenExcept(this Transform trans, Transform except)
        {
            if (trans == null)
            {
                return;
            }

            foreach (Transform child in trans)
            {
                if (child != except)
                {
                    Object.Destroy(child.gameObject);
                }
            }
        }
    }
}
