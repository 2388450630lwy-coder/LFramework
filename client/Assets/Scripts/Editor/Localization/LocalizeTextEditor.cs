using Game.Core;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Editor.Localization
{
    [CustomEditor(typeof(LocalizeText))]
    public sealed class LocalizeTextEditor : UnityEditor.Editor
    {
        SerializedProperty _idProperty;
        AdvancedDropdownState _dropdownState = new();

        void OnEnable()
        {
            _idProperty = serializedObject.FindProperty("_id");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            DrawIdSelector();

            int currentId = _idProperty.intValue;
            if (currentId > 0 && !LocalizationKeyCatalog.TryGetEntry(currentId, out _))
                EditorGUILayout.HelpBox($"当前 id 不在表中: {currentId}", MessageType.Warning);

            DrawPreview(currentId);
            serializedObject.ApplyModifiedProperties();
        }

        void DrawIdSelector()
        {
            int currentId = _idProperty.intValue;
            string buttonLabel = GetButtonLabel(currentId);

            Rect controlRect = EditorGUILayout.GetControlRect();
            EditorGUI.PrefixLabel(controlRect, new GUIContent("Id"));

            Rect buttonRect = controlRect;
            buttonRect.xMin += EditorGUIUtility.labelWidth;

            if (!EditorGUI.DropdownButton(buttonRect, new GUIContent(buttonLabel), FocusType.Keyboard))
                return;

            var dropdown = new LocalizationKeyDropdown(_dropdownState, LocalizationKeyCatalog.GetEntries(), selectedId =>
            {
                _idProperty.intValue = selectedId;
                _idProperty.serializedObject.ApplyModifiedProperties();
            });
            dropdown.Show(buttonRect);
        }

        static string GetButtonLabel(int currentId)
        {
            if (currentId <= 0)
                return "(无)";

            if (LocalizationKeyCatalog.TryGetEntry(currentId, out LocalizationCatalogEntry entry))
                return entry.GetDisplayLabel();

            return $"#{currentId} (不在表中)";
        }

        static void DrawPreview(int id)
        {
            if (id <= 0)
                return;

            if (Application.isPlaying && LocalizationManager.TryGetInstance(out LocalizationManager manager))
            {
                EditorGUILayout.LabelField("Preview", manager.Get(id));
                return;
            }

            if (LocalizationKeyCatalog.TryGetEntry(id, out LocalizationCatalogEntry entry) && !string.IsNullOrEmpty(entry.ZhCn))
            {
                EditorGUILayout.LabelField("Preview", entry.ZhCn);
                return;
            }

            EditorGUILayout.LabelField("Preview", "(Play Mode 或打表后预览)");
        }
    }
}
