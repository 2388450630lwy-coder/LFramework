using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorMaterialSetVector4))]
    [CanEditMultipleObjects]
    public class UIAnimatorMaterialSetVector4Editor : UIAnimatorEditor
    {
        private string[] names = { "X", "Y", "Z", "W" };

        private UIAnimatorMaterialSetVector4 materialSetVector4;

        protected override string GetCurveName(int curveIndex)
        {
            return names[curveIndex];
        }

        protected override void FetchProperties()
        {
            base.FetchProperties();
            materialSetVector4 = target as UIAnimatorMaterialSetVector4;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUIStyle splitStyle_MidPix = new GUIStyle();
            splitStyle_MidPix.fixedHeight = 10;
            GUIStyle splitStyle_SmallPix = new GUIStyle();
            splitStyle_SmallPix.fixedHeight = 2;
            GUILayout.BeginHorizontal();
            GUILayout.Label("ShaderProperty");
            bool showList = EditorGUILayout.DropdownButton(new GUIContent(string.IsNullOrEmpty(materialSetVector4.PropertyDisplayName) ? "点击选择" : materialSetVector4.PropertyDisplayName), FocusType.Passive);
            if (showList)
                PropertyList(UnityEngine.Rendering.ShaderPropertyType.Vector);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            // 初始位置
            GUILayout.BeginVertical();
            GUILayout.Label("Initial ");
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            materialSetVector4.InitValue.x = EditorGUILayout.FloatField(materialSetVector4.InitValue.x);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            materialSetVector4.InitValue.y = EditorGUILayout.FloatField(materialSetVector4.InitValue.y);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            materialSetVector4.InitValue.z = EditorGUILayout.FloatField(materialSetVector4.InitValue.z);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("W", GUILayout.Width(20));
            materialSetVector4.InitValue.w = EditorGUILayout.FloatField(materialSetVector4.InitValue.w);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(20);
            GUILayout.BeginVertical();
            GUILayout.Label("Target");
            // 分隔线
            GUILayout.BeginHorizontal(splitStyle_SmallPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", GUILayout.Width(20));
            materialSetVector4.TargetValue.x = EditorGUILayout.FloatField(materialSetVector4.TargetValue.x);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Y", GUILayout.Width(20));
            materialSetVector4.TargetValue.y = EditorGUILayout.FloatField(materialSetVector4.TargetValue.y);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Z", GUILayout.Width(20));
            materialSetVector4.TargetValue.z = EditorGUILayout.FloatField(materialSetVector4.TargetValue.z);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("W", GUILayout.Width(20));
            materialSetVector4.TargetValue.w = EditorGUILayout.FloatField(materialSetVector4.TargetValue.w);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 画缩放结果
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(splitStyle_MidPix);
            GUILayout.Space(20);
            GUILayout.EndHorizontal();
            GUILayout.Box(GUIContent.none, GUILayout.Height(1f), GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField("注意1: Target只能是带有Image组件的物体；该组件目前只支持UGUI", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            EditorGUILayout.LabelField("注意2: 非运行时无法预览", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            if (GUI.changed)
            {
                if (aniTarget == null || aniTarget.objectReferenceValue == null)
                {
                    materialSetVector4.PropertyName = string.Empty;
                    materialSetVector4.PropertyDisplayName = string.Empty;
                }
            }
        }

        private void PropertyList(UnityEngine.Rendering.ShaderPropertyType propType)
        {
            if (aniTarget != null && aniTarget.objectReferenceValue != null)
            {
                GameObject targetObj = aniTarget.objectReferenceValue as GameObject;
                Graphic graphic = targetObj.GetComponent<Graphic>();
                List<MaterialProperty> propertys = UIAnimatorEditorUtility.GetGraphicMaterialProperty(graphic, propType);
                UIAnimatorEditorUtility.ShowMaterialPropertyMenu(propertys, materialSetVector4.PropertyDisplayName, property =>
                {
                    materialSetVector4.PropertyName = property.name;
                    materialSetVector4.PropertyDisplayName = property.displayName;
                    materialSetVector4.InitValue = graphic.material.GetVector(property.name);
                    materialSetVector4.TargetValue = graphic.material.GetVector(property.name);
                });
            }
        }
    }
}
