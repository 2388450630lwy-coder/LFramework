using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEditor;

using UnityEditorInternal;

using System.IO;

using System.Text;

using UnityEngine.Rendering;



namespace UIComponentsShaderController.Editor

{

    public class ShaderControllerCreater : ScriptableWizard

    {

        [System.Serializable]

        public class BaseRecord 

        {

            public bool state;

            public string propertyName;

            public string displayName;

            public object value;

        }



        [System.Serializable]

        public class MaterialRecordState : BaseRecord

        {

            public ShaderPropertyType propType;

     

        }



        [System.Serializable]

        public class ShaderRecordState : BaseRecord

        {

            public int porpertyIndex;

            public ShaderPropertyType propType;

        }





        public List<Material> checkMaterials = new List<Material>();

        public Dictionary<Material, List<MaterialRecordState>> checkMaterialDic = new Dictionary<Material, List<MaterialRecordState>>();



        private ReorderableList mCheckMaterialList;







        public List<Shader> checkShaders = new List<Shader>();

        public Dictionary<Shader, List<ShaderRecordState>> checkshaderDic = new Dictionary<Shader, List<ShaderRecordState>>();

        private ReorderableList mCheckShaderList;



        [MenuItem("UIComponents/VX/Shader控制器导出")]

        public static void Open()

        {

            ScriptableWizard.DisplayWizard<ShaderControllerCreater>("导出Shader控制器", "导出");

        }







        private Shader shader;

        protected override bool DrawWizardGUI()

        {

       

            //if (mCheckMaterialList == null)

            //    SetupMaterialList();

            //if (mCheckMaterialList != null)

            //{

            //    mCheckMaterialList.DoLayoutList();

            //    DrawSelectMaterialProperty();

            //}



            if (mCheckShaderList == null)

                SetupShaderList();

            if (mCheckShaderList != null)

            {

                mCheckShaderList.DoLayoutList();

                DrawSelectShaderProperty();

            }



            return true;

        }





        private void OnWizardCreate()

        {

            //CreateControllerSripts();

            CreateControllerSripts2();

            

        }









        private void SetupShaderList()

        {

            mCheckShaderList = new ReorderableList(checkShaders, checkShaders.GetType(), true, true, true, true);

            mCheckShaderList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>

            {



                var temp = EditorGUI.ObjectField(rect, checkShaders[index], typeof(Shader), true) as Shader;

                if (temp != checkShaders[index])

                {

                    if (checkShaders[index] != null && checkshaderDic.ContainsKey(checkShaders[index]))

                    {

                        checkshaderDic.Remove(checkShaders[index]);

                    }

                   

                    checkShaders[index] = temp;

                    if (checkShaders[index] != null && !checkshaderDic.ContainsKey(checkShaders[index]))

                    {

                        checkshaderDic.Add(checkShaders[index], new List<ShaderRecordState>() { });

                    }

                }

            };



            mCheckShaderList.drawHeaderCallback = (rect) => { EditorGUI.LabelField(rect, "shader列表"); };



            mCheckShaderList.onAddCallback = (list) =>

            {

                checkShaders.Add(null);

            };



            mCheckShaderList.onRemoveCallback = (list) =>

            {

                var sahder = checkShaders[list.index];



                if (sahder != null && checkshaderDic.ContainsKey(sahder))

                    checkshaderDic.Remove(sahder);

                checkShaders.RemoveAt(list.index);

            };



        }





        private void DrawSelectShaderProperty()

        {

            if (mCheckShaderList != null && mCheckShaderList.index != -1)

            {

                if (mCheckShaderList.index > checkShaders.Count - 1)

                    return;

                var shader = checkShaders[mCheckShaderList.index];

                if (shader != null)

                {

                    if (!checkshaderDic.ContainsKey(shader))

                        checkshaderDic[shader] = new List<ShaderRecordState>();



                    if (checkshaderDic[shader] == null || checkshaderDic[shader].Count < 1)

                    {

                        checkshaderDic[shader] = InitShaderState(shader);

                    }

                    DrawMaterialRecordState(checkshaderDic[shader]);



                }

            }

        }







