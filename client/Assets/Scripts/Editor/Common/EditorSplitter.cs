using System;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Common
{
    public static class EditorSplitter
    {
        private const float SplitterHitWidth = 6f;
        private const float SplitterLineWidth = 1f;

        public static void DrawHorizontal(ref float paneWidth, float minWidth, float maxWidth, Action drawLeft,
            Action drawRight, bool isLeftPaneFixed = true)
        {
            using (new EditorGUILayout.HorizontalScope(GUILayout.ExpandHeight(true)))
            {
                if (isLeftPaneFixed)
                    DrawFixedPane(ref paneWidth, minWidth, maxWidth, drawLeft);
                else
                    DrawExpandPane(drawLeft);

                DrawSplitter(ref paneWidth, minWidth, maxWidth, isLeftPaneFixed);

                if (isLeftPaneFixed)
                    DrawExpandPane(drawRight);
                else
                    DrawFixedPane(ref paneWidth, minWidth, maxWidth, drawRight);
            }
        }

        private static void DrawFixedPane(ref float paneWidth, float minWidth, float maxWidth, Action drawPane)
        {
            paneWidth = Mathf.Clamp(paneWidth, minWidth, maxWidth);
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(paneWidth), GUILayout.ExpandHeight(true)))
            {
                drawPane?.Invoke();
            }
        }

        private static void DrawExpandPane(Action drawPane)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
            {
                drawPane?.Invoke();
            }
        }

        private static void DrawSplitter(ref float paneWidth, float minWidth, float maxWidth, bool isLeftPaneFixed)
        {
            Rect splitterRect = GUILayoutUtility.GetRect(SplitterHitWidth, 1f, GUILayout.Width(SplitterHitWidth),
                GUILayout.ExpandHeight(true));

            if (Event.current.type == EventType.Repaint)
            {
                Rect lineRect = new Rect(splitterRect.x + (splitterRect.width - SplitterLineWidth) * 0.5f, splitterRect.y,
                    SplitterLineWidth, splitterRect.height);
                EditorGUI.DrawRect(lineRect, GetSplitterColor());
            }

            EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeHorizontal);
            HandleDrag(splitterRect, ref paneWidth, minWidth, maxWidth, isLeftPaneFixed);
        }

        private static void HandleDrag(Rect splitterRect, ref float paneWidth, float minWidth, float maxWidth,
            bool isLeftPaneFixed)
        {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            EventType eventType = current.GetTypeForControl(controlId);

            if (eventType == EventType.MouseDown)
            {
                if (!splitterRect.Contains(current.mousePosition) || current.button != 0)
                    return;

                GUIUtility.hotControl = controlId;
                current.Use();
                return;
            }

            if (GUIUtility.hotControl != controlId)
                return;

            if (eventType == EventType.MouseDrag)
            {
                float delta = isLeftPaneFixed ? current.delta.x : -current.delta.x;
                paneWidth = Mathf.Clamp(paneWidth + delta, minWidth, maxWidth);
                current.Use();
                return;
            }

            if (eventType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private static Color GetSplitterColor()
        {
            if (EditorGUIUtility.isProSkin)
                return new Color(0.48f, 0.48f, 0.48f, 1f);

            return new Color(0.4f, 0.4f, 0.4f, 1f);
        }
    }
}
