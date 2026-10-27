using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public enum TipsType
    {
        Float = 0,//浮动提示框
        Full = 1//全屏提示框
    }

    public enum TipsAnchor
    {
        LeftUp = 0,//左上
        LeftDown = 1,//左下
        RightUp = 2,//右上
        RightDown = 3//右下
    }

    public class UICommonUITips : MonoBehaviour
    {
        [HideInInspector]
        public int TipsId;
        [HideInInspector]
        public TipsType UITipsType;
        [HideInInspector]
        public TipsAnchor UITipsAnchor;//tips的对齐方式
        [HideInInspector]
        public Vector2 OffsetVect;//相对于按钮或者中心点的相对偏移量
    }
}