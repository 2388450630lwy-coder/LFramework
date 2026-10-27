using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimatorMaterialSetColor))]
    [CanEditMultipleObjects]
    public  class UIAnimatorMateriaSetColorEditor : UIAnimatorEditor
    {
        private string[] names = { "R", "G", "B","A"};

        private UIAnimatorMaterialSetColor uiAnimatorMaterialSetColor;

        [ColorUsage(true,true)]
        private Color initColor;

        [ColorUsage(true, true)]
        private Color targetColor;

        protected override string GetCurveName(int curveIndex)
        {
            return names[curveIndex];
        }

        protected override void FetchProperties()
        {
            base.FetchProperties();
            uiAnimatorMaterialSetColor = target as UIAnimatorMaterialSetColor;
            initColor = uiAnimatorMaterialSetColor.InitColor;
            targetColor = uiAnimatorMaterialSetColor.TargetColor;
        }

        protected override void Inspect()
        {
            base.Inspect();
            GUILayout.BeginHorizontal();
            GUILayout.Label("ShaderProperty");
            bool showList = EditorGUILayout.DropdownButton(new GUIContent(string.IsNullOrEmpty(uiAnimatorMaterialSetColor.PropertyDisplayName) ? "点击选择" : uiAnimatorMaterialSetColor.PropertyDisplayName), FocusType.Passive);
            if (showList)
                PropertyList(UnityEngine.Rendering.ShaderPropertyType.Color);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("HDR", GUILayout.Width(40f)) ;
            uiAnimatorMaterialSetColor.hdr = EditorGUILayout.Toggle(uiAnimatorMaterialSetColor.hdr,GUILayout.Width(40f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            // 初始位置
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Initial Color");
            //通过颜色面板获取
            EditorGUI.BeginChangeCheck();
            if(uiAnimatorMaterialSetColor.hdr)
                initColor = EditorGUILayout.ColorField(GUIContent.none, initColor,true, true, true, GUILayout.Width(40f));
            else
                initColor = EditorGUILayout.ColorField(initColor, GUILayout.Width(40f));
            if (EditorGUI.EndChangeCheck())
            {
                uiAnimatorMaterialSetColor.InitColor = initColor;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(20);
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Color");
            //通过颜色面板获取
            EditorGUI.BeginChangeCheck();
            if (uiAnimatorMaterialSetColor.hdr)
                targetColor = EditorGUILayout.ColorField(GUIContent.none,targetColor,true, true, true, GUILayout.Width(40f));
            else
                targetColor = EditorGUILayout.ColorField(targetColor, GUILayout.Width(40f));
            if (EditorGUI.EndChangeCheck())
            {
                uiAnimatorMaterialSetColor.TargetColor = targetColor;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            // 画缩放结果
            GUILayout.EndHorizontal();
            GUILayout.Box(GUIContent.none, GUILayout.Height(1f), GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField("注意1: Target只能是带有Image组件的物体；该组件目前只支持UGUI", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            EditorGUILayout.LabelField("注意2: 非运行时无法预览", new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
            if (GUI.changed)
            {
                if (aniTarget == null || aniTarget.objectReferenceValue == null)
                {
                    uiAnimatorMaterialSetColor.PropertyName = string.Empty;
                    uiAnimatorMaterialSetColor.PropertyDisplayName = string.Empty;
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
                UIAnimatorEditorUtility.ShowMaterialPropertyMenu(propertys, uiAnimatorMaterialSetColor.PropertyDisplayName, property =>
                {
                    uiAnimatorMaterialSetColor.PropertyName = property.name;
                    uiAnimatorMaterialSetColor.PropertyDisplayName = property.displayName;
                    uiAnimatorMaterialSetColor.InitColor = graphic.material.GetColor(property.name);
                    uiAnimatorMaterialSetColor.TargetColor = graphic.material.GetColor(property.name);
                    initColor = uiAnimatorMaterialSetColor.InitColor;
                    targetColor = uiAnimatorMaterialSetColor.TargetColor;
                });
            }
        }
    }
}
