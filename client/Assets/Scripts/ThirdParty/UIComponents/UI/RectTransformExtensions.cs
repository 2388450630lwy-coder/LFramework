using UnityEngine;

namespace UIComponents
{
    public static class RectTransformExtensions
    {
        public static float Width(this RectTransform rectTransform)
        {
            return rectTransform.rect.width;
        }

        public static float Height(this RectTransform rectTransform)
        {
            return rectTransform.rect.height;
        }
    }
}
