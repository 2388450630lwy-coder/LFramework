using System;

using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;

using UnityEditor.UI;

using System.IO;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIImage))]

    public class UIImageEditor : ImageEditor

    {

        private UIImage uiImage;

        private SerializedProperty m_DynamicPath;

        private SerializedProperty m_DynamicEnum;

        private SerializedProperty m_StackIcon;

        private SerializedProperty m_EditorPath;

        protected override void OnEnable()

        {

            base.OnEnable();

            uiImage = target as UIImage;



            m_DynamicPath = serializedObject.FindProperty("dynamicPath");

            m_DynamicEnum = serializedObject.FindProperty("dynamicType");

            m_EditorPath = serializedObject.FindProperty("editorPath");

            m_StackIcon = serializedObject.FindProperty("isStackSubIcon");

        }



        public override void OnInspectorGUI()

        {

            base.OnInspectorGUI(); 

            serializedObject.Update();



            EditorGUILayout.PropertyField(m_DynamicEnum);

            EditorGUILayout.PropertyField(m_StackIcon);



            var curSprite = uiImage.sprite;



            if (curSprite)

            {

                var assetPath = AssetDatabase.GetAssetPath(curSprite);

                switch ((UIImage.DynamicType)m_DynamicEnum.enumValueIndex)

                {

                    case UIImage.DynamicType.Localize:

                        if (assetPath.Contains("Translation_"))

                        {

                            m_EditorPath.stringValue = assetPath.Replace("Assets/Arts/", "");

                            m_DynamicPath.stringValue = UIUtility.ConvertLocalizePath(m_EditorPath.stringValue);

                        }

                        else

                        {

                            m_DynamicEnum.enumValueIndex = (int)UIImage.DynamicType.None;

                            EditorUtility.DisplayDialog("错误", "多语言图片路径错误", "确定");

                        }

                        GUI.enabled = false;

                        EditorGUILayout.PropertyField(m_DynamicPath);

                        GUI.enabled = true;

                        break;

                    case UIImage.DynamicType.Dynamic:

                        if (!assetPath.Contains("Translation_"))

                        {

                            m_EditorPath.stringValue = assetPath.Replace("Assets/Arts/", "");

                            m_DynamicPath.stringValue = m_EditorPath.stringValue;

                        }

                        GUI.enabled = false;

                        EditorGUILayout.PropertyField(m_DynamicPath);

                        GUI.enabled = true;

                        break;

                    default:

                        m_DynamicPath.stringValue = string.Empty;

                        m_EditorPath.stringValue = string.Empty;

                        break;

                }

            }



            serializedObject.ApplyModifiedProperties();

        }

    }

}