using System.IO;
using UnityEditor;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>
    /// Ensures all painted art under Assets/Resources/Painted/ is imported with
    /// sRGB, alpha transparency edge dilation, mipmaps (off for UI), clamp wrap,
    /// 9-slice borders on stretchable UI parts, and mobile ASTC compression.
    /// </summary>
    public sealed class PaintedTextureImporter : AssetPostprocessor
    {
        private const string PaintedRoot = "Assets/Resources/Painted/";
        private const string UnitsPrefix = "Assets/Resources/Painted/Units/";
        private const string GroundPrefix = "Assets/Resources/Painted/Ground/";
        private const string UiPrefix = "Assets/Resources/Painted/Ui/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PaintedRoot))
            {
                return;
            }
            var importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }
            ApplySettings(importer, assetPath);
        }

        public static void ConfigureAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new string[] { "Assets/Resources/Painted" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }
                if (ApplySettings(importer, path))
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static bool ApplySettings(TextureImporter importer, string path)
        {
            bool isGround = path.StartsWith(GroundPrefix);
            bool isUnit = path.StartsWith(UnitsPrefix);
            bool isUi = path.StartsWith(UiPrefix);
            int maxSize = isGround ? 2048 : isUi ? 512 : 1024;
            TextureImporterFormat astc = isGround ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5;
            TextureImporterType expectedType = isUi ? TextureImporterType.Sprite : TextureImporterType.Default;
            bool wantMipmaps = !isUi;

            bool changed = false;
            if (importer.textureType != expectedType) { importer.textureType = expectedType; changed = true; }
            if (isUi && importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.mipmapEnabled != wantMipmaps) { importer.mipmapEnabled = wantMipmaps; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; changed = true; }

            if (isUi)
            {
                string partName = Path.GetFileNameWithoutExtension(path);
                if (IsNineSlicePart(partName))
                {
                    int srcW;
                    int srcH;
                    importer.GetSourceTextureWidthAndHeight(out srcW, out srcH);
                    if (srcW > 0 && srcH > 0)
                    {
                        float maxDim = Mathf.Max(srcW, srcH);
                        float scale = maxDim > maxSize ? (maxSize / maxDim) : 1f;
                        float shortSide = Mathf.Min(srcW, srcH) * scale;
                        float b = Mathf.Round(shortSide * 0.22f);
                        var targetBorder = new Vector4(b, b, b, b);
                        if (importer.spriteBorder != targetBorder)
                        {
                            importer.spriteBorder = targetBorder;
                            changed = true;
                        }
                    }
                }
            }

            if (isUnit || isGround || isUi)
            {
                changed |= ApplyPlatformOverride(importer, "Android", maxSize, astc);
                changed |= ApplyPlatformOverride(importer, "iPhone", maxSize, astc);
            }
            return changed;
        }

        private static bool IsNineSlicePart(string partName)
        {
            switch (partName)
            {
                case "btn_red":
                case "btn_red_pressed":
                case "btn_green":
                case "btn_green_pressed":
                case "btn_play":
                case "btn_play_pressed":
                case "card":
                case "card_chosen":
                case "tray":
                case "pill_dark":
                case "plate_scout":
                    return true;
                default:
                    return false;
            }
        }

        private static bool ApplyPlatformOverride(TextureImporter importer, string platformName, int maxSize, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platformName);
            bool changed = !ps.overridden || ps.maxTextureSize != maxSize || ps.format != format;
            if (changed)
            {
                ps.overridden = true;
                ps.maxTextureSize = maxSize;
                ps.format = format;
                ps.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(ps);
            }
            return changed;
        }
    }
}
