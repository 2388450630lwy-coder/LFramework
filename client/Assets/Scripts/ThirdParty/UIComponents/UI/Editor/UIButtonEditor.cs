using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

namespace UIComponents.Editor
{
    [CustomEditor(typeof(UIButton))]
    public class UIButtonEditor : ButtonEditor
    {
        private SerializedProperty _clickCooldown;
        private SerializedProperty _enableClickAnimation;
        private SerializedProperty _clickAnimationScale;
        private SerializedProperty _clickAnimationDuration;
        private SerializedProperty _isLongPress;
        private SerializedProperty _onLongPress;
        private SerializedProperty _longPressDuration;
        private SerializedProperty _onPressDown;
        private SerializedProperty _onPressUp;

        protected override void OnEnable()
        {
            base.OnEnable();
            _clickCooldown = serializedObject.FindProperty("_clickCooldown");
            _enableClickAnimation = serializedObject.FindProperty("_enableClickAnimation");
            _clickAnimationScale = serializedObject.FindProperty("_clickAnimationScale");
            _clickAnimationDuration = serializedObject.FindProperty("_clickAnimationDuration");
            _isLongPress = serializedObject.FindProperty("isLongPress");
            _onLongPress = serializedObject.FindProperty("onLongPress");
            _longPressDuration = serializedObject.FindProperty("LongPressDuration");
            _onPressDown = serializedObject.FindProperty("onPressDown");
            _onPressUp = serializedObject.FindProperty("onPressUp");
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("UIButton", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_clickCooldown);
            EditorGUILayout.PropertyField(_enableClickAnimation);
            EditorGUILayout.PropertyField(_clickAnimationScale);
            EditorGUILayout.PropertyField(_clickAnimationDuration);
            EditorGUILayout.PropertyField(_isLongPress);
            EditorGUILayout.PropertyField(_longPressDuration);
            EditorGUILayout.PropertyField(_onLongPress);
            EditorGUILayout.PropertyField(_onPressDown);
            EditorGUILayout.PropertyField(_onPressUp);
            serializedObject.ApplyModifiedProperties();
        }
    }
}
