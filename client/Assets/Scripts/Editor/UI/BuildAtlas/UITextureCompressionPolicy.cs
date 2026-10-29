using System;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Editor.BuildAtlas
{
    public static class UITextureCompressionPolicy
    {
        public const string SourceRoot = "Assets/GameRes/Art/UIRaw/Raw/";
        public const string StandaloneRoot = "Assets/GameRes/Art/UIRaw/Standalone/";

        private const int CompressionBlockSize = 4;
        private const int SmallIconSize = 128;
        private const int AtlasPadding = 4;
        private const int CompressionQuality = 100;

        public static bool IsManagedTexture(string assetPath)
        {
            return assetPath.StartsWith(SourceRoot, StringComparison.Ordinal)
                || assetPath.StartsWith(StandaloneRoot, StringComparison.Ordinal);
        }

        public static void ConfigureAtlas(SpriteAtlas atlas, int maxTextureSize)
        {
            if (atlas == null)
            {
                throw new ArgumentNullException(nameof(atlas));
            }

            SpriteAtlasTextureSettings textureSettings = atlas.GetTextureSettings();
            textureSettings.readable = false;
            textureSettings.generateMipMaps = false;
            textureSettings.filterMode = FilterMode.Bilinear;
            atlas.SetTextureSettings(textureSettings);

            SpriteAtlasPackingSettings packingSettings = atlas.GetPackingSettings();
            packingSettings.enableRotation = false;
            packingSettings.enableTightPacking = false;
            packingSettings.padding = AtlasPadding;
            atlas.SetPackingSettings(packingSettings);

            SetAtlasPlatform(atlas, "DefaultTexturePlatform", TextureImporterFormat.Automatic, maxTextureSize, false);
            SetAtlasPlatform(atlas, "Standalone", TextureImporterFormat.DXT5, maxTextureSize, true);
            // ETC2 also covers Android devices without ASTC hardware support.
            SetAtlasPlatform(atlas, "Android", TextureImporterFormat.ETC2_RGBA8, maxTextureSize, true);
            TextureImporterFormat iosFormat = atlas.name == "UI_Effects"
                ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            SetAtlasPlatform(atlas, "iPhone", iosFormat, maxTextureSize, true);
        }

        public static void ConfigureTexture(TextureImporter importer)
        {
            if (importer == null || !IsManagedTexture(importer.assetPath))
            {
                return;
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            bool isBlockAligned = width % CompressionBlockSize == 0 && height % CompressionBlockSize == 0;
            importer.textureCompression = isBlockAligned
                ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.isReadable = false;

            if (!importer.assetPath.StartsWith(StandaloneRoot, StringComparison.Ordinal))
            {
                return;
            }

            bool isSmallIcon = width <= SmallIconSize && height <= SmallIconSize;
            bool hasAlpha = importer.alphaSource != TextureImporterAlphaSource.None
                && importer.DoesSourceTextureHaveAlpha();
            TextureImporterFormat androidFormat = isSmallIcon
                ? TextureImporterFormat.RGBA32
                : hasAlpha ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
            TextureImporterFormat iosFormat = isSmallIcon
                ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_6x6;
            SetTexturePlatform(importer, "Android", androidFormat);
            SetTexturePlatform(importer, "iPhone", iosFormat);
        }

        private static void SetAtlasPlatform(SpriteAtlas atlas, string platform, TextureImporterFormat format,
            int maxTextureSize, bool isOverridden)
        {
            TextureImporterPlatformSettings settings = atlas.GetPlatformSettings(platform);
            settings.name = platform;
            settings.format = format;
            settings.maxTextureSize = maxTextureSize;
            settings.overridden = isOverridden;
            settings.textureCompression = TextureImporterCompression.Compressed;
            settings.compressionQuality = CompressionQuality;
            settings.crunchedCompression = false;
            settings.allowsAlphaSplitting = false;
            atlas.SetPlatformSettings(settings);
        }

        private static void SetTexturePlatform(TextureImporter importer, string platform, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
            settings.name = platform;
            settings.overridden = true;
            settings.format = format;
            settings.textureCompression = format == TextureImporterFormat.RGBA32
                ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            settings.compressionQuality = CompressionQuality;
            settings.crunchedCompression = false;
            settings.allowsAlphaSplitting = false;
            importer.SetPlatformTextureSettings(settings);
        }
    }
}
