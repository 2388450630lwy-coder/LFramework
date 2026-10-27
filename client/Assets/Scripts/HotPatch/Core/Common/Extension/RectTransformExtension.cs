using UnityEngine;

namespace Game.Core
{
    public static class RectTransformExtension
    {
        public static void SetLeft(this RectTransform rt, float left)
        {
            if (rt == null)
                return;

            rt.offsetMin = new Vector2(left, rt.offsetMin.y);
        }

        public static void SetRight(this RectTransform rt, float right)
        {
            if (rt == null)
                return;

            rt.offsetMax = new Vector2(-right, rt.offsetMax.y);
        }

        public static void SetBottom(this RectTransform rt, float bottom)
        {
            if (rt == null)
                return;

            rt.offsetMin = new Vector2(rt.offsetMin.x, bottom);
        }

        public static void SetTop(this RectTransform rt, float top)
        {
            if (rt == null)
                return;

            rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
        }

        public static void SetHorizontal(this RectTransform rt, float horizontal)
        {
            if (rt == null)
                return;

            rt.SetLeft(horizontal);
            rt.SetRight(horizontal);
        }

        public static void SetVertical(this RectTransform rt, float vertical)
        {
            if (rt == null)
                return;

            rt.SetBottom(vertical);
            rt.SetTop(vertical);
        }

        public static float Width(this RectTransform rt)
        {
            return rt != null ? rt.rect.width : 0f;
        }

        public static float Height(this RectTransform rt)
        {
            return rt != null ? rt.rect.height : 0f;
        }
    }
}
