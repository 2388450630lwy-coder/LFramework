using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.UI.Gui
{
    /// <summary>
    /// 从源图 alpha 估算 Unity Sprite 九宫格 border（与 generate-ui-prefab estimate_nine_slice.py 同思路）。
    /// </summary>
    public static class GuiSpriteSliceUtility
    {
        private const float AlphaThreshold = 0.08f;
        private const int MinBorder = 3;
        private const float MaxBorderFraction = 0.45f;
        private const float ColumnHeightRatio = 0.96f;
        private const float RowWidthRatio = 0.935f;
        private const float SideFullHeightRatio = 0.85f;
        private const float StraightBarStartFraction = 0.12f;
        private const float TopContourTolerance = 1f;
        private const float TallAspectThreshold = 0.85f;
        private const float WideAspectThreshold = 1.5f;
        private const float StraightBarMaxHorizontalCapFraction = 0.062f;
        private const float CornerHintFraction = 0.011f;
        private const float TallTopHintScale = 0.65f;
        private const float TallBottomHintScale = 1.75f;

        public static bool TryApplyEstimatedBorder(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return false;

            EnsureSpriteImportSettings(importer);

            if (!TryLoadPixelsFromSourceFile(assetPath, out Texture2D scratch))
                return false;

            try
            {
                if (!TryEstimateBorder(scratch, out Vector4 border))
                    return false;

                importer.spriteBorder = border;
                importer.SaveAndReimport();
                Debug.Log($"[GuiSpriteSliceUtility] {assetPath} border=({border.x:F1}, {border.y:F1}, {border.z:F1}, {border.w:F1})");
                return true;
            }
            finally
            {
                if (scratch != null)
                    UnityEngine.Object.DestroyImmediate(scratch);
            }
        }

        private static void EnsureSpriteImportSettings(TextureImporter importer)
        {
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
            }

            importer.alphaIsTransparency = true;
        }

        private static bool TryLoadPixelsFromSourceFile(string assetPath, out Texture2D scratch)
        {
            scratch = null;
            string fullPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
            if (!File.Exists(fullPath))
                return false;

            byte[] fileBytes = File.ReadAllBytes(fullPath);
            scratch = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!scratch.LoadImage(fileBytes))
            {
                UnityEngine.Object.DestroyImmediate(scratch);
                scratch = null;
                return false;
            }

            return true;
        }

        public static bool TryEstimateBorder(Texture2D texture, out Vector4 border)
        {
            border = Vector4.zero;
            if (texture == null)
                return false;

            int width = texture.width;
            int height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            if (pixels.Length == 0)
                return false;

            if (!TryGetOpaqueBounds(pixels, width, height, out int left, out int right, out int bottom, out int top))
                return false;

            int bboxWidth = right - left + 1;
            int bboxHeight = top - bottom + 1;
            if (bboxWidth < MinBorder * 2 || bboxHeight < MinBorder * 2)
                return false;

            int[] rowWidths = BuildRowWidths(pixels, width, height, left, right, bottom, top);
            int[] columnHeights = BuildColumnHeights(pixels, width, height, left, right, bottom, top);
            int maxRowWidth = MaxInt(rowWidths);
            int maxColumnHeight = MaxInt(columnHeights);
            if (maxRowWidth <= 0 || maxColumnHeight <= 0)
                return false;

            int firstFullHeightColumn = FindFirstColumnAtHeightRatio(
                columnHeights, left, maxColumnHeight, SideFullHeightRatio);
            float fullHeightStartFraction = (firstFullHeightColumn - left) / (float)bboxWidth;
            bool straightBar = fullHeightStartFraction >= StraightBarStartFraction;
            float cornerHint = Mathf.Min(bboxWidth, bboxHeight) * CornerHintFraction;

            float capLeft;
            float capRight;
            float capBottom;
            float capTop;

            if (bboxHeight > bboxWidth * TallAspectThreshold)
            {
                EstimateCapsFromProfiles(
                    rowWidths, columnHeights, left, right, bottom, top, maxRowWidth, maxColumnHeight,
                    ColumnHeightRatio, RowWidthRatio,
                    out capLeft, out capRight, out capBottom, out capTop);
                capLeft = Mathf.Min(capLeft, Mathf.Max(MinBorder, cornerHint));
                capRight = Mathf.Min(capRight, Mathf.Max(MinBorder, cornerHint));
                capTop = Mathf.Min(capTop, Mathf.Max(MinBorder, cornerHint * TallTopHintScale));
                capBottom = Mathf.Max(capBottom, Mathf.Max(MinBorder, cornerHint * TallBottomHintScale));
            }
            else if (bboxWidth > bboxHeight * WideAspectThreshold)
            {
                EstimateCapsFromProfiles(
                    rowWidths, columnHeights, left, right, bottom, top, maxRowWidth, maxColumnHeight,
                    ColumnHeightRatio, RowWidthRatio,
                    out capLeft, out capRight, out capBottom, out capTop);

                bool preferVerticalCaps = straightBar
                    || capLeft / bboxWidth < StraightBarMaxHorizontalCapFraction;
                if (preferVerticalCaps)
                {
                    capLeft = MinBorder;
                    capRight = MinBorder;
                }
                else
                {
                    RefineHorizontalCapsFromTopContour(
                        pixels, width, left, right, bottom, top, ref capLeft, ref capRight);
                }
            }
            else
            {
                EstimateCapsFromProfiles(
                    rowWidths, columnHeights, left, right, bottom, top, maxRowWidth, maxColumnHeight,
                    ColumnHeightRatio, RowWidthRatio,
                    out capLeft, out capRight, out capBottom, out capTop);
            }

            capLeft = ClampCap(capLeft, bboxWidth, width);
            capRight = ClampCap(capRight, bboxWidth, width);
            capBottom = ClampCap(capBottom, bboxHeight, height);
            capTop = ClampCap(capTop, bboxHeight, height);

            border = new Vector4(capLeft, capBottom, capRight, capTop);
            return capLeft + capRight < width * 0.9f && capBottom + capTop < height * 0.9f;
        }

        private static void EstimateCapsFromProfiles(
            int[] rowWidths,
            int[] columnHeights,
            int left,
            int right,
            int bottom,
            int top,
            int maxRowWidth,
            int maxColumnHeight,
            float columnHeightRatio,
            float rowWidthRatio,
            out float capLeft,
            out float capRight,
            out float capBottom,
            out float capTop)
        {
            int bboxWidth = right - left + 1;
            int bboxHeight = top - bottom + 1;
            int columnThreshold = Mathf.CeilToInt(maxColumnHeight * columnHeightRatio);
            int rowThreshold = Mathf.CeilToInt(maxRowWidth * rowWidthRatio);

            int leftSlice = left;
            for (int x = left; x <= right; x++)
            {
                if (columnHeights[x - left] >= columnThreshold)
                {
                    leftSlice = x;
                    break;
                }
            }

            int rightSlice = right;
            for (int x = right; x >= left; x--)
            {
                if (columnHeights[x - left] >= columnThreshold)
                {
                    rightSlice = x;
                    break;
                }
            }

            int topSlice = bottom;
            for (int y = bottom; y <= top; y++)
            {
                if (rowWidths[y - bottom] >= rowThreshold)
                {
                    topSlice = y;
                    break;
                }
            }

            int bottomSlice = top;
            for (int y = top; y >= bottom; y--)
            {
                if (rowWidths[y - bottom] >= rowThreshold)
                {
                    bottomSlice = y;
                    break;
                }
            }

            capLeft = leftSlice - left;
            capRight = right - rightSlice;
            capTop = topSlice - bottom;
            capBottom = top - bottomSlice;
        }

        private static void RefineHorizontalCapsFromTopContour(
            Color32[] pixels,
            int width,
            int left,
            int right,
            int bottom,
            int top,
            ref float capLeft,
            ref float capRight)
        {
            int centerX = (left + right) / 2;
            int referenceTopY = FindTopOpaqueY(pixels, width, centerX, bottom, top);
            int leftSlice = left;
            for (int x = left; x <= centerX; x++)
            {
                if (FindTopOpaqueY(pixels, width, x, bottom, top) <= referenceTopY + TopContourTolerance)
                {
                    leftSlice = x;
                    break;
                }
            }

            int rightSlice = right;
            for (int x = right; x >= centerX; x--)
            {
                if (FindTopOpaqueY(pixels, width, x, bottom, top) <= referenceTopY + TopContourTolerance)
                {
                    rightSlice = x;
                    break;
                }
            }

            capLeft = Mathf.Max(capLeft, leftSlice - left);
            capRight = Mathf.Max(capRight, right - rightSlice);
        }

        private static int FindTopOpaqueY(Color32[] pixels, int width, int x, int bottom, int top)
        {
            for (int y = bottom; y <= top; y++)
            {
                if (pixels[y * width + x].a / 255f >= AlphaThreshold)
                    return y;
            }

            return bottom;
        }

        private static float ClampCap(float cap, int bboxSpan, int textureSpan)
        {
            float maxCap = Mathf.Min(bboxSpan * MaxBorderFraction, textureSpan * MaxBorderFraction);
            return Mathf.Clamp(cap, MinBorder, maxCap);
        }

        private static int FindFirstColumnAtHeightRatio(int[] columnHeights, int left, int maxColumnHeight, float ratio)
        {
            int threshold = Mathf.CeilToInt(maxColumnHeight * ratio);
            for (int i = 0; i < columnHeights.Length; i++)
            {
                if (columnHeights[i] >= threshold)
                    return left + i;
            }

            return left;
        }

        private static int[] BuildRowWidths(
            Color32[] pixels, int width, int height, int left, int right, int bottom, int top)
        {
            int rowCount = top - bottom + 1;
            var widths = new int[rowCount];
            for (int y = bottom; y <= top; y++)
            {
                int opaque = 0;
                int row = y * width;
                for (int x = left; x <= right; x++)
                {
                    if (pixels[row + x].a / 255f >= AlphaThreshold)
                        opaque++;
                }

                widths[y - bottom] = opaque;
            }

            return widths;
        }

        private static int[] BuildColumnHeights(
            Color32[] pixels, int width, int height, int left, int right, int bottom, int top)
        {
            int columnCount = right - left + 1;
            var heights = new int[columnCount];
            for (int x = left; x <= right; x++)
            {
                int opaque = 0;
                for (int y = bottom; y <= top; y++)
                {
                    if (pixels[y * width + x].a / 255f >= AlphaThreshold)
                        opaque++;
                }

                heights[x - left] = opaque;
            }

            return heights;
        }

        private static bool TryGetOpaqueBounds(
            Color32[] pixels, int width, int height, out int left, out int right, out int bottom, out int top)
        {
            left = width;
            right = -1;
            bottom = height;
            top = -1;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x].a / 255f < AlphaThreshold)
                        continue;

                    if (x < left)
                        left = x;
                    if (x > right)
                        right = x;
                    if (y < bottom)
                        bottom = y;
                    if (y > top)
                        top = y;
                }
            }

            return right >= left && top >= bottom;
        }

        private static int MaxInt(int[] values)
        {
            int max = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > max)
                    max = values[i];
            }

            return max;
        }
    }
}
