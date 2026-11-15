using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    internal static class AssetReferenceMenu
    {
        private const string ProjectMenuPath = "Assets/资源引用窗口";

        [MenuItem(ProjectMenuPath, false, 211)]
        public static void OpenFromProjectSelection()
        {
            List<string> paths = CollectSelectedAssetPaths();
            if (paths.Count == 0)
            {
                EditorUtility.DisplayDialog("资源引用", "请在 Project 中选中一个或多个资源。", "确定");
                return;
            }

            AssetReferenceWindow.Open(paths);
        }

        [MenuItem(ProjectMenuPath, true)]
        private static bool OpenFromProjectSelectionValidate()
        {
            return CollectSelectedAssetPaths().Count > 0;
        }

        private static List<string> CollectSelectedAssetPaths()
        {
            var paths = new List<string>();
            UnityEngine.Object[] selected = Selection.objects;
            if (selected == null || selected.Length == 0)
                return paths;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < selected.Length; i++)
            {
                string path = AssetDatabase.GetAssetPath(selected[i]);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                    continue;

                if (seen.Add(path))
                    paths.Add(path);
            }

            return paths;
        }
    }
}