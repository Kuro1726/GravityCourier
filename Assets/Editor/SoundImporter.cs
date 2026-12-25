using UnityEditor;
using UnityEngine;

namespace GravityCourier.EditorTools
{
    /// Nhạc nén sẵn trong bộ nhớ; hiệu ứng để nguyên cho phát tức thì.
    sealed class SoundImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("Resources/Sound/")) return;
            bool music = assetPath.Contains("/music_");
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = !music;
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
