using UnityEngine;

namespace Debugger
{
    public class SettingsWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Window Settings</b>");

            if (WhosyourDaddy.Instance == null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("需要由运行时的 <b>WhosyourDaddy</b> 托管调试器时，才能调节悬浮窗/主窗口位置与缩放。");
                return;
            }

            GUILayout.BeginVertical("box");
            {
                GUILayout.BeginHorizontal();
                {
                    GUILayout.Label("Position:", GUILayout.Width(60f));
                    GUILayout.Label("Drag window caption to move position.");
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                {
                    // 窗口坐标处于设计空间，最大值需将屏幕像素换算回设计空间
                    float totalScale = WhosyourDaddy.Instance.ScaleFactor * WhosyourDaddy.Instance.WindowScale;
                    float maxW = Screen.width  / totalScale - 20f;
                    float minW = Screen.width  / totalScale * 0.5f;

                    float width = WhosyourDaddy.Instance.WindowRect.width;
                    GUILayout.Label("Width:", GUILayout.Width(60f));
                    if (GUILayout.RepeatButton("-", GUILayout.Width(30f)))
                    {
                        width--;
                    }
                    width = GUILayout.HorizontalSlider(width, minW, maxW);
                    if (GUILayout.RepeatButton("+", GUILayout.Width(30f)))
                    {
                        width++;
                    }
                    width = Mathf.Clamp(width, minW, maxW);
                    if (width != WhosyourDaddy.Instance.WindowRect.width)
                    {
                        WhosyourDaddy.Instance.WindowRect = new Rect(WhosyourDaddy.Instance.WindowRect.x, WhosyourDaddy.Instance.WindowRect.y, width, WhosyourDaddy.Instance.WindowRect.height);
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                {
                    float totalScale = WhosyourDaddy.Instance.ScaleFactor * WhosyourDaddy.Instance.WindowScale;
                    float maxH = Screen.height / totalScale - 20f;
                    float minH = Screen.height / totalScale * 0.5f;

                    float height = WhosyourDaddy.Instance.WindowRect.height;
                    GUILayout.Label("Height:", GUILayout.Width(60f));
                    if (GUILayout.RepeatButton("-", GUILayout.Width(30f)))
                    {
                        height--;
                    }
                    height = GUILayout.HorizontalSlider(height, minH, maxH);
                    if (GUILayout.RepeatButton("+", GUILayout.Width(30f)))
                    {
                        height++;
                    }
                    height = Mathf.Clamp(height, minH, maxH);
                    if (height != WhosyourDaddy.Instance.WindowRect.height)
                    {
                        WhosyourDaddy.Instance.WindowRect = new Rect(WhosyourDaddy.Instance.WindowRect.x, WhosyourDaddy.Instance.WindowRect.y, WhosyourDaddy.Instance.WindowRect.width, height);
                    }
                }
                GUILayout.EndHorizontal();

                if (GUILayout.Button("Reset Layout", GUILayout.Height(30f)))
                {
                    WhosyourDaddy.Instance.ResetLayout();
                }
            }
            GUILayout.EndVertical();
        }
    }
}