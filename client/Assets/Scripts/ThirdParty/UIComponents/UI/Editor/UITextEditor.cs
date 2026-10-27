using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIText))]

    public class FPTextEditor : UnityEditor.UI.TextEditor

    {

        private UIText uiText;

        SerializedProperty m_TranslateID;

        SerializedProperty m_DynamicType;

        SerializedProperty m_dynamicFontPath;



        protected override void OnEnable()

        {

            base.OnEnable();

            uiText = target as UIText;

            m_TranslateID = serializedObject.FindProperty("TranslateID");

            m_DynamicType = serializedObject.FindProperty("dynamicType");

            m_dynamicFontPath = serializedObject.FindProperty("dynamicFontPath");

        }



        public override void OnInspectorGUI()

        {

            base.OnInspectorGUI();

            GUILayout.Box(GUIContent.none, GUILayout.ExpandWidth(true), GUILayout.Height(2f));



            serializedObject.Update();



            EditorGUILayout.PropertyField(m_DynamicType);



            Font font = uiText.font;



            if (font != null)

            {

                if (m_DynamicType.intValue == (int)UIText.DynamicType.Localize)

                {

                    if(!uiText.IsUseUnityDefaultFont)

                    {

                        string fontPath = AssetDatabase.GetAssetPath(font);



                        if (fontPath.Contains("Translation_"))

                        {

                            m_dynamicFontPath.stringValue = UIUtility.ConvertLocalizePath(fontPath.Replace("Assets/Arts/", ""));

                        }

                        else

                        {

                            m_DynamicType.intValue = (int)UIText.DynamicType.None;

                            EditorUtility.DisplayDialog("错误", "当前选择的不是多语言字体", "确定");

                        }

                    }



               

                    EditorGUILayout.PropertyField(m_TranslateID);

                    GUI.enabled = false;

                    EditorGUILayout.PropertyField(m_dynamicFontPath);

                    GUI.enabled = true;

                }



                else

                {

                    m_dynamicFontPath.stringValue = string.Empty;

                }



            }



            serializedObject.ApplyModifiedProperties();

        }

    }

}