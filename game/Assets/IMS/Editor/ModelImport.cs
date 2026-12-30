using System.IO;
using UnityEditor;
using UnityEngine;

namespace IMS.EditorTools
{
    public sealed class ModelImport : AssetPostprocessor
    {
        private const string ModelsFolder = "Assets/Resources/Models/";
        private const string AudioFolder = "Assets/Resources/Audio/";

        public override uint GetVersion() { return 2; }

        private void OnPreprocessModel()
        {
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(ModelsFolder, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = assetImporter as ModelImporter;
            if (importer == null)
            {
                return;
            }

            importer.globalScale = 1f;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.preserveHierarchy = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Low;
            importer.isReadable = false;
            importer.importBlendShapes = false;
            // Rank parts are hidden in Blender. Unity would switch their renderers off for good; the game shows and hides them itself.
            importer.importVisibility = false;
            importer.generateSecondaryUV = false;
        }

        private void OnPreprocessAudio()
        {
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(AudioFolder, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = assetImporter as AudioImporter;
            if (importer == null)
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(normalized);
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }

            char prefix = char.ToUpperInvariant(fileName[0]);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;

            if (prefix == 'S')
            {
                importer.forceToMono = true;
                importer.loadInBackground = false;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.quality = 0.7f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
            }
            else if (prefix == 'M')
            {
                importer.forceToMono = false;
                importer.loadInBackground = true;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.5f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
            }
        }
    }
}
