using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UIComponents
{
    public class UICanvasScaler : CanvasScaler
    {
        protected override void Awake()
        {
            base.Awake();

            InitMatchWidthOrHeight();
        }

        public void InitMatchWidthOrHeight()
        {
            float device_width = Screen.width;                //当前设备宽度
            float device_height = Screen.height;              //当前设备高度

            if ((this.referenceResolution.x - this.referenceResolution.y) * (device_width - device_height) < 0)
            {
                // 如果屏幕方向不对，修正之
                device_width = Screen.height;
                device_height = Screen.width;
            }

            //计算宽高比
            float base_aspect = this.referenceResolution.x / this.referenceResolution.y;
            float device_aspect = device_width / device_height;

            if (base_aspect <= device_aspect)
            {
                // 屏幕更方，使用Height
                this.matchWidthOrHeight = 1;
            }
            else
            {
                // 屏幕更扁，使用Width
                this.matchWidthOrHeight = 0;
            }
        }

        protected override void Start()
        {
            base.Start();
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            if (UISettings.UIScreenSize.y < 100)
            {
                var Rect = GetComponent<RectTransform>().rect;
                UISettings.UIScreenSize = new Vector2(Rect.width, Rect.height);
            }
        }
    }
}