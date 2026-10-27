using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorSetEnable), true)]
    [CanEditMultipleObjects]
    public class UIEnableAnimatorEditor : UIAnimatorEditor
    {
        protected override string GetCurveName(int curveIndex)
        {
            return new string[] { "Enable" }[curveIndex];
        }

        private SerializedProperty initEnable, targetEnable;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            initEnable = serializedObject.FindProperty("initEnable");
            targetEnable = serializedObject.FindProperty("targetEnable");
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Enable");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(initEnable, GUIContent.none, GUILayout.MinWidth(30));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Enable");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(targetEnable, GUIContent.none, GUILayout.MinWidth(30));
            GUILayout.EndHorizontal();
        }
    }
}
