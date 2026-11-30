#if UNITY_IOS && !UNITY_EDITOR
using System;
#endif
using UnityEngine;

namespace Patch
{
    public static class ScreenOrientationPolicy
    {
        private const float SafeAreaEpsilon = 1f;
#if !UNITY_IOS || UNITY_EDITOR
        private const float TabletMinDiagonalInches = 6.8f;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        private const int TabletMinSmallestWidthDp = 600;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitBeforeSceneLoad()
        {
            Apply();
            Application.focusChanged -= OnFocusChanged;
            Application.focusChanged += OnFocusChanged;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitAfterSceneLoad()
        {
            // 部分 Android ROM 首帧窗口安全区就绪较晚，首场景加载后补检一次。
            Apply();
        }

        public static void Apply()
        {
            if (!Application.isMobilePlatform && !Application.isEditor)
                return;

            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;

            bool canRotate = IsTabletDevice() && !HasTopNotchOrCutout();
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = canRotate;
            Screen.orientation = canRotate ? ScreenOrientation.AutoRotation : ScreenOrientation.Portrait;
        }

        private static void OnFocusChanged(bool hasFocus)
        {
            if (hasFocus)
                Apply();
        }

        private static bool HasTopNotchOrCutout()
        {
            Rect[] cutouts = Screen.cutouts;
            if (cutouts != null && cutouts.Length > 0)
                return true;

            // 部分老 Android 机型不上报 cutouts，用顶部安全区缩进兜底；忽略底部手势条避免误伤全面屏 iPad。
            return Screen.height > 0 && (Screen.height - Screen.safeArea.yMax) > SafeAreaEpsilon;
        }

        private static bool IsTabletDevice()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return SystemInfo.deviceModel.StartsWith("iPad", StringComparison.OrdinalIgnoreCase);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (TryGetAndroidSmallestScreenWidthDp(out int smallestWidthDp))
                return smallestWidthDp >= TabletMinSmallestWidthDp;

            return IsTabletByDiagonalInches();
#else
            return IsTabletByDiagonalInches();
#endif
        }

#if !UNITY_IOS || UNITY_EDITOR
        private static bool IsTabletByDiagonalInches()
        {
            if (Screen.dpi <= 0f || Screen.width <= 0 || Screen.height <= 0)
                return false;

            float diagonalPixels = Mathf.Sqrt((float)Screen.width * Screen.width + (float)Screen.height * Screen.height);
            return diagonalPixels / Screen.dpi >= TabletMinDiagonalInches;
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool TryGetAndroidSmallestScreenWidthDp(out int smallestWidthDp)
        {
            smallestWidthDp = 0;
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null)
                return false;

            using var resources = activity.Call<AndroidJavaObject>("getResources");
            if (resources == null)
                return false;

            using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
            if (configuration == null)
                return false;

            smallestWidthDp = configuration.Get<int>("smallestScreenWidthDp");
            return smallestWidthDp > 0;
        }
#endif
    }
}
