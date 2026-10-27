using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI.Component
{
    /// <summary>
    /// 根据 Sprite 原始尺寸适配 Image：仅缩小不放大，保持宽高比。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class ImageFitterSprite : MonoBehaviour
    {
        [Tooltip("目标 Image，为空时从当前 GameObject 获取")]
        public Image image;

        [Tooltip("启用后：宽度大于设置值则缩放到设置宽度，否则保持图片原始宽度")]
        public bool enableFitWidth;

        [Tooltip("宽度适配上限（UI 单位）")]
        public float maxFitWidth;

        [Tooltip("启用后：高度大于设置值则缩放到设置高度，否则保持图片原始高度")]
        public bool enableFitHeight;

        [Tooltip("高度适配上限（UI 单位）")]
        public float maxFitHeight;

        private void Awake()
        {
            image = GetComponent<Image>();
            Refresh();
        }

        public void SetSprite(Sprite sprite)
        {
            if (sprite == null)
            {
                image.sprite = null;
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            image.sprite = sprite;
            Refresh();
        }

        public void Refresh()
        {
            if (image == null || image.sprite == null)
                return;

            if (!TryGetFitSize(image.sprite, out float width, out float height))
                return;

            image.type = Image.Type.Simple;
            image.preserveAspect = true;

            RectTransform rectTransform = image.rectTransform;
            rectTransform.sizeDelta = new Vector2(width, height);

            if (TryGetComponent(out LayoutElement layoutElement))
            {
                layoutElement.preferredWidth = width;
                layoutElement.preferredHeight = height;
            }

            if (rectTransform.parent is RectTransform layoutRoot)
                LayoutRebuilder.MarkLayoutForRebuild(layoutRoot);
        }

        private bool TryGetFitSize(Sprite sprite, out float width, out float height)
        {
            width = 0f;
            height = 0f;

            float nativeWidth = sprite.rect.width;
            float nativeHeight = sprite.rect.height;
            if (nativeWidth <= 0f || nativeHeight <= 0f)
                return false;

            float scale = 1f;
            if (enableFitWidth && maxFitWidth > 0f && nativeWidth > maxFitWidth)
                scale = Mathf.Min(scale, maxFitWidth / nativeWidth);

            if (enableFitHeight && maxFitHeight > 0f && nativeHeight > maxFitHeight)
                scale = Mathf.Min(scale, maxFitHeight / nativeHeight);

            width = nativeWidth * scale;
            height = nativeHeight * scale;
            return true;
        }
    }
}
