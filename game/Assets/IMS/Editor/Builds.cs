using System;
using System.IO;
using UnityEditor;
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
            Build(BuildTarget.Android);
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
