using Luban.SimpleJSON;
using UnityEngine;

namespace Game.Editor.Localization
{
    internal static class LocalizationExportCodeValidator
    {
        public static bool Validate(JSONNode root, out string error)
        {
            error = null;
            if (root == null || !root.IsArray)
            {
                error = "tblocalization.json 根节点不是数组。";
                return false;
            }

            var exportKeySet = new System.Collections.Generic.HashSet<string>();

            foreach (JSONNode row in root.Children)
            {
                if (!row["ExportCode"].AsBool)
                    continue;

                string key = row["Key"];
                if (string.IsNullOrEmpty(key))
                {
                    error = $"ExportCode=true 的行 id={row["Id"]} key 为空。";
                    return false;
                }

                if (!exportKeySet.Add(key))
                {
                    error = $"ExportCode 重复 key: {key}";
                    return false;
                }
            }

            return true;
        }
    }
}
