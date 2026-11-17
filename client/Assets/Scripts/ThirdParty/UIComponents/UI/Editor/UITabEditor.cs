using UnityEditor;
using UnityEditor.EventSystems;
using UnityEngine;

namespace UIComponents.Editor
{
    [CustomEditor(typeof(UITab))]
    public class UITabEditor : EventTriggerEditor
    {
        private SerializedProperty _activeTypeProperty;
        private SerializedProperty _onTransArrProperty;
        private SerializedProperty _offTransArrProperty;
        private SerializedProperty _contentRootProperty;

        protected override void OnEnable()
        {
            base.OnEnable();

            _activeTypeProperty = serializedObject.FindProperty("activeType");
            _onTransArrProperty = serializedObject.FindProperty("onTransArr");
            _offTransArrProperty = serializedObject.FindProperty("offTransArr");
            _contentRootProperty = serializedObject.FindProperty("contentRoot");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.PropertyField(_activeTypeProperty);
            EditorGUILayout.PropertyField(_onTransArrProperty, true);
            EditorGUILayout.PropertyField(_offTransArrProperty, true);
            EditorGUILayout.PropertyField(_contentRootProperty);

            if (EditorGUI.EndChangeCheck())
                serializedObject.ApplyModifiedProperties();

            base.OnInspectorGUI();
        }
    }
}