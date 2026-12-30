using UnityEditor;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>
    /// Ensures all painted art under Assets/Resources/Painted/ is imported with
    /// sRGB, alpha transparency edge dilation, mipmaps, clamp wrap, and mobile ASTC compression.
    /// </summary>
    public sealed class PaintedTextureImporter : AssetPostprocessor
    {
        private const string PaintedRoot = "Assets/Resources/Painted/";
        private const string UnitsPrefix = "Assets/Resources/Painted/Units/";
        private const string GroundPrefix = "Assets/Resources/Painted/Ground/";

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
            int maxSize = isGround ? 2048 : 1024;
            TextureImporterFormat astc = isGround ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; changed = true; }

            if (isUnit || isGround)
            {
                changed |= ApplyPlatformOverride(importer, "Android", maxSize, astc);
                changed |= ApplyPlatformOverride(importer, "iPhone", maxSize, astc);
            }
            return changed;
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