        private void SetupMaterialList()

        {

            mCheckMaterialList = new ReorderableList(checkMaterials, checkMaterials.GetType(), true, true, true, true);



            mCheckMaterialList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>

            {

                var element = checkMaterials[index];



               // EditorGUI.BeginChangeCheck();

                var temp = EditorGUI.ObjectField(rect, checkMaterials[index], typeof(Material), true) as Material;

                if (temp != checkMaterials[index])

                {

                    if(checkMaterials[index] != null && checkMaterialDic.ContainsKey(checkMaterials[index]))

                    {

                        checkMaterialDic.Remove(checkMaterials[index]);

                    }

                    checkMaterials[index] = temp;

                    if (checkMaterials[index] != null && !checkMaterialDic.ContainsKey(checkMaterials[index]))

                    {

                        checkMaterialDic.Add(checkMaterials[index], new List<MaterialRecordState>() { });

                    }

                }

            };



            mCheckMaterialList.drawHeaderCallback = (rect) => { EditorGUI.LabelField(rect, "材质列表"); };



            mCheckMaterialList.onAddCallback = (list) =>

            {

                 checkMaterials.Add(null);

            };



            mCheckMaterialList.onRemoveCallback = (list) =>

            {

                var material = checkMaterials[list.index];

                

                if (material != null && checkMaterialDic.ContainsKey(material))

                    checkMaterialDic.Remove(material);

                checkMaterials.RemoveAt(list.index);

            };





        }





        private void DrawSelectMaterialProperty()

        {

            if (mCheckMaterialList != null && mCheckMaterialList.index != -1)

            {

                if (mCheckMaterialList.index > checkMaterials.Count - 1)

                    return;

                var material = checkMaterials[mCheckMaterialList.index];

                if(material != null)

                {

                    if (!checkMaterialDic.ContainsKey(material))

                        checkMaterialDic[material] = new List<MaterialRecordState>();



                    if(checkMaterialDic[material] == null || checkMaterialDic[material].Count < 1)

                    {

                        checkMaterialDic[material] = InitMaterialState(material);

                    }

                    DrawMaterialRecordState(checkMaterialDic[material]);



                }

            }

        }



        Vector2 pos = Vector2.zero;

        private void DrawMaterialRecordState<T>(List<T> recordStates)  where T : BaseRecord

        {

            if (recordStates == null)

                return;



     

            Rect rect = GUILayoutUtility.GetRect(0f, 20, GUILayout.ExpandWidth(expand: true));

            if (Event.current.type == EventType.Repaint)

            {

                GUI.skin.FindStyle("RL Header").Draw(rect, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);

            }



            rect.width /= 3;

            EditorGUI.LabelField(rect, "属性选择");

            rect.x += rect.width;

            EditorGUI.LabelField(rect, "属性");

            rect.x += rect.width;

            EditorGUI.LabelField(rect, "类型");

            pos = EditorGUILayout.BeginScrollView(pos);

            for (int i = 0; i < recordStates.Count; i++)

            {

                EditorGUILayout.BeginHorizontal();

                recordStates[i].state = EditorGUILayout.Toggle(recordStates[i].state);

                EditorGUILayout.LabelField(new GUIContent(recordStates[i].displayName));

                EditorGUILayout.LabelField((recordStates[i] is MaterialRecordState) ?  (recordStates[i] as MaterialRecordState).propType.ToString() : (recordStates[i] as ShaderRecordState).propType.ToString());

                EditorGUILayout.EndHorizontal();

            }

     

            EditorGUILayout.EndScrollView();

        }





        private List<MaterialRecordState> InitMaterialState(Material material)

        {

            var result = new List<MaterialRecordState>();



            MaterialProperty[] materialProperties = MaterialEditor.GetMaterialProperties(new UnityEngine.Object[] { material });



            foreach (var item in materialProperties)

            {

                if (item.propertyFlags == ShaderPropertyFlags.HideInInspector)

                    continue;

                result.Add(new MaterialRecordState() { state = false, propertyName = item.name, displayName = item.displayName, propType = item.propertyType, value = GetDefaultValue(material,item.name, item.propertyType) }) ;

            }



            return result;

        }







