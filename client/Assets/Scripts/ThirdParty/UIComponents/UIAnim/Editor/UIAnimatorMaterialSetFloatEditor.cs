using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorMaterialSetFloat))]
    [CanEditMultipleObjects]
    public class UIAnimatorMaterialSetFloatEditor : UIAnimatorEditor
    {
        private UIAnimatorMaterialSetFloat uiAnimatorMaterialSetFloat;

        protected override string GetCurveName(int curveIndex)
        {
            return "Value";
        }

        private SerializedProperty initValue, targetValue;

        protected override void FetchProperties()
        {
            base.FetchProperties();
            initValue = serializedObject.FindProperty("InitValue");
            targetValue = serializedObject.FindProperty("TargetValue");
            uiAnimatorMaterialSetFloat = target as UIAnimatorMaterialSetFloat;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUILayout.BeginHorizontal();
            GUILayout.Label("ShaderProperty");
            bool showList = EditorGUILayout.DropdownButton(new GUIContent(string.IsNullOrEmpty(uiAnimatorMaterialSetFloat.PropertyDisplayName) ? "点击选择" : uiAnimatorMaterialSetFloat.PropertyDisplayName), FocusType.Passive);
            if (showList)
                ShowFloatPropertyList();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Init Value");
            GUILayout.Label("Target Value");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(initValue, GUIContent.none, GUILayout.MinWidth(30));
            EditorGUILayout.PropertyField(targetValue, GUIContent.none, GUILayout.MinWidth(30));
            GUILayout.EndHorizontal();
            GUILayout.Box(GUIContent.none, GUILayout.Height(1f), GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField("注意1: Target只能是带有Image组件的物体；该组件目前只支持UGUI", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            EditorGUILayout.LabelField("注意2: 非运行时无法预览", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            if (GUI.changed)
            {
                if (aniTarget == null || aniTarget.objectReferenceValue == null)
                {
                    uiAnimatorMaterialSetFloat.PropertyName = string.Empty;
                    uiAnimatorMaterialSetFloat.PropertyDisplayName = string.Empty;
                }
            }
        }

        private void ShowFloatPropertyList()
        {
            if (aniTarget != null && aniTarget.objectReferenceValue != null)
            {
                GameObject targetObj = aniTarget.objectReferenceValue as GameObject;
                Graphic ima = targetObj.GetComponent<Graphic>();
                List<MaterialProperty> floatProperty = UIAnimatorEditorUtility.GetGraphicMaterialProperty(ima, UnityEngine.Rendering.ShaderPropertyType.Float, UnityEngine.Rendering.ShaderPropertyType.Range);
                UIAnimatorEditorUtility.ShowMaterialPropertyMenu(floatProperty, uiAnimatorMaterialSetFloat.PropertyDisplayName, property =>
                {
                    uiAnimatorMaterialSetFloat.PropertyName = property.name;
                    uiAnimatorMaterialSetFloat.PropertyDisplayName = property.displayName;
                    uiAnimatorMaterialSetFloat.InitValue = ima.material.GetFloat(property.name);
                    uiAnimatorMaterialSetFloat.TargetValue = ima.material.GetFloat(property.name);
                });
            }
        }
    }
}
