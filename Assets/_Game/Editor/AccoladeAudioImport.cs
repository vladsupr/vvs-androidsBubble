using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Import settings for the accolade sound clips: mono, Vorbis-compressed and decompressed on load. They are
    /// short, so this keeps the APK/IPA small without paying a decode cost at play time.
    /// </summary>
    sealed class AccoladeAudioImport : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Resources/Audio/Accolades/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;

            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
