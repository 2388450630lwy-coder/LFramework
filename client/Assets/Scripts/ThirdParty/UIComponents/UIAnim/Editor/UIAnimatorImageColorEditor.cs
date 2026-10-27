using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorImageColor), true)]
    [CanEditMultipleObjects]
    public class UIAnimatorImageColorEditor : UIAnimatorEditor
    {
        protected override string GetCurveName(int curveIndex)
        {
            return "ImageColor";
        }

        private SerializedProperty colorGradient;

        private UIAnimatorImageColor animatorImageColor;

        private Vector3 relativePos;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            colorGradient = serializedObject.FindProperty("ColorGradient");
            animatorImageColor = target as UIAnimatorImageColor;
        }
        void OnDisable()
        {
            if (animatorImageColor)
            {
                ((UIAnimator)animatorImageColor).EmpReset();
            }
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            EditorGUILayout.PropertyField(colorGradient, true, null);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }
    }
}
