using UnityEditor;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>The painted battlefield grounds in Resources/Ground.</summary>
    public sealed class GroundImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Ground/", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            // Powers of two, or Unity leaves the picture uncompressed because of its mipmaps.
            ti.npotScale = TextureImporterNPOTScale.ToLarger;
            ti.maxTextureSize = 4096;
            foreach (string platform in new[] { "Android", "iPhone" })
            {
                TextureImporterPlatformSettings p = ti.GetPlatformTextureSettings(platform);
                p.overridden = true;
                p.maxTextureSize = 4096;
                p.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(p);
            }
        }
    }
}
