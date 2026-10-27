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
                if (!row["export_code"].AsBool)
                    continue;

                string key = row["key"];
                if (string.IsNullOrEmpty(key))
                {
                    error = $"export_code=true 的行 id={row["id"]} key 为空。";
                    return false;
                }

                if (!exportKeySet.Add(key))
                {
                    error = $"export_code 重复 key: {key}";
                    return false;
                }
            }

            return true;
        }
    }
}
