using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorAlpha), true)]
    [CanEditMultipleObjects]
    public class UIAnimatorAlphaEditor : UIAnimatorEditor
    {
        protected override string GetCurveName(int curveIndex)
        {
            return "Alpha";
        }

        private SerializedProperty initialAlpha, targetAlpha;

        private UIAnimatorAlpha animatorAlpha;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            initialAlpha = serializedObject.FindProperty("InitAlpha");
            targetAlpha = serializedObject.FindProperty("TargetAlpha");
            animatorAlpha = target as UIAnimatorAlpha;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Alpha");
            animatorAlpha.useSelfAlpha = GUILayout.Toggle(animatorAlpha.useSelfAlpha, new GUIContent("UseSelfAlpha", "Use current alpha on this object."));
            GUILayout.EndHorizontal();
            if (!animatorAlpha.useSelfAlpha)
                EditorGUILayout.PropertyField(initialAlpha, GUIContent.none, GUILayout.MinWidth(30));
            else
            {
                GUI.enabled = false;
                EditorGUILayout.LabelField("UseSelfAlpha", GUI.skin.textField);
                GUI.enabled = true;
            }
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            GUILayout.Label("Target Alpha");
            EditorGUILayout.PropertyField(targetAlpha, GUIContent.none, GUILayout.MinWidth(30));
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }
    }
}
