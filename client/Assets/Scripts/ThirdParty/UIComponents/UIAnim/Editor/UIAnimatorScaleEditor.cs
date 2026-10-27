using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorScale))]
    [CanEditMultipleObjects]
    public class UIAnimatorScaleEditor : UIAnimatorEditor
    {
        private string[] names = { "X", "Y", "Z" };

        private UIAnimatorScale uiAnimator;

        private Vector3 initialScale;

        private Vector3 targetScale;

        protected override string GetCurveName(int curveIndex)
        {
            return names[curveIndex];
        }

        protected override void FetchProperties()
        {
            base.FetchProperties();
            uiAnimator = target as UIAnimatorScale;
            initialScale = uiAnimator.InitialScale;
            targetScale = uiAnimator.TargetScale;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUIStyle splitStyle_MidPix = new GUIStyle();
            splitStyle_MidPix.fixedHeight = 10;
            GUIStyle splitStyle_SmallPix = new GUIStyle();
            splitStyle_SmallPix.fixedHeight = 2;
            // 开始画缩放
            GUILayout.BeginHorizontal();
            // 初始位置
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Scale");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                uiAnimator.InitialScale = uiAnimator.Target.transform.localScale;
                initialScale = uiAnimator.InitialScale;
                serializedObject.Update();
            }
            GUILayout.EndHorizontal();
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // X
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            initialScale.x = EditorGUILayout.FloatField(initialScale.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            initialScale.y = EditorGUILayout.FloatField(initialScale.y);
            GUILayout.EndHorizontal();
            // Z
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            initialScale.z = EditorGUILayout.FloatField(initialScale.z);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 空白
            GUILayout.Space(20);
            // 目标缩放
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Scale");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                uiAnimator.TargetScale = uiAnimator.Target.transform.localScale;
                targetScale = uiAnimator.TargetScale;
                serializedObject.Update();
            }
            GUILayout.EndHorizontal();
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // X
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            targetScale.x = EditorGUILayout.FloatField(targetScale.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            targetScale.y = EditorGUILayout.FloatField(targetScale.y);
            GUILayout.EndHorizontal();
            // Z
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            targetScale.z = EditorGUILayout.FloatField(targetScale.z);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 画缩放结果
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_MidPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            if (GUI.changed)
            {
                uiAnimator.InitialScale = initialScale;
                uiAnimator.TargetScale = targetScale;
            }
        }
    }
}
