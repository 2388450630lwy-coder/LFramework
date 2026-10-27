using TMPro;
using UnityEngine;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UITmp", 10)]
    public class UITmp : TextMeshProUGUI
    {
        public enum DynamicType
        {
            /// <summary>
            /// 默认不处理
            /// </summary>
            None,
            /// <summary>
            /// 多语言（运行时自动根据语言加载对应预设）
            /// </summary>
            Localize,
        }

        [SerializeField]
        public int ColorEx;

        /// <summary>
        /// 文本的key
        /// </summary>
        [SerializeField]
        public string TranslateID;

        public DynamicType dynamicType = DynamicType.None;

        /// <summary>
        /// 多语言对应的字体路基
        /// </summary>
        public string dynamicFontPath = string.Empty;


        public void SetText(string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                this.text = text.Replace("\\n", "\n");
            }
        }

        public void SetColor(Color color)
        {
            if (ColorEx != 0)
                ColorEx = 0;
            this.color = color;
        }

        public void SetColor(string hex)
        {
            if (ColorEx != 0)
                ColorEx = 0;
            Color newColor;
            ColorUtility.TryParseHtmlString(hex, out newColor);
            this.color = newColor;
        }
    }
}