using System;

using System.IO;

using System.Linq;

using Newtonsoft.Json;

using UnityEditor;

using UnityEngine;



namespace SharedUtility.Editor

{

    public static class SharedEditorUtility

    {

        public static void OpenFolderByCommand(string folder)

        {

            folder = string.Format("\"{0}\"", folder);

            switch (Application.platform)

            {

                case RuntimePlatform.WindowsEditor:

                    System.Diagnostics.Process.Start("Explorer.exe", folder.Replace('/', '\\'));

                    break;



                case RuntimePlatform.OSXEditor:

                    System.Diagnostics.Process.Start("open", folder);

                    break;



                default:

                    UnityEngine.Debug.LogError(string.Format("Not support open folder on '{0}' platform.", Application.platform.ToString()));

                    break;

            }

        }

        

        public static void WriteJson(object jsonData, string jsonPath)

        {

            var setting = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };

            var jsonContent = JsonConvert.SerializeObject(jsonData, Formatting.Indented, setting);

            File.WriteAllText(jsonPath, jsonContent);

        }

        

        public static void ExportJson(object jsonData, string targetPath = null)

        {

            var jsonPath = targetPath ?? GetParam("jsonpath");

            if (string.IsNullOrEmpty(jsonPath))

                return;



            WriteJson(jsonData, jsonPath);

        }

        

        public static string GetParam(string paramName, char seprator = '#')

        {

            return (from arg in Environment.GetCommandLineArgs() where arg.StartsWith(paramName) select arg.Split(seprator) into ilSp select ilSp[1]).FirstOrDefault();

        }



        public static void CreateFileDirectories(string fileName)

        {

            try

            {

                Directory.CreateDirectory(Path.GetDirectoryName(fileName));

            }

            catch (Exception e)

            {

                Debug.Log(e);

            }

        }

        

        public static string GetCommandArg(string paramName, char seprator = '#')

        {

            return (from arg in Environment.GetCommandLineArgs() where arg.StartsWith(paramName) select arg.Split(seprator) into ilSp select ilSp[1]).FirstOrDefault();

        }



        public static void WriteLitJson(object jsonData, string targetPath = null)

        {

            var jsonPath = targetPath ?? GetCommandArg("jsonpath");

            if (string.IsNullOrEmpty(jsonPath))

                return;



            WriteJson(jsonData, jsonPath);

        }

        

        public static void WriteJsonByObject(object jsonData, string jsonPath)

        {

            var setting = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };

            var jsonContent = JsonConvert.SerializeObject(jsonData, Formatting.Indented, setting);

            File.WriteAllText(jsonPath, jsonContent);

        }

    }

}



