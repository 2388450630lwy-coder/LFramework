using UnityEngine;

namespace Debugger
{
    /// <summary>
    /// 根级调试器标签与内容绘制，供 <see cref="WhosyourDaddy"/> 与 Editor 窗口共用。
    /// </summary>
    public static class DebuggerRootGui
    {

        private static int MaxTabCountPerRow => Screen.width < Screen.height ? 4 : 6;
        public static void DrawRootContent(DebuggerManager manager)
        {
            DebuggerWindowGroup rootGroup = manager?.DebuggerWindowRoot as DebuggerWindowGroup;
            if (rootGroup == null) return;

            GUILayout.BeginVertical();
            DrawGroupTab(rootGroup);
            GUILayout.EndVertical();
        }

        public static void DrawGroupTab(DebuggerWindowGroup group)
        {
            GUILayout.BeginVertical("box");

            string[] names = group.GetDebuggerWindowNames();
            int newIndex = GUILayout.SelectionGrid(group.SelectedIndex, names, MaxTabCountPerRow);
            GUILayout.EndVertical();

            if (newIndex != group.SelectedIndex)
            {
                NotifyLeave(group.SelectedWindow);
                group.SelectedIndex = newIndex;
                NotifyEnter(group.SelectedWindow);
            }

            IDebuggerWindow selectedWindow = group.SelectedWindow;
            if (selectedWindow is DebuggerWindowGroup subGroup)
            {
                DrawGroupTab(subGroup);
            }
            else
            {
                selectedWindow?.Draw();
            }
        }

        public static void NotifyEnter(IDebuggerWindow window)
        {
            if (window is DebuggerWindowGroup group)
                NotifyEnter(group.SelectedWindow);
            else
                window?.Enter();
        }

        public static void NotifyLeave(IDebuggerWindow window)
        {
            if (window is DebuggerWindowGroup group)
                NotifyLeave(group.SelectedWindow);
            else
                window?.Leave();
        }
    }
}
