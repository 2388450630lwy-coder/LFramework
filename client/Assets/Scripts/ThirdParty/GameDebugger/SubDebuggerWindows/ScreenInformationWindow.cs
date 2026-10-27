using UnityEngine;

namespace Debugger
{
    public class ScreenInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Screen Information</b>");
            
            GUILayout.BeginVertical("box");
            {
                DrawItem("Current Resolution", GetResolutionString(Screen.currentResolution));
                DrawItem("Screen Width", string.Format("{0} px / {1} in / {2} cm", Screen.width.ToString(), GetInchesFromPixels(Screen.width).ToString("F2"), GetCentimetersFromPixels(Screen.width).ToString("F2")));
                DrawItem("Screen Height", string.Format("{0} px / {1} in / {2} cm", Screen.height.ToString(), GetInchesFromPixels(Screen.height).ToString("F2"), GetCentimetersFromPixels(Screen.height).ToString("F2")));
                DrawItem("Screen DPI", Screen.dpi.ToString("F2"));
                DrawItem("Screen Orientation", Screen.orientation.ToString());
                DrawItem("Is Full Screen", Screen.fullScreen.ToString());
#if UNITY_2018_1_OR_NEWER
                DrawItem("Full Screen Mode", Screen.fullScreenMode.ToString());
#endif
                DrawItem("Sleep Timeout", GetSleepTimeoutDescription(Screen.sleepTimeout));
#if UNITY_2019_2_OR_NEWER
                DrawItem("Brightness", Screen.brightness.ToString("F2"));
#endif
                DrawItem("Cursor Visible", Cursor.visible.ToString());
                DrawItem("Cursor Lock State", Cursor.lockState.ToString());
                DrawItem("Auto Landscape Left", Screen.autorotateToLandscapeLeft.ToString());
                DrawItem("Auto Landscape Right", Screen.autorotateToLandscapeRight.ToString());
                DrawItem("Auto Portrait", Screen.autorotateToPortrait.ToString());
                DrawItem("Auto Portrait Upside Down", Screen.autorotateToPortraitUpsideDown.ToString());
#if UNITY_2017_2_OR_NEWER && !UNITY_2017_2_0
                DrawItem("Safe Area", Screen.safeArea.ToString());
#endif
#if UNITY_2019_2_OR_NEWER
                DrawItem("Cutouts", GetCutoutsString(Screen.cutouts));
#endif
                DrawItem("Support Resolutions", GetResolutionsString(Screen.resolutions));
            }
            GUILayout.EndVertical();
        }

        private string GetSleepTimeoutDescription(int sleepTimeout)
        {
            if (sleepTimeout == SleepTimeout.NeverSleep)
            {
                return "Never Sleep";
            }

            if (sleepTimeout == SleepTimeout.SystemSetting)
            {
                return "System Setting";
            }

            return sleepTimeout.ToString();
        }

        private string GetResolutionString(Resolution resolution)
        {
            return string.Format("{0} x {1} @ {2}Hz", resolution.width.ToString(), resolution.height.ToString(), resolution.ToString());
        }

        private string GetCutoutsString(Rect[] cutouts)
        {
            string[] cutoutStrings = new string[cutouts.Length];
            for (int i = 0; i < cutouts.Length; i++)
            {
                cutoutStrings[i] = cutouts[i].ToString();
            }

            return string.Join("; ", cutoutStrings);
        }

        private string GetResolutionsString(Resolution[] resolutions)
        {
            string[] resolutionStrings = new string[resolutions.Length];
            for (int i = 0; i < resolutions.Length; i++)
            {
                resolutionStrings[i] = GetResolutionString(resolutions[i]);
            }

            return string.Join("; ", resolutionStrings);
        }
        /// <summary>
        /// 将像素转换为英寸 pixels:像素 
        /// </summary>
        /// <param name="pixels"></param>
        /// <returns>英寸</returns>
        private float GetInchesFromPixels(float pixels)
        {
            var screenDpi = Screen.dpi;
            if(screenDpi <= 0)
            {
                //default windows dpi
                screenDpi = 96;
            }
            return pixels / screenDpi;
        }
        /// <summary>
        /// 将英寸转换为像素
        /// </summary>
        /// <param name="inches">英寸</param>
        /// <returns>像素</returns>
        private float GetPixelsFromInches(float inches)
        {
            var screenDpi = Screen.dpi;
            if (screenDpi <= 0)
            {
                //default windows dpi
                screenDpi = 96;
            }
            return inches * screenDpi;
        }

        private float GetCentimetersFromPixels(float pixels)
        {
            var screenDpi = Screen.dpi;
            if (screenDpi <= 0)
            {
                //default windows dpi
                screenDpi = 96;
            }
            return 2.54f * pixels / screenDpi;
        }
    }
}