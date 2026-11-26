using System.Collections.Generic;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.UI.Component;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.Core
{
    public static class UIComponentExtension
    {
        #region TMP_Text / Text

        public static void SetRichText(this TMP_Text tmpText, bool richText)
        {
            if (tmpText == null)
                return;

            tmpText.richText = richText;
        }

        public static void SetColor(this TMP_Text tmpText, Color color)
        {
            if (tmpText == null)
                return;

            tmpText.color = color;
        }

        public static void SetText(this Text uiText, string text)
        {
            if (uiText == null)
                return;

            uiText.text = text ?? string.Empty;
        }

        public static void SetColor(this Text uiText, Color color)
        {
            if (uiText == null)
                return;

            uiText.color = color;
        }

        #endregion

        #region InputField

        public static void SetText(this TMP_InputField inputField, string text, bool sendCallback = false)
        {
            if (inputField == null)
                return;

            if (sendCallback)
                inputField.text = text ?? string.Empty;
            else
                inputField.SetTextWithoutNotify(text ?? string.Empty);
        }

        public static void SetText(this InputField inputField, string text, bool sendCallback = false)
        {
            if (inputField == null)
                return;

            if (sendCallback)
                inputField.text = text ?? string.Empty;
            else
                inputField.SetTextWithoutNotify(text ?? string.Empty);
        }

        #endregion

        #region Graphic / Image / RawImage

        public static void SetColor(this Graphic graphic, Color color)
        {
            if (graphic == null)
                return;

            graphic.color = color;
        }

        public static void SetAlpha(this Graphic graphic, float alpha)
        {
            if (graphic == null)
                return;

            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        public static void SetRaycastTarget(this Graphic graphic, bool raycastTarget)
        {
            if (graphic == null)
                return;

            graphic.raycastTarget = raycastTarget;
        }

        public static void SetSprite(this Image image, Sprite sprite)
        {
            if (image == null)
                return;

            image.sprite = sprite;
        }

        public static void ApplySprite(this ImageFitterSprite fitter, Sprite sprite)
        {
            if (fitter == null)
                return;

            fitter.SetSprite(sprite);
        }

        public static void SetFillAmount(this Image image, float fillAmount)
        {
            if (image == null)
                return;

            image.fillAmount = Mathf.Clamp01(fillAmount);
        }

        public static void SetTexture(this RawImage rawImage, Texture texture)
        {
            if (rawImage == null)
                return;

            rawImage.texture = texture;
        }

        public static void SetUvRect(this RawImage rawImage, Rect uvRect)
        {
            if (rawImage == null)
                return;

            rawImage.uvRect = uvRect;
        }

        #endregion

        #region Selectable / Button

        public static void SetInteractable(this Selectable selectable, bool interactable)
        {
            if (selectable == null)
                return;

            selectable.interactable = interactable;
        }

        public static void SetClick(this Button button, UnityAction onClick)
        {
            if (button == null)
                return;

            if (onClick != null)
                button.onClick.AddListener(onClick);
        }

        public static void RemoveClick(this Button button, UnityAction onClick)
        {
            if (button == null)
                return;

            button.onClick.RemoveListener(onClick);
        }

        #endregion

        #region Toggle

        public static void SetIsOn(this Toggle toggle, bool isOn, bool sendCallback = false)
        {
            if (toggle == null)
                return;

            toggle.SetIsOnWithoutNotify(isOn);
            if (sendCallback)
                toggle.onValueChanged.Invoke(isOn);
        }

        public static void SetToggleListener(this Toggle toggle, UnityAction<bool> onValueChanged)
        {
            if (toggle == null)
                return;

            toggle.onValueChanged.RemoveAllListeners();
            if (onValueChanged != null)
                toggle.onValueChanged.AddListener(onValueChanged);
        }

        #endregion

        #region Slider / Scrollbar

        public static void SetValue(this Slider slider, float value, bool sendCallback = false)
        {
            if (slider == null)
                return;

            slider.SetValueWithoutNotify(value);
            if (sendCallback)
                slider.onValueChanged.Invoke(value);
        }

        public static void SetSliderListener(this Slider slider, UnityAction<float> onValueChanged)
        {
            if (slider == null)
                return;

            slider.onValueChanged.RemoveAllListeners();
            if (onValueChanged != null)
                slider.onValueChanged.AddListener(onValueChanged);
        }

        public static void SetValue(this Scrollbar scrollbar, float value, bool sendCallback = false)
        {
            if (scrollbar == null)
                return;

            scrollbar.SetValueWithoutNotify(value);
            if (sendCallback)
                scrollbar.onValueChanged.Invoke(value);
        }

        #endregion

        #region ScrollRect

        public static void SetNormalizedPosition(this ScrollRect scrollRect, Vector2 normalizedPosition)
        {
            if (scrollRect == null)
                return;

            scrollRect.normalizedPosition = normalizedPosition;
        }

        public static void SetHorizontalNormalizedPosition(this ScrollRect scrollRect, float value)
        {
            if (scrollRect == null)
                return;

            scrollRect.horizontalNormalizedPosition = value;
        }

        public static void SetVerticalNormalizedPosition(this ScrollRect scrollRect, float value)
        {
            if (scrollRect == null)
                return;

            scrollRect.verticalNormalizedPosition = value;
        }

        public static void ScrollToTop(this ScrollRect scrollRect)
        {
            if (scrollRect == null)
                return;

            scrollRect.verticalNormalizedPosition = 1f;
        }

        public static void ScrollToBottom(this ScrollRect scrollRect)
        {
            if (scrollRect == null)
                return;

            scrollRect.verticalNormalizedPosition = 0f;
        }

        public static void ScrollToLeft(this ScrollRect scrollRect)
        {
            if (scrollRect == null)
                return;

            scrollRect.horizontalNormalizedPosition = 0f;
        }

        public static void ScrollToRight(this ScrollRect scrollRect)
        {
            if (scrollRect == null)
                return;

            scrollRect.horizontalNormalizedPosition = 1f;
        }

        public static void StopScrollMovement(this ScrollRect scrollRect)
        {
            if (scrollRect == null)
                return;

            scrollRect.StopMovement();
        }

        #endregion

        #region Dropdown

        public static void SetValue(this Dropdown dropdown, int index, bool sendCallback = false)
        {
            if (dropdown == null || dropdown.options.Count == 0)
                return;

            index = Mathf.Clamp(index, 0, dropdown.options.Count - 1);
            if (sendCallback)
            {
                dropdown.value = index;
                return;
            }

            Dropdown.DropdownEvent listeners = dropdown.onValueChanged;
            dropdown.onValueChanged = new Dropdown.DropdownEvent();
            dropdown.value = index;
            dropdown.RefreshShownValue();
            dropdown.onValueChanged = listeners;
        }

        public static void SetOptions(this Dropdown dropdown, IList<string> labels, int selectIndex = 0, bool sendCallback = false)
        {
            if (dropdown == null)
                return;

            dropdown.options.Clear();
            if (labels != null)
            {
                for (int i = 0; i < labels.Count; i++)
                    dropdown.options.Add(new Dropdown.OptionData(labels[i]));
            }

            if (dropdown.options.Count == 0)
                return;

            dropdown.SetValue(Mathf.Clamp(selectIndex, 0, dropdown.options.Count - 1), sendCallback);
        }

        public static void SetValue(this TMP_Dropdown dropdown, int index, bool sendCallback = false)
        {
            if (dropdown == null || dropdown.options.Count == 0)
                return;

            index = Mathf.Clamp(index, 0, dropdown.options.Count - 1);
            if (sendCallback)
                dropdown.value = index;
            else
                dropdown.SetValueWithoutNotify(index);
        }

        public static void SetOptions(this TMP_Dropdown dropdown, IList<string> labels, int selectIndex = 0, bool sendCallback = false)
        {
            if (dropdown == null)
                return;

            dropdown.options.Clear();
            if (labels != null)
            {
                for (int i = 0; i < labels.Count; i++)
                    dropdown.options.Add(new TMP_Dropdown.OptionData(labels[i]));
            }

            if (dropdown.options.Count == 0)
                return;

            dropdown.SetValue(Mathf.Clamp(selectIndex, 0, dropdown.options.Count - 1), sendCallback);
        }

        public static void SetDropdownListener(this TMP_Dropdown dropdown, UnityAction<int> onValueChanged)
        {
            if (dropdown == null)
                return;

            dropdown.onValueChanged.RemoveAllListeners();
            if (onValueChanged != null)
                dropdown.onValueChanged.AddListener(onValueChanged);
        }

        public static void SetDropdownListener(this Dropdown dropdown, UnityAction<int> onValueChanged)
        {
            if (dropdown == null)
                return;

            dropdown.onValueChanged.RemoveAllListeners();
            if (onValueChanged != null)
                dropdown.onValueChanged.AddListener(onValueChanged);
        }

        #endregion

        #region LayoutElement

        public static void SetPreferredSize(this LayoutElement layoutElement, Vector2 size)
        {
            if (layoutElement == null)
                return;

            layoutElement.preferredWidth = size.x;
            layoutElement.preferredHeight = size.y;
        }

        public static void SetMinSize(this LayoutElement layoutElement, Vector2 size)
        {
            if (layoutElement == null)
                return;

            layoutElement.minWidth = size.x;
            layoutElement.minHeight = size.y;
        }

        public static void SetFlexibleSize(this LayoutElement layoutElement, Vector2 size)
        {
            if (layoutElement == null)
                return;

            layoutElement.flexibleWidth = size.x;
            layoutElement.flexibleHeight = size.y;
        }

        #endregion

        #region SimpleListView

        public static void SetListDataSource<TRenderer, T>(this SimpleListView listView, IReadOnlyList<T> data)
            where TRenderer : SimpleListView.ItemRenderer<T>, new()
        {
            if (listView == null)
                return;

            listView.SetDataSource<TRenderer, T>(data);
        }

        public static void SetSelectChangedListener(this SimpleListView listView, UnityAction<int> handler)
        {
            if (listView == null)
                return;

            listView.OnSelectChanged.RemoveListener(handler);
            listView.OnSelectChanged.AddListener(handler);
        }

        public static void SetListSelectIndex(this SimpleListView listView, int index)
        {
            if (listView == null)
                return;

            listView.SelectIndex = index;
        }

        #endregion

        #region RedDotBinder

        public static void SetDynamicNode(this RedDotBinder binder, long parentHash, int childId)
        {
            if (binder == null)
                return;

            binder.ApplyDynamicNode(parentHash, childId);
        }

        public static void SetDynamicNode(this RedDotBinder binder, long parentHash, long childId)
        {
            if (binder == null)
                return;

            binder.ApplyDynamicNode(parentHash, childId);
        }

        public static void ClearDynamicNode(this RedDotBinder binder)
        {
            if (binder == null)
                return;

            binder.ResetDynamicNode();
        }

        #endregion

        #region CanvasGroup

        public static void SetAlpha(this CanvasGroup canvasGroup, float alpha)
        {
            if (canvasGroup == null)
                return;

            canvasGroup.alpha = alpha;
        }

        public static void SetInteractable(this CanvasGroup canvasGroup, bool interactable)
        {
            if (canvasGroup == null)
                return;

            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = interactable;
        }

        #endregion
    }
}
