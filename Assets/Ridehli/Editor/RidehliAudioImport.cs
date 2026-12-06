using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Import rules for the staged CC0 audio set: mono, Vorbis, no forced stereo, compressed in
    /// memory for short one-shots and the short loops, streaming for the long ambience beds.
    /// </summary>
    public sealed class RidehliAudioImport : AssetPostprocessor
    {
        const string AudioRoot = "Assets/Ridehli/Resources/Audio/";

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(AudioRoot)) return;

            var importer = (AudioImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(path);
            bool loop = name.Contains("loop");
            bool longBed = name.StartsWith("amb_") || name.Contains("neighbour_tv") || name.Contains("drone");

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.loadType = longBed ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
        }
    }
}
