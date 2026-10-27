using System.Collections;

using System.Collections.Generic;

using UnityEngine;



namespace UIComponents.Editor

{

    public class UIUtility

    {

        /// <summary>

        /// 转换多语言路径关键字为"#@Translation@#"

        /// </summary>

        /// <param name="editorPath"></param>

        /// <returns></returns>

        public static string ConvertLocalizePath(string editorPath)

        {

            if (!string.IsNullOrEmpty(editorPath))

            {

                string str1 = editorPath.Substring(editorPath.IndexOf("Translation_"));

                string key = str1.Substring(0, str1.IndexOf("/"));

                return editorPath.Replace(key, "#@Translation@#");



            }

            return string.Empty;

        }

    }

}