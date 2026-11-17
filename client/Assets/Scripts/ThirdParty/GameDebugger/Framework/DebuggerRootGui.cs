using System;
using UnityEngine;

namespace Debugger
{
    /// <summary>
    /// 根级调试器标签与内容绘制，供 <see cref="WhosyourDaddy"/> 与 Editor 窗口共用。
    /// </summary>
    public static class DebuggerRootGui
    {

        private static int MaxTabCountPerRow => Screen.width < Screen.height ? 4 : 6;
        public static void DrawRootContent(DebuggerManager manager, Action onExit = null)
        {
            DebuggerWindowGroup rootGroup = manager?.DebuggerWindowRoot as DebuggerWindowGroup;
            if (rootGroup == null) return;

            GUILayout.BeginVertical();
            DrawGroupTab(rootGroup, onExit);
            GUILayout.EndVertical();
        }

        public static void DrawGroupTab(DebuggerWindowGroup group, Action onExit = null)
        {
            GUILayout.BeginVertical("box");

            string[] names = group.GetDebuggerWindowNames();
            if (onExit != null)
            {
                Array.Resize(ref names, names.Length + 1);
                names[names.Length - 1] = "Exit";
            }
            int newIndex = GUILayout.SelectionGrid(group.SelectedIndex, names, MaxTabCountPerRow);
            GUILayout.EndVertical();

            if (onExit != null && newIndex == names.Length - 1)
            {
                onExit();
                return;
            }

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
