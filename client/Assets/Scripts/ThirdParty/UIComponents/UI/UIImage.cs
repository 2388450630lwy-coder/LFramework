using System;
using UnityEngine;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIImage", 10)]
    public class UIImage : Image
    {
        public RectTransform RectTransform
        {
            get
            {
                if (null == _rectTransform)
                {
                    _rectTransform = transform as RectTransform;
                }
                return _rectTransform;
            }
        }
        private RectTransform _rectTransform;

        public enum DynamicType
        {
            /// <summary>
            /// 默认不处理
            /// </summary>
            None,
            /// <summary>
            /// 多语言（运行时自动根据语言加载）
            /// </summary>
            Localize,
            /// <summary>
            /// 动态图片（运行时需要根据需求主动加载）
            /// </summary>
            Dynamic
        }


        /// <summary>
        /// 动态类型
        /// </summary>
        public DynamicType dynamicType = DynamicType.None;

        /// <summary>
        /// 图片路径
        /// </summary>
        [SerializeField]
        // public string dynamicPath;
        private string dynamicPath;
        
        [SerializeField]
        [Header("是否叠加子图片")]
        private bool isStackSubIcon = true;
#if UNITY_EDITOR
        /// <summary>
        /// 记录编辑器下的路径方便动态图片编辑器下预览
        /// </summary>
        public string editorPath;
#endif


/*        public void SetImagePath(string path)
        {
            var tex = AssetManager.Load(path, Core.EResourceType.Texture2D) as Texture2D;
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }*/

        public string spritePath
        {
            set
            {
                if (this.dynamicPath == value)
                {
                    return;
                }
                this.dynamicPath = value;

                this.SetSprite(this.dynamicPath);
            }
        }

        public void SetSpriteWithCallback(string path , Action<bool> callBack = null)
        {
            if (this.dynamicPath == path)
            {
                callBack?.Invoke(true);
                return;
            }
            this.dynamicPath = path;

            this.SetSprite(this.dynamicPath , callBack);
        }
        
        public void SetStackSubscript(string path)
        {
            if (!isStackSubIcon)
            {
                return;
            }
            StackSpriteController.LoadStackSprite(this.rectTransform,path);
        }
    }
}