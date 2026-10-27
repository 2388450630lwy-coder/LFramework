using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System;

namespace UIComponents.UIAnim.Editor
{
    public class UIAnimatorEditorUtility
    {
        public static List<MaterialProperty> GetGraphicMaterialProperty(Graphic graphic, params UnityEngine.Rendering.ShaderPropertyType[] propTypes)
        {
            List<MaterialProperty> propertys = new List<MaterialProperty>();
            if (graphic != null && graphic.material != null)
            {
                MaterialProperty[] materialProperties = MaterialEditor.GetMaterialProperties(new UnityEngine.Object[] { graphic.material });
                foreach (var item in materialProperties)
                {
                    foreach (var type in propTypes)
                    {
                        if (type == item.propertyType)
                        {
                            propertys.Add(item);
                            break;
                        }
                    }
                }
            }
            return propertys;
        }

        public static List<MaterialProperty> GetImageMaterialProperty( Image ima, params UnityEngine.Rendering.ShaderPropertyType[] propTypes )
        {
            return GetGraphicMaterialProperty(ima, propTypes);
        }

        public static void ShowMaterialPropertyMenu(List<MaterialProperty> properties, string disPlayName, Action<MaterialProperty> selectCallBack)
        {
            GenericMenu menu = new GenericMenu();
            if (properties.Count > 0)
            {
                foreach (var item in properties)
                {
                    if (item == null)
                        continue;
                    menu.AddItem(new GUIContent(item.displayName), disPlayName == item.displayName, () =>
                    {
                        selectCallBack?.Invoke(item);
                    });
                }
            }
            else
            {
                menu.AddItem(new GUIContent("None"), false, null);
            }
            menu.ShowAsContext();
        }
    }
}
