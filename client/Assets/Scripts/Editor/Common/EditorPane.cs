using System;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Common
{
    public static class EditorPane
    {
        private static GUIStyle _contentStyle;

        public static void DrawHeader(string title)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        public static IDisposable BeginBox(bool expandHeight = true)
        {
            if (expandHeight)
                return new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandWidth(true),
                    GUILayout.ExpandHeight(true));

            return new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandWidth(true));
        }

        public static IDisposable BeginContent()
        {
            return new EditorGUILayout.VerticalScope(GetContentStyle(), GUILayout.ExpandWidth(true),
                GUILayout.ExpandHeight(true));
        }

        private static GUIStyle GetContentStyle()
        {
            if (_contentStyle != null)
                return _contentStyle;

            _contentStyle = new GUIStyle
            {
                padding = new RectOffset(8, 8, 8, 8)
            };
            return _contentStyle;
        }
    }
}
