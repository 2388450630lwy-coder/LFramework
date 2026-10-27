using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIText", 10)]
    public class UIText : Text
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

        /// <summary>
        /// 文本的key
        /// </summary>
        [SerializeField]
        public string TranslateID;

 
        public DynamicType dynamicType = DynamicType.None;


        /// <summary>
        /// 多语言对应的字体路径
        /// </summary>
        public string dynamicFontPath = string.Empty;


        /// <summary>
        /// 判断当前是否使用的是Unity默认字体
        /// </summary>
        public bool IsUseUnityDefaultFont
        {
            get
            {
                if (font == null) return false;
                return font.name == "Arial";
            }
        }

    }
}
