using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;

using UnityEditor.UI;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIToggleAuto))]

    public class UIToggleAutoEditor : ToggleEditor

    {



        private UIToggleAuto m_ToggleAuto;

        private SerializedProperty m_Off;



        protected override void OnEnable()

        {

            base.OnEnable();



            m_ToggleAuto = target as UIToggleAuto;

            m_Off = serializedObject.FindProperty("off");

        }



        public override void OnInspectorGUI()

        {

            base.OnInspectorGUI();

            serializedObject.Update();

            EditorGUILayout.PropertyField(m_Off);

            if (m_ToggleAuto.off != null)

                m_ToggleAuto.off.gameObject.SetActive(!m_ToggleAuto.isOn);

            serializedObject.ApplyModifiedProperties();

        }

    }

}