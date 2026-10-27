using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public class UIBgFit : MonoBehaviour
    {
        public enum BgFitType
        {
            Free = 0,
            FullScreen = 1,
            FitScaleFull = 2,
            FitWidth = 3,
            FitHeight = 4,
        }

        public BgFitType FitType = BgFitType.Free;

        private RectTransform rectTran;
        private bool waitForCanvasScale = false;

        void Awake()
        {
            if (UISettings.UIScreenSize == Vector2.zero)
            {
                waitForCanvasScale = true;
            }
            else
            {
                FitBg();
            }
        }

        private void Update()
        {
            if (waitForCanvasScale)
            {
                if (UISettings.UIScreenSize != Vector2.zero)
                {
                    waitForCanvasScale = false;
                    FitBg();
                }
            }
        }

        public void FitBg()
        {
            if (FitType == BgFitType.Free)
            {
                return;
            }

            rectTran = GetComponent<RectTransform>();
            if (rectTran == null)
            {
                Debug.LogError("No RectTransform for UIBgFit!");
                return;
            }

            rectTran.anchorMax = rectTran.anchorMin = new Vector2(0.5f, 0.5f);
            rectTran.pivot = new Vector2(0.5f, 0.5f);
            rectTran.localRotation = Quaternion.identity;
            rectTran.anchoredPosition = Vector2.zero;

            var currentSize = rectTran.sizeDelta;
            var uiScreenSize = UISettings.UIScreenSize;

            switch (FitType)
            {
                case BgFitType.Free:
                    break;
                case BgFitType.FullScreen:
                    rectTran.localScale = Vector3.one;
                    rectTran.sizeDelta = new Vector2(uiScreenSize.x, uiScreenSize.y);
                    break;
                case BgFitType.FitScaleFull:
                    if (currentSize.x * rectTran.localScale.x < uiScreenSize.x || currentSize.y * rectTran.localScale.y < uiScreenSize.y)
                    {
                        float scaleRactor = Mathf.Max(uiScreenSize.x / currentSize.x, uiScreenSize.y / currentSize.y) + 0.0001f; ;
                        rectTran.localScale = Vector3.one * scaleRactor;
                    }
                    break;
                case BgFitType.FitWidth:
                    if (currentSize.x * rectTran.localScale.x < uiScreenSize.x)
                    {
                        float scaleRactor = uiScreenSize.x / currentSize.x + 0.0001f;
                        rectTran.localScale = Vector3.one * scaleRactor;
                    }
                    break;
                case BgFitType.FitHeight:
                    if (currentSize.y * rectTran.localScale.y < uiScreenSize.y)
                    {
                        float scaleRactor = uiScreenSize.y / currentSize.y + 0.0001f;
                        rectTran.localScale = Vector3.one * scaleRactor;
                    }
                    break;
            }
        }
    }
}