using System;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.UI.Gui
{
    /// <summary>
    /// Project 右键：对 PNG 估算九宫格 border 并写回 TextureImporter。
    /// </summary>
    public static class GuiSpriteSliceMenu
    {
        private const string MenuPath = "Assets/Slice Sprite (估算九宫格)";

        [MenuItem(MenuPath, false, 2005)]
        public static void SliceSelectedSprites()
        {
            int applied = 0;
            int failed = 0;
            UnityEngine.Object[] selected = Selection.objects;
            for (int i = 0; i < selected.Length; i++)
            {
                string path = AssetDatabase.GetAssetPath(selected[i]);
                if (string.IsNullOrEmpty(path))
                {
                    failed++;
                    continue;
                }

                if (GuiSpriteSliceUtility.TryApplyEstimatedBorder(path))
                    applied++;
                else
                    failed++;
            }

            AssetDatabase.Refresh();
            string message = failed > 0
                ? $"已处理 {applied} 张，失败 {failed} 张（仅支持 PNG 等可导入 Sprite 的纹理）。"
                : $"已为 {applied} 张纹理写入九宫格 border。";
            EditorUtility.DisplayDialog("Slice Sprite", message, "确定");
        }

        [MenuItem(MenuPath, true)]
        public static bool SliceSelectedSpritesValidate()
        {
            UnityEngine.Object[] selected = Selection.objects;
            if (selected == null || selected.Length == 0)
                return false;

            for (int i = 0; i < selected.Length; i++)
            {
                if (CanSliceAsset(AssetDatabase.GetAssetPath(selected[i])))
                    return true;
            }

            return false;
        }

        private static bool CanSliceAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return false;

            if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                && !assetPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                && !assetPath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                return false;

            return AssetImporter.GetAtPath(assetPath) is TextureImporter;
        }
    }
}
