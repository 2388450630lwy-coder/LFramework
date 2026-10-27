using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UICommonUITips), true)]

    [CanEditMultipleObjects]

    public class UICommonUITipsEditor : UnityEditor.Editor

    {

        private UICommonUITips uiCommonUITips;

        private TipsType selectTipsTypeMid;

        private SerializedProperty m_TipsId;

        private SerializedProperty m_UITipsAnchor;

        private SerializedProperty m_OffsetVect;

        void OnEnable()

        {

            uiCommonUITips = target as UICommonUITips;

            m_TipsId = serializedObject.FindProperty("TipsId");

            m_UITipsAnchor = serializedObject.FindProperty("UITipsAnchor");

            m_OffsetVect = serializedObject.FindProperty("OffsetVect");

            selectTipsTypeMid = uiCommonUITips.UITipsType;

        }



        public override void OnInspectorGUI()

        {

            base.OnInspectorGUI();



            EditorGUILayout.PropertyField(m_TipsId, new GUIContent("TipsId"));

            selectTipsTypeMid = (TipsType)EditorGUILayout.EnumPopup("TipsType", selectTipsTypeMid);

            if (selectTipsTypeMid != uiCommonUITips.UITipsType)

            {

                uiCommonUITips.UITipsType = selectTipsTypeMid;

            }

            if (uiCommonUITips.UITipsType == TipsType.Float)

            {

                EditorGUILayout.PropertyField(m_UITipsAnchor, new GUIContent("TipsAnchor"));

            }

            EditorGUILayout.PropertyField(m_OffsetVect, new GUIContent("OffsetVect"));

            serializedObject.ApplyModifiedProperties();

        }

    }

}