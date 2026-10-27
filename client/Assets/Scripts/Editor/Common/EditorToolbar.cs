using System;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Common
{
    public static class EditorToolbar
    {
        public const float ControlHeight = 18f;

        private const float DefaultButtonWidth = 50f;
        private const float GroupSpacing = 8f;

        private static GUIStyle _labelStyle;

        public static void Draw(Action drawLeft, Action drawRight = null)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                drawLeft?.Invoke();
                GUILayout.FlexibleSpace();
                drawRight?.Invoke();
            }
        }

        public static bool Button(string text, float width = DefaultButtonWidth)
        {
            return Button(new GUIContent(text ?? string.Empty), width);
        }

        public static bool Button(GUIContent content, float width)
        {
            return GUILayout.Button(content, EditorStyles.toolbarButton, GUILayout.Width(width),
                GUILayout.Height(ControlHeight));
        }

        public static void Command(IEditorCommand command, float width = DefaultButtonWidth)
        {
            if (command == null)
                return;

            using (new EditorGUI.DisabledScope(!command.CanExecute))
            {
                if (Button(command.Name, width))
                    command.Execute();
            }
        }

        public static bool Toggle(bool value, string text, float width)
        {
            return GUILayout.Toggle(value, text, EditorStyles.toolbarButton, GUILayout.Width(width),
                GUILayout.Height(ControlHeight));
        }

        public static void Label(string text, float width)
        {
            GUILayout.Label(text, GetLabelStyle(), GUILayout.Width(width), GUILayout.Height(ControlHeight));
        }

        public static string DelayedTextField(string value, float width)
        {
            return EditorGUILayout.DelayedTextField(value ?? string.Empty, EditorStyles.toolbarTextField, GUILayout.Width(width),
                GUILayout.Height(ControlHeight));
        }

        public static T ObjectField<T>(T value, float width) where T : UnityEngine.Object
        {
            Rect rect = GUILayoutUtility.GetRect(width, ControlHeight, EditorStyles.toolbarTextField, GUILayout.Width(width),
                GUILayout.Height(ControlHeight));
            return (T)EditorGUI.ObjectField(rect, value, typeof(T), false);
        }

        public static float FitWidth(string text, GUIStyle style, float minWidth, float maxWidth, float extra = 12f)
        {
            float measured = style.CalcSize(new GUIContent(text ?? string.Empty)).x + extra;
            return Mathf.Clamp(measured, minWidth, maxWidth);
        }

        public static void Space()
        {
            GUILayout.Space(GroupSpacing);
        }

        private static GUIStyle GetLabelStyle()
        {
            if (_labelStyle != null)
                return _labelStyle;

            _labelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(4, 2, 0, 0),
                margin = new RectOffset(2, 2, 1, 1),
                fixedHeight = ControlHeight
            };
            return _labelStyle;
        }
    }
}