        private List<ShaderRecordState> InitShaderState(Shader shader)

        {

            var result = new List<ShaderRecordState>();

            for(int i = 0; i < shader.GetPropertyCount(); i++)

            {

                if (shader.GetPropertyFlags(i) == ShaderPropertyFlags.HideInInspector)

                    continue;

                ShaderRecordState shaderRecordState = new ShaderRecordState();

                shaderRecordState.propertyName = shader.GetPropertyName(i);

                shaderRecordState.displayName = shader.GetPropertyDescription(i);

                shaderRecordState.porpertyIndex = i;

                shaderRecordState.propType = shader.GetPropertyType(i);

                shaderRecordState.value = GetDefaultValue(shader, i, shaderRecordState.propType);

                result.Add(shaderRecordState);

            }

            return result;

        }









        #region 导出脚本相关

        private static string GenerateFolder

        {

            get

            {

                string generateFolder = "Assets/Scripts/ThirdParty/UIComponents/UIShaderController/Runtime/Controllers/";

                if (!Directory.Exists(generateFolder))

                    Directory.CreateDirectory(generateFolder);

                return generateFolder;

            }

        }





        private void CreateControllerSripts()

        {

            string[] guids = AssetDatabase.FindAssets("ShaderControllerTemplate.cs");

            if (guids.Length == 0)

            {

                Debug.LogWarning("URPControllerTemplate.cs.txt not found in asset database");

                return;

            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);

            if(File.Exists(path))

            {

                foreach (var kv in checkMaterialDic)

                {

                    string templateText = string.Empty;

                    UTF8Encoding encoding = new UTF8Encoding(true, false);

                    StreamReader reader = new StreamReader(path);

                    templateText = reader.ReadToEnd();

                    reader.Close();



                    string shaderShortName = kv.Key.shader.name.Substring(kv.Key.shader.name.LastIndexOf('/') + 1);

                    templateText = templateText.Replace("#ShaderName#", shaderShortName);

                    string parameter;

                    string parameterOverride;

                    GenerateParameter(kv.Value, out parameter, out parameterOverride);

                    templateText = templateText.Replace("//#Parameter#", parameter).Replace("//#ParameterOverride#", parameterOverride);



                    string genetateFileName = $"Shader{shaderShortName}Controller.cs";

                    StreamWriter writer = new StreamWriter(GenerateFolder + genetateFileName, false, encoding);

                    writer.Write(templateText);

                    writer.Close();

                }



                AssetDatabase.Refresh();

            }

        }



        private void CreateControllerSripts2()

        {

            string[] guids = AssetDatabase.FindAssets("ShaderControllerTemplate.cs");

            if (guids.Length == 0)

            {

                Debug.LogWarning("URPControllerTemplate.cs.txt not found in asset database");

                return;

            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);

            if (File.Exists(path))

            {

                foreach (var kv in checkshaderDic)

                {

                    string templateText = string.Empty;

                    UTF8Encoding encoding = new UTF8Encoding(true, false);

                    StreamReader reader = new StreamReader(path);

                    templateText = reader.ReadToEnd();

                    reader.Close();



                    string shaderShortName = kv.Key.name.Substring(kv.Key.name.LastIndexOf('/') + 1);

                    templateText = templateText.Replace("#ShaderName#", shaderShortName);

                    string parameter;

                    string parameterOverride;

                    GenerateParameter(kv.Value, out parameter, out parameterOverride);

                    templateText = templateText.Replace("//#Parameter#", parameter).Replace("//#ParameterOverride#", parameterOverride);



                    string genetateFileName = $"Shader{shaderShortName}Controller.cs";

                    StreamWriter writer = new StreamWriter(GenerateFolder + genetateFileName, false, encoding);

                    writer.Write(templateText);

                    writer.Close();

                }



                AssetDatabase.Refresh();

            }

        }







        private void GenerateParameter<T>(List<T> recordStates, out string parameter, out string parameterOverride) where T: BaseRecord

