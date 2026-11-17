using Game.Core;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Editor.Localization
{
    [CustomEditor(typeof(LocalizeText))]
    public sealed class LocalizeTextEditor : UnityEditor.Editor
    {
        private SerializedProperty _keyProperty;
        private readonly AdvancedDropdownState _dropdownState = new();

        private void OnEnable()
        {
            _keyProperty = serializedObject.FindProperty("_key");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            DrawKeySelector();

            string currentKey = _keyProperty.stringValue;
            if (!string.IsNullOrEmpty(currentKey) && !LocalizationKeyCatalog.TryGetEntry(currentKey, out _))
                EditorGUILayout.HelpBox($"当前 Key 不在表中: {currentKey}", MessageType.Warning);

            DrawPreview(currentKey);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawKeySelector()
        {
            string currentKey = _keyProperty.stringValue;
            string buttonLabel = GetButtonLabel(currentKey);

            Rect controlRect = EditorGUILayout.GetControlRect();
            EditorGUI.PrefixLabel(controlRect, new GUIContent("Key"));

            Rect buttonRect = controlRect;
            buttonRect.xMin += EditorGUIUtility.labelWidth;

            if (!EditorGUI.DropdownButton(buttonRect, new GUIContent(buttonLabel, currentKey), FocusType.Keyboard))
                return;

            var dropdown = new LocalizationKeyDropdown(_dropdownState, LocalizationKeyCatalog.GetEntries(), selectedKey =>
            {
                _keyProperty.stringValue = selectedKey;
                _keyProperty.serializedObject.ApplyModifiedProperties();
            });
            dropdown.Show(buttonRect);
        }

        private static string GetButtonLabel(string currentKey)
        {
            if (string.IsNullOrEmpty(currentKey))
                return "(无)";

            if (LocalizationKeyCatalog.TryGetEntry(currentKey, out LocalizationCatalogEntry entry))
                return $"{currentKey} ({entry.GetDescPathLabel()})";

            return $"{currentKey} (不在表中)";
        }

        private static void DrawPreview(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            if (Application.isPlaying && LocalizationManager.Instance != null)
            {
                EditorGUILayout.LabelField("Preview", LocalizationManager.Instance.Get(key));
                return;
            }

            if (LocalizationKeyCatalog.TryGetEntry(key, out LocalizationCatalogEntry entry)
                && !string.IsNullOrEmpty(entry.ZhCn))
            {
                EditorGUILayout.LabelField("Preview", entry.ZhCn);
                return;
            }

            EditorGUILayout.LabelField("Preview", "(Play Mode 或打表后预览)");
        }
    }
}
