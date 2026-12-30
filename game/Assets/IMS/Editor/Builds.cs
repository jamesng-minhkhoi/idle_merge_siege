using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IMS.EditorTools
{
    /// <summary>Command-line builds. IMS_BUILD_OUT names the output; the target is given with -buildTarget.</summary>
    public static class Builds
    {
        public static void AndroidApk()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android);
        }

        public static void AndroidBundle()
        {
            EditorUserBuildSettings.buildAppBundle = true;
            if (!UseUploadKey())
            {
                EditorApplication.Exit(4);
                return;
            }
            Build(BuildTarget.Android);
        }

        /// <summary>Store bundles are signed with the upload key. Its path and password come from the environment and are never saved.</summary>
        private static bool UseUploadKey()
        {
            string key = Environment.GetEnvironmentVariable("IMS_KEYSTORE");
            string password = Environment.GetEnvironmentVariable("IMS_KEYSTORE_PASSWORD");
            if (string.IsNullOrEmpty(key) || !File.Exists(key) || string.IsNullOrEmpty(password))
            {
                Debug.LogError("[Builds] not signed: IMS_KEYSTORE or IMS_KEYSTORE_PASSWORD is missing.");
                return false;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = key;
            PlayerSettings.Android.keystorePass = password;
            PlayerSettings.Android.keyaliasName = "upload";
            PlayerSettings.Android.keyaliasPass = password;
            return true;
        }

        public static void IosSimulator()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            Build(BuildTarget.iOS);
        }

        public static void IosDevice()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            Build(BuildTarget.iOS);
        }

        /// <summary>Logs the picture formats for the current target without building.</summary>
        public static void CheckPictures()
        {
            EditorApplication.Exit(PicturesAreCompressed() ? 0 : 3);
        }

        /// <summary>An uncompressed set once made the app 1.1 GB on the phone, so a build stops when pictures are not packed.</summary>
        private static bool PicturesAreCompressed()
        {
            Debug.Log("[Builds] picture override was " + EditorUserBuildSettings.overrideTextureCompression
                + ", active target " + EditorUserBuildSettings.activeBuildTarget);
            EditorUserBuildSettings.overrideTextureCompression = OverrideTextureCompression.NoOverride;
            AssetDatabase.Refresh();
            int bad = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/UI", "Assets/Resources/Ground" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (picture != null && picture.width * picture.height > UiImport.SmallPixels && !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(picture.format))
                {
                    if (bad++ < 5) Debug.LogError("[Builds] not compressed: " + path + " " + picture.format);
                }
            }
            Debug.Log("[Builds] pictures not compressed: " + bad);
            return bad == 0;
        }

        private static void Build(BuildTarget target)
        {
            string output = Environment.GetEnvironmentVariable("IMS_BUILD_OUT");
            if (string.IsNullOrEmpty(output))
            {
                Debug.LogError("[Builds] IMS_BUILD_OUT is not set.");
                EditorApplication.Exit(2);
                return;
            }
            string folder = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            IconSetup.Apply();
            if (!PicturesAreCompressed())
            {
                EditorApplication.Exit(3);
                return;
            }
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/IMS/Scenes/Boot.unity" },
                locationPathName = output,
                target = target,
                options = BuildOptions.CleanBuildCache | BuildOptions.DetailedBuildReport
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Builds] " + target + " " + report.summary.result + " errors=" + report.summary.totalErrors
                + " warnings=" + report.summary.totalWarnings + " bytes=" + report.summary.totalSize);
            foreach (PackedAssets pack in report.packedAssets)
            {
                foreach (PackedAssetInfo info in pack.contents)
                {
                    if (info.packedSize > 400000)
                    {
                        Debug.Log("[Builds] large " + info.packedSize + " " + info.sourceAssetPath);
                    }
                }
            }
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