        {

            StringBuilder parameterBuilder = new StringBuilder();

            StringBuilder parameterBuilderBuilder = new StringBuilder();



            if(recordStates != null)

            {

                foreach (var recordState in recordStates)

                {

                    if(recordState.state)

                    {

                        string propTypeStr;

                        if (recordState is MaterialRecordState)

                            propTypeStr = (recordState as MaterialRecordState).propType.ToString();

                        else

                            propTypeStr = (recordState as ShaderRecordState).propType.ToString();

                        GetType(propTypeStr, out string type, out string method);

                        if (!string.IsNullOrEmpty(recordState.displayName))

                            parameterBuilder.AppendLine($"\t\t[Header(\"{recordState.displayName}\")]");

                        parameterBuilder.AppendLine($"\t\tpublic {type} {recordState.propertyName} = {SetValueString(recordState.value, propTypeStr)};");

                        parameterBuilderBuilder.AppendLine($"\t\t\tinstanceMat.{method}(\"{recordState.propertyName}\", {recordState.propertyName});");

                    }

                        

                }

            }



            parameter = parameterBuilder.ToString();

            parameterOverride = parameterBuilderBuilder.ToString();



            

        }









        private void GetType(string propType, out  string type, out string method)

        {

   

            type = string.Empty;

            method = string.Empty;

            switch (propType)

            {

                case "Float":

                case "Range":

                    type = "float";

                    method = "SetFloat";

                    break;

                case "Vector":

                    type = "Vector4";

                    method = "SetVector";

                    break;

                case "Color":

                    type = "Color";

                    method = "SetColor";

                    break;

                case "Texture":

                    type = "Texture";

                    method = "SetTexture";

                    break;

            }

        }





        private object GetDefaultValue(Material material, string proName, ShaderPropertyType propType)

        {

            object value = null;

            switch (propType)

            {

                case ShaderPropertyType.Color:

                case ShaderPropertyType.Vector:

                    value = material.GetColor(proName);

                    break;

                case ShaderPropertyType.Float:

                case ShaderPropertyType.Range:

                    value = material.GetFloat(proName);

                    break;

                case ShaderPropertyType.Texture:

                    value = material.GetTexture(proName);

                    break;

            }

            return value;

        }





        private object GetDefaultValue(Shader shader, int shaderIndex, ShaderPropertyType propType)

        {

            object value = null;

            switch (propType)

            {

                case ShaderPropertyType.Color:

                case ShaderPropertyType.Vector:

                    value = shader.GetPropertyDefaultVectorValue(shaderIndex);

                    break;

                case ShaderPropertyType.Float:

                case ShaderPropertyType.Range:

                    value = shader.GetPropertyDefaultFloatValue(shaderIndex);

                    break;

                case ShaderPropertyType.Texture:

                    value = shader.GetPropertyTextureDefaultName(shaderIndex); ;

                    break;

            }

            return value;

        }





        public string SetValueString(object value, string propType)

        {

            string valueStr = "null";

            switch (propType)

            {

                case "Color":

                    valueStr =  value.ToString().Replace("(", "").Replace(")", "");

                    string[] datas = valueStr.Split(',');

                    valueStr = $"new Color({datas[0]}f, {datas[1]}f, {datas[2]}f,{datas[3]}f)";

                    break;

                case "Vector":

                    valueStr = value.ToString().Replace("(", "").Replace(")", "");

                    string[] datas1 = valueStr.Split(',');

                    valueStr = $"new Vector4({datas1[0]}f, {datas1[1]}f, {datas1[2]},{datas1[3]}f)";

                    break;

                case "Float":

                case "Range":

                    valueStr = value.ToString() + "f";

                    break;

            }

            return valueStr;

        }



        public string SetValueString(object value, ShaderPropertyType propType)

        {

            string valueStr = "null";

            switch (propType)

            {

                case ShaderPropertyType.Color:

                    valueStr = $"new Color{value.ToString()}";

                    break;

                case ShaderPropertyType.Vector:

                    valueStr = $"new Vector4{value.ToString()}";

                    break;

                case ShaderPropertyType.Float:

                case ShaderPropertyType.Range:

                    valueStr = value.ToString() + "f";

                    break;

            }

            return valueStr;

        }

        #endregion

    }

}



