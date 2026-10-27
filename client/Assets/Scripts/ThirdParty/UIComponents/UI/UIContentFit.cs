using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public class UIContentFit : MonoBehaviour
    {
        public enum ContentFitType
        {
            Free = 0,
            CenterFixSize = 1,
            FillParent = 2,
        }

        public ContentFitType FitType = ContentFitType.Free;

        private RectTransform rectTran;

        void Awake()
        {
            FitContent();
        }

        public void FitContent()
        {
            if (FitType == ContentFitType.Free)
            {
                return;
            }

            rectTran = GetComponent<RectTransform>();
            if (rectTran == null)
            {
                Debug.LogError("No RectTransform for UIContentFit!");
                return;
            }

            var currentSize = rectTran.sizeDelta;
            var uiScreenSize = UISettings.UIScreenSize;

            rectTran.pivot = new Vector2(0.5f, 0.5f);
            rectTran.localRotation = Quaternion.identity;
            rectTran.anchoredPosition = Vector2.zero;
            rectTran.localScale = Vector3.one;

            switch (FitType)
            {
                case ContentFitType.Free:
                    break;
                case ContentFitType.CenterFixSize:
                    rectTran.anchorMax = rectTran.anchorMin = new Vector2(0.5f, 0.5f);
                    break;
                case ContentFitType.FillParent:
                    rectTran.anchorMin = Vector2.zero;
                    rectTran.anchorMax = Vector2.one;
                    rectTran.offsetMin = Vector2.zero;
                    rectTran.offsetMax = Vector2.zero;
                    break;
            }
        }
    }
}