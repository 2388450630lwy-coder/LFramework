using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public class UISettings
    {
        // -------------------------- 以下是UIStyle相关配置 --------------------------

#if UNITY_EDITOR
        private const string EditorRootPath = "Assets/Scripts/ThirdParty/UIComponents";

        public static string UILayout = EditorRootPath + "/UI/Layout";

        public static string UILayoutConfig = EditorRootPath + "/UI/Layout/LayoutConfig.asset";

        public static string UIObjectPath = EditorRootPath + "/UI/Prefab";
#else
    public static string UILayout = "";

    public static string UILayoutConfig = "";

    public static string UIObjectPath = "";
#endif


        // -------------------------- 以下是分辨率和安全区相关配置 --------------------------
        // 是否横屏
        public static bool IsLandScape = true;

        // UI屏幕分辨率
        // ——真实屏幕分辨率按比例缩到匹配 横屏宽1920或者高1080 | 竖屏宽1080或者高1920 的结果,在UICanvasScaler中设置
        public static Vector2 UIScreenSize = Vector2.zero;

        // 安全区大小，用户可以调小，不能调大，交互中台约定最大为88
#if UNITY_EDITOR
        public static int SafeAreaSize = 0; //编辑器模式下不设安全区
#else
    public static int SafeAreaSize = 88;
#endif

    }
}