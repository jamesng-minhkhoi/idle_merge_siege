using UnityEditor;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>Interface pictures in Resources/UI become full-rect sprites, ASTC on phones.</summary>
    public sealed class UiImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/UI/", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = !assetPath.Contains("scene_table");
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 2048;
            ti.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(settings);
            foreach (string platform in new[] { "Android", "iPhone" })
            {
                TextureImporterPlatformSettings p = ti.GetPlatformTextureSettings(platform);
                p.overridden = true;
                p.maxTextureSize = 2048;
                p.format = assetPath.EndsWith("_s.png") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_5x5;
                ti.SetPlatformTextureSettings(p);
            }
        }
    }
}
