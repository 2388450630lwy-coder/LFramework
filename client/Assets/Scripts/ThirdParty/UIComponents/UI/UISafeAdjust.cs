using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public class UISafeAdjust : MonoBehaviour
    {
        private RectTransform rectTran;

        void Start()
        {
            AdjustSafeSize();
        }

        public void AdjustSafeSize()
        {
            rectTran = GetComponent<RectTransform>();
            if (rectTran == null)
            {
                Debug.LogError("No RectTransform for UISafeAdjust!");
                return;
            }

            rectTran.pivot = new Vector2(0.5f, 0.5f);
            rectTran.localRotation = Quaternion.identity;
            rectTran.anchoredPosition = Vector2.zero;
            rectTran.localScale = Vector3.one;
            rectTran.anchorMin = Vector2.zero;
            rectTran.anchorMax = Vector2.one;

            // 左右安全区
            if (UISettings.IsLandScape)
            {
                rectTran.offsetMin = new Vector2(UISettings.SafeAreaSize, 0);
                rectTran.offsetMax = new Vector2(-UISettings.SafeAreaSize, 0);
            }
            else
            {
                rectTran.offsetMin = new Vector2(0, UISettings.SafeAreaSize);
                rectTran.offsetMax = new Vector2(0, -UISettings.SafeAreaSize);
            }
        }
    }
}