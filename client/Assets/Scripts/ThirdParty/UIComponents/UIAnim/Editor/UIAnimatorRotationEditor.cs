using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorRotation), true)]
    [CanEditMultipleObjects]
    public class UIAnimatorRotationEditor : UIAnimatorEditor
    {
        private string[] curveNames = { "X", "Y", "Z" };

        private UIAnimatorRotation uiAnimator;

        private Vector3 initialRotation;

        private Vector3 targetRotation;

        protected override string GetCurveName(int curveIndex)
        {
            return curveNames[curveIndex];
        }

        protected override void FetchProperties()
        {
            base.FetchProperties();
            uiAnimator = target as UIAnimatorRotation;
            initialRotation = uiAnimator.InitialRotation_Angle;
            targetRotation = uiAnimator.TargetRotation_Angle;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUIStyle splitStyle_MidPix = new GUIStyle();
            splitStyle_MidPix.fixedHeight = 10;
            GUIStyle splitStyle_SmallPix = new GUIStyle();
            splitStyle_SmallPix.fixedHeight = 2;
            // 开始画旋转
            GUILayout.BeginHorizontal();
            // 初始位置
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Rotation");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                uiAnimator.InitialRotation_Angle = uiAnimator.Target.transform.localRotation.eulerAngles;
                initialRotation = uiAnimator.InitialRotation_Angle;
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
            initialRotation.x = EditorGUILayout.FloatField(initialRotation.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            initialRotation.y = EditorGUILayout.FloatField(initialRotation.y);
            GUILayout.EndHorizontal();
            // Z 分隔线（UI 旋转主要是 Z）
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("提示:UI主要使用Z旋转");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // Z
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            initialRotation.z = EditorGUILayout.FloatField(initialRotation.z);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 空白
            GUILayout.Space(20);
            // 目标旋转
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Rotation");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                uiAnimator.TargetRotation_Angle = uiAnimator.Target.transform.localRotation.eulerAngles;
                targetRotation = uiAnimator.TargetRotation_Angle;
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
            targetRotation.x = EditorGUILayout.FloatField(targetRotation.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            targetRotation.y = EditorGUILayout.FloatField(targetRotation.y);
            GUILayout.EndHorizontal();
            // Z 分隔线（UI 旋转主要是 Z）
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(" ");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // Z
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            targetRotation.z = EditorGUILayout.FloatField(targetRotation.z);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 画旋转结果
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_MidPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            if (GUI.changed)
            {
                uiAnimator.InitialRotation_Angle = initialRotation;
                uiAnimator.TargetRotation_Angle = targetRotation;
            }
        }
    }
}
