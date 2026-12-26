using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BayBay.EditorTools
{
    class SoundImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Game/Resources/Sound/")) return;
            var importer = (AudioImporter)assetImporter;
            var options = importer.defaultSampleSettings;
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool music = new[]{"Hub","Hangar","Battle","Race","Party","Sprint","Win","Lose"}.Contains(name);
            options.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            options.compressionFormat = AudioCompressionFormat.Vorbis;
            options.quality = music ? .54f : .68f;
            importer.defaultSampleSettings = options;
            importer.forceToMono = !music;
        }
    }
}
