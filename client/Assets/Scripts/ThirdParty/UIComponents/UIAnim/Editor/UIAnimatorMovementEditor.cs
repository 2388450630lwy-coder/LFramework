using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorMovement), true)]
    [CanEditMultipleObjects]
    public class UIAnimatorMovementEditor : UIAnimatorEditor
    {
        private string[] names = { "X", "Y", "Z" };

        private UIAnimatorMovement uiAnimator;

        private Vector3 initialPos;

        private Vector3 targetPos;

        protected override string GetCurveName(int curveIndex)
        {
            return names[curveIndex];
        }

        private SerializedProperty useWorld, includeZ;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            uiAnimator = target as UIAnimatorMovement;
            initialPos = uiAnimator.InitialPosition;
            targetPos = uiAnimator.TargetPosition;
            useWorld = serializedObject.FindProperty("UseWorldSpacePosition");
            includeZ = serializedObject.FindProperty("IncludeZ");
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUIStyle splitStyle_MidPix = new GUIStyle();
            splitStyle_MidPix.fixedHeight = 10;
            GUIStyle splitStyle_SmallPix = new GUIStyle();
            splitStyle_SmallPix.fixedHeight = 2;
            // 开始画坐标
            GUILayout.BeginHorizontal();
            // 初始位置
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Position");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                if (uiAnimator.UseWorldSpacePosition)
                    Vector3X.Copy(ref uiAnimator.InitialPosition, uiAnimator.Target.transform.position, uiAnimator.IncludeZ);
                else
                    Vector3X.Copy(ref uiAnimator.InitialPosition, uiAnimator.Target.transform.localPosition, uiAnimator.IncludeZ);
                serializedObject.Update();
                initialPos = uiAnimator.InitialPosition;
            }
            GUILayout.EndHorizontal();
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // X
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            initialPos.x = EditorGUILayout.FloatField(initialPos.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            initialPos.y = EditorGUILayout.FloatField(initialPos.y);
            GUILayout.EndHorizontal();
            // Z
            if (uiAnimator.IncludeZ)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Z", GUILayout.Width(20));
                initialPos.z = EditorGUILayout.FloatField(initialPos.z);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            // 空白
            GUILayout.Space(20);
            // 目标位置
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Position");
            if (GUILayout.Button("#", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                if (uiAnimator.UseWorldSpacePosition)
                    Vector3X.Copy(ref uiAnimator.TargetPosition, uiAnimator.Target.transform.position, uiAnimator.IncludeZ);
                else
                    Vector3X.Copy(ref uiAnimator.TargetPosition, uiAnimator.Target.transform.localPosition, uiAnimator.IncludeZ);
                serializedObject.Update();
                targetPos = uiAnimator.TargetPosition;
            }
            GUILayout.EndHorizontal();
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            // X
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            targetPos.x = EditorGUILayout.FloatField(targetPos.x);
            GUILayout.EndHorizontal();
            // Y
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            targetPos.y = EditorGUILayout.FloatField(targetPos.y);
            GUILayout.EndHorizontal();
            // Z
            if (uiAnimator.IncludeZ)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Z", GUILayout.Width(20));
                targetPos.z = EditorGUILayout.FloatField(targetPos.z);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            // 画坐标结果
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_MidPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            EditorGUILayout.PropertyField(useWorld);
            EditorGUILayout.PropertyField(includeZ);
            if (GUI.changed)
            {
                uiAnimator.InitialPosition = initialPos;
                uiAnimator.TargetPosition = targetPos;
            }
        }
    }
}
