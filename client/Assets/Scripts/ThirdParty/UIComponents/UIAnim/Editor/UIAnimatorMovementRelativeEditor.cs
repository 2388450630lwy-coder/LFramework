using UnityEngine;
using UnityEditor;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorMovementRelative), true)]
    [CanEditMultipleObjects]
    public class UIRelativeMovementAnimatorEditor : UIAnimatorEditor
    {
        private string[] names = { "X", "Y", "Z" };

        protected override string GetCurveName(int curveIndex)
        {
            return names[curveIndex];
        }

        private SerializedProperty m_CurrentPosAsTarget, m_InitialPosition, m_IsFinishResetPos;

        private UIAnimatorMovementRelative uiRelativeMoveAnimation;

        private Vector3 relativePos;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            m_CurrentPosAsTarget = serializedObject.FindProperty("CurrentPosAsTarget");
            m_InitialPosition = serializedObject.FindProperty("InitialPosition");
            m_IsFinishResetPos = serializedObject.FindProperty("IsFinishResetPos");
            uiRelativeMoveAnimation = target as UIAnimatorMovementRelative;
        }
        void OnDisable()
        {
            if (uiRelativeMoveAnimation)
            {
                ((UIAnimator)uiRelativeMoveAnimation).EmpReset();
            }
        }

        protected override void Inspect()
        {
            base.Inspect();
            if (uiRelativeMoveAnimation.NeedLockEditor)
            {
                GUI.enabled = false;
            }
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("当前位置作为目标位置");
            EditorGUILayout.PropertyField(m_CurrentPosAsTarget, GUIContent.none);
            EditorGUILayout.EndHorizontal();
            string offsetTitle = "目标位置偏移";
            if (uiRelativeMoveAnimation.CurrentPosAsTarget)
            {
                offsetTitle = "初始位置偏移";
            }
            uiRelativeMoveAnimation.RelativePosition = EditorGUILayout.Vector3Field(offsetTitle, uiRelativeMoveAnimation.RelativePosition);
            if (relativePos != uiRelativeMoveAnimation.RelativePosition && !uiRelativeMoveAnimation.NeedLockEditor)
            {
                relativePos = uiRelativeMoveAnimation.RelativePosition;
                // uiRelativeMoveAnimation.RecordPostions();
            }
            GUI.enabled = false;
            EditorGUILayout.PropertyField(m_InitialPosition);
            GUI.enabled = true;
            if (!uiRelativeMoveAnimation.CurrentPosAsTarget)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("播完重置回初始位置（运行时）");
                EditorGUILayout.PropertyField(m_IsFinishResetPos, GUIContent.none);
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("刷新相对位置"))
            {
                uiRelativeMoveAnimation.RecordPostions();
            }
/*            // 换到Trigger中去记录点
            if (!uiRelativeMoveAnimation.IsPlaying() && !uiRelativeMoveAnimation.NeedLockEditor)
            {
                uiRelativeMoveAnimation.RecordPostions();
            }*/
        }
    }
}
