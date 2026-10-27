using System.Collections.Generic;
using Patch;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor.Patch
{
    public static class PatchBootstrapSdfAssetGenerator
    {
        private const string LogTag = "[PatchBootstrapSdf]";

        private const string MenuPath = "游戏框架/Patch/生成 Patch SDF 字体";
        private const string OutputAssetFolder = "Assets/Resources/Fonts";
        private const string OutputAssetPath = "Assets/Resources/Fonts/Patch SDF.asset";

        private const string FontScPath = "Assets/GameRes/Art/Fonts/NotoSansSC-Bold.ttf";
        private const string FontTcPath = "Assets/GameRes/Art/Fonts/NotoSansTC-Bold.ttf";
        private const string FontKrPath = "Assets/GameRes/Art/Fonts/NotoSansKR-Bold.ttf";

        private const string RuntimeExtraCharacters = "0123456789.:;,!?()[]<>#_%/+-{} ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz\n";

        private const int SamplingPointSize = 36;
        private const int AtlasPadding = 5;
        private const int AtlasWidth = 512;
        private const int AtlasHeight = 1024;

        [MenuItem(MenuPath, false, 41)]
        public static void GenerateFromBootstrapTable()
        {
            PatchBootstrapFontBakeSets sets = PatchBootstrapL10nTable.CollectFontBakeCharacterSets();
            if (string.IsNullOrEmpty(sets.MainScEn))
            {
                Debug.LogError($"{LogTag} 文案字符集为空。");
                return;
            }

            string extras = RuntimeExtraCharacters;
            string mainCharacters = sets.MainScEn + extras;
            string twCharacters = sets.ZhTw + extras;
            string koCharacters = sets.Ko + extras;

            Font fontSc = AssetDatabase.LoadAssetAtPath<Font>(FontScPath);
            if (fontSc == null)
            {
                Debug.LogError($"{LogTag} 找不到字体: {FontScPath}");
                return;
            }

            EnsureOutputFolderExists();

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutputAssetPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(OutputAssetPath);

            TMP_FontAsset mainFont = CreateDynamicFontAsset(fontSc, "Patch SDF");
            if (mainFont == null)
            {
                Debug.LogError($"{LogTag} CreateFontAsset 失败。");
                return;
            }

            AssetDatabase.CreateAsset(mainFont, OutputAssetPath);
            BakeCharacters(mainFont, mainCharacters);

            List<TMP_FontAsset> fallbacks = new List<TMP_FontAsset>(2);
            if (TryCreateFallbackSubAsset(mainFont, FontTcPath, "Patch SDF Fallback TC", twCharacters, out TMP_FontAsset fallbackTw))
                fallbacks.Add(fallbackTw);
            if (TryCreateFallbackSubAsset(mainFont, FontKrPath, "Patch SDF Fallback KR", koCharacters, out TMP_FontAsset fallbackKr))
                fallbacks.Add(fallbackKr);
            if (fallbacks.Count > 0)
                mainFont.fallbackFontAssetTable = fallbacks;

            LockStatic(mainFont);
            RegisterSubAssets(mainFont);
            for (int i = 0; i < fallbacks.Count; i++)
            {
                LockStatic(fallbacks[i]);
                RegisterSubAssets(fallbacks[i]);
            }

            EditorUtility.SetDirty(mainFont);
            AssetDatabase.SaveAssets();

            Debug.Log($"{LogTag} 已生成 {OutputAssetPath}，图集 {AtlasWidth}x{AtlasHeight}。");
        }

        private static void EnsureOutputFolderExists()
        {
            if (AssetDatabase.IsValidFolder(OutputAssetFolder))
                return;

            AssetDatabase.CreateFolder("Assets/Resources", "Fonts");
        }

        private static TMP_FontAsset CreateDynamicFontAsset(Font sourceFont, string assetName)
        {
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, SamplingPointSize, AtlasPadding,
                GlyphRenderMode.SDFAA, AtlasWidth, AtlasHeight, AtlasPopulationMode.Dynamic, false);
            if (fontAsset != null)
                fontAsset.name = assetName;

            return fontAsset;
        }

        private static void BakeCharacters(TMP_FontAsset fontAsset, string characters)
        {
            if (string.IsNullOrEmpty(characters))
                return;

            fontAsset.TryAddCharacters(characters, out string missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning($"{LogTag} {fontAsset.name} 未写入 {missing.Length} 字（字库不含或图集已满）。");
        }

        private static bool TryCreateFallbackSubAsset(TMP_FontAsset parentFontAsset, string ttfPath, string subAssetName,
            string characters, out TMP_FontAsset fallbackFontAsset)
        {
            fallbackFontAsset = null;
            if (string.IsNullOrEmpty(characters))
                return false;

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogError($"{LogTag} 找不到字体: {ttfPath}");
                return false;
            }

            fallbackFontAsset = CreateDynamicFontAsset(sourceFont, subAssetName);
            if (fallbackFontAsset == null)
                return false;

            AssetDatabase.AddObjectToAsset(fallbackFontAsset, parentFontAsset);
            BakeCharacters(fallbackFontAsset, characters);
            return true;
        }

        private static void LockStatic(TMP_FontAsset fontAsset)
        {
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.isMultiAtlasTexturesEnabled = false;
        }

        private static void RegisterSubAssets(TMP_FontAsset fontAsset)
        {
            string assetPath = AssetDatabase.GetAssetPath(fontAsset);
            if (string.IsNullOrEmpty(assetPath))
                return;

            if (fontAsset.material != null && AssetDatabase.GetAssetPath(fontAsset.material) != assetPath)
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            if (fontAsset.atlasTexture != null && AssetDatabase.GetAssetPath(fontAsset.atlasTexture) != assetPath)
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
    }
}
