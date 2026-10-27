using UnityEditor;
using UnityEngine;

namespace Game.Editor.Common
{
    public static class EditorStatusBar
    {
        private const float StatusMinWidth = 80f;
        private const float SeparatorWidth = 12f;

        public static void Draw(IEditorSession session)
        {
            if (session == null)
            {
                Draw("就绪");
                return;
            }

            Draw(session.Status, session.IsDirty, session.ErrorCount, session.Context);
        }

        public static void Draw(string status, bool isDirty = false, int errorCount = 0, string extra = null)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(status ?? "就绪", EditorStyles.miniLabel, GUILayout.MinWidth(StatusMinWidth));

                if (!string.IsNullOrEmpty(extra))
                {
                    GUILayout.Label("|", EditorStyles.miniLabel, GUILayout.Width(SeparatorWidth));
                    GUILayout.Label(extra, EditorStyles.miniLabel);
                }

                GUILayout.FlexibleSpace();
                DrawHighlightLabel(isDirty ? "[未保存]" : null, new Color(1f, 0.75f, 0.35f));
                DrawHighlightLabel(errorCount > 0 ? $"校验错误 {errorCount}" : null, new Color(1f, 0.45f, 0.4f));
            }
        }

        private static void DrawHighlightLabel(string text, Color color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            Color old = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label(text, EditorStyles.miniLabel);
            GUI.contentColor = old;
        }
    }
}
