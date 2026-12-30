using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>Puts the pictures of Assets/IMS/Icon into the player settings. Builds.cs calls it before every build.</summary>
    public static class IconSetup
    {
        private const string Folder = "Assets/IMS/Icon/";

        public static void Apply()
        {
            Texture2D full = Load("icon_1024.png");
            Texture2D front = Load("android_fg_432.png");
            Texture2D back = Load("android_bg_432.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            foreach (NamedBuildTarget target in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
            {
                foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(target))
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
                    foreach (PlatformIcon icon in icons)
                    {
                        // Only the Android adaptive icon has two layers: back, then front.
                        if (icon.minLayerCount >= 2) icon.SetTextures(back, front);
                        else icon.SetTexture(full);
                    }
                    PlayerSettings.SetPlatformIcons(target, kind, icons);
                    Debug.Log("[Icon] " + target.TargetName + " " + kind + ": " + icons.Count(i => i.GetTexture() != null) + "/" + icons.Length);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static Texture2D Load(string file)
        {
            string path = Folder + file;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new System.IO.FileNotFoundException(path);
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
