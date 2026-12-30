using System;
using System.IO;
using IMS.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace IMS.EditorTools
{
    public static class ProjectSetup
    {
        private const string SettingsDir = "Assets/IMS/Settings";
        private const string RendererAssetPath = SettingsDir + "/MobileRenderer.asset";
        private const string PipelineAssetPath = SettingsDir + "/MobileURP.asset";
        private const string ScenesDir = "Assets/IMS/Scenes";
        private const string BootScenePath = ScenesDir + "/Boot.unity";

        private static readonly string[] ContentFiles = new string[]
        {
            "campaign.json",
            "units.json",
            "forts.json",
            "economy.json"
        };

        public static void Run()
        {
            ImportTmpEssentialResources();
            CopyContentJsonFiles();
            PaintedTextureImporter.ConfigureAll();
            UniversalRenderPipelineAsset pipeline = CreateOrUpdateUrpAssets();
            AssignPipeline(pipeline);
            ApplyPlayerSettings();
            CreateBootSceneAndBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectSetup] Complete.");
        }

        private static void ImportTmpEssentialResources()
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null)
            {
                Debug.Log("[ProjectSetup] TMP Essential Resources already imported.");
                return;
            }

            string pkgPath = null;
            UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            if (info != null && !string.IsNullOrEmpty(info.resolvedPath))
            {
                string candidate = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(candidate))
                {
                    pkgPath = candidate;
                }
            }

            if (string.IsNullOrEmpty(pkgPath))
            {
                string fallback = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
                if (File.Exists(fallback))
                {
                    pkgPath = fallback;
                }
            }

            if (string.IsNullOrEmpty(pkgPath))
            {
                Debug.LogWarning("[ProjectSetup] Could not locate TMP Essential Resources.unitypackage in com.unity.ugui.");
                return;
            }

            AssetDatabase.ImportPackage(pkgPath, false);
            Debug.Log("[ProjectSetup] Imported TMP Essential Resources from: " + pkgPath);
        }

        private static UniversalRenderPipelineAsset CreateOrUpdateUrpAssets()
        {
            EnsureFolder(SettingsDir);

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            rendererData.postProcessData = null;
            var rendererSo = new SerializedObject(rendererData);
            SetObjectNull(rendererSo, "m_PostProcessData");
            SetInt(rendererSo, "m_RenderingMode", 0); // Forward
            rendererSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            }

            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 4;
            pipeline.renderScale = 1.0f;
            pipeline.shadowDistance = 30f;

            var pipeSo = new SerializedObject(pipeline);
            SetBool(pipeSo, "m_SupportsHDR", false);
            SetInt(pipeSo, "m_MSAA", 4);
            SetInt(pipeSo, "m_MainLightRenderingMode", 1); // PerPixel
            SetBool(pipeSo, "m_MainLightShadowsSupported", true);
            SetInt(pipeSo, "m_MainLightShadowmapResolution", 1024);
            SetInt(pipeSo, "m_AdditionalLightsRenderingMode", 0); // Disabled
            SetBool(pipeSo, "m_AdditionalLightShadowsSupported", false);
            SetInt(pipeSo, "m_ShadowCascadeCount", 1);
            SetFloat(pipeSo, "m_ShadowDistance", 30f);
            SetFloat(pipeSo, "m_RenderScale", 1.0f);
            SetBool(pipeSo, "m_SoftShadowsSupported", true);
            SetBool(pipeSo, "m_SupportProbeVolume", false);
            pipeSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            SetScreenSamples(4);
            EnsureAlwaysIncludedShader("Assets/IMS/Shaders/ToyLit.shader");
            EnsureAlwaysIncludedShader("Assets/Resources/Painted/PaintedUnit.shader");
            EnsureAlwaysIncludedShader("Assets/Resources/Painted/PaintedField.shader");
            EnsureAlwaysIncludedShader("Assets/Resources/Painted/PaintedOverlay.shader");

            return pipeline;
        }

        /// <summary>The screen starts with the samples the pipeline asks for; otherwise the first frame on iOS fails.</summary>
        private static void SetScreenSamples(int samples)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets == null || assets.Length == 0)
            {
                return;
            }
            var so = new SerializedObject(assets[0]);
            SerializedProperty levels = so.FindProperty("m_QualitySettings");
            for (int i = 0; levels != null && i < levels.arraySize; i++)
            {
                SerializedProperty p = levels.GetArrayElementAtIndex(i).FindPropertyRelative("antiAliasing");
                if (p != null)
                {
                    p.intValue = samples;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureAlwaysIncludedShader(string shaderAssetPath)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderAssetPath);
            if (shader == null)
            {
                Debug.LogWarning("[ProjectSetup] Shader not found for Always Included: " + shaderAssetPath);
                return;
            }
            UnityEngine.Object[] gsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gsAssets == null || gsAssets.Length == 0)
            {
                return;
            }
            var so = new SerializedObject(gsAssets[0]);
            SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null || !list.isArray)
            {
                return;
            }
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    return;
                }
            }
            int idx = list.arraySize;
            list.InsertArrayElementAtIndex(idx);
            list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void AssignPipeline(UniversalRenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int currentQuality = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            if (currentQuality >= 0 && currentQuality < names.Length)
            {
                QualitySettings.SetQualityLevel(currentQuality, false);
            }
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Idle Merge Siege";
            PlayerSettings.companyName = "Khoi Nguyen";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.doclapsoftware.idlemergesiege");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.doclapsoftware.idlemergesiege");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.doclapsoftware.idlemergesiege");

            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.iOS.appleDeveloperTeamID = "AL9W4G34UW";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            if (PlayerSettings.iOS.buildNumber == "0") PlayerSettings.iOS.buildNumber = "1";

            // Portrait only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Linear colour space
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // IL2CPP + ARM64 on Android & iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Medium);
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1); // ARM64
            PlayerSettings.iOS.targetOSVersionString = "15.0";

            // iOS ambient audio behaviour: do not mute player's own music; respects mute switch.
            PlayerSettings.muteOtherAudioSources = false;

            // Input handling = Input System Package only (1)
            UnityEngine.Object[] psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (psAssets != null && psAssets.Length > 0)
            {
                var so = new SerializedObject(psAssets[0]);
                SetInt(so, "activeInputHandler", 1);
                SetInt(so, "submitAnalytics", 0); // version 1 collects nothing
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CopyContentJsonFiles()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string sourceDir = Path.Combine(repoRoot, "Idle_Merge_Siege_Handoff", "content");
            string destDir = Path.Combine(Application.dataPath, "Resources", "Content");
            Directory.CreateDirectory(destDir);

            for (int i = 0; i < ContentFiles.Length; i++)
            {
                string fileName = ContentFiles[i];
                string src = Path.Combine(sourceDir, fileName);
                string dst = Path.Combine(destDir, fileName);
                if (!File.Exists(src))
                {
                    Debug.LogError("[ProjectSetup] Missing source content file: " + src);
                    continue;
                }
                if (fileName == "economy.json")
                    File.WriteAllText(dst, WithoutPaidIdeas(File.ReadAllText(src)));
                else
                    File.Copy(src, dst, true);
            }
        }

        /// <summary>Version 1 has no adverts and no purchases, so the design notes about them stay out of the app.</summary>
        public static string WithoutPaidIdeas(string economy)
        {
            string text = System.Text.RegularExpressions.Regex.Replace(economy, "\\n  \"ads\": \\{[^{}]*\\},", "");
            text = System.Text.RegularExpressions.Regex.Replace(text, "\\n  \"paid_proposals\": \\[[^\\[\\]]*\\],", "");
            if (text.Contains("\"ads\"") || text.Contains("paid_proposals"))
                throw new System.InvalidOperationException("economy.json still holds adverts or prices");
            return text;
        }

        private static void CreateBootSceneAndBuildSettings()
        {
            EnsureFolder(ScenesDir);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootGo = new GameObject("Boot");
            bootGo.AddComponent<Boot>();
            EditorSceneManager.SaveScene(scene, BootScenePath);
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(BootScenePath, true)
            };
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void SetBool(SerializedObject so, string propName, bool value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Boolean)
            {
                prop.boolValue = value;
            }
        }

        private static void SetInt(SerializedObject so, string propName, int value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && (prop.propertyType == SerializedPropertyType.Integer || prop.propertyType == SerializedPropertyType.Enum))
            {
                prop.intValue = value;
            }
            else if (prop != null && prop.propertyType == SerializedPropertyType.Boolean)
            {
                prop.boolValue = value != 0;
            }
            else
            {
                Debug.LogError("[ProjectSetup] Missing or unsuitable setting: " + propName);
            }
        }

        private static void SetFloat(SerializedObject so, string propName, float value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Float)
            {
                prop.floatValue = value;
            }
        }

        private static void SetObjectNull(SerializedObject so, string propName)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                prop.objectReferenceValue = null;
            }
        }
    }
}
