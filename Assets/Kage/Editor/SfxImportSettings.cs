using UnityEditor;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Import settings for the sound effects (Resources/Audio/SFX, KageAudio.Bank.cs). Every clip but the stage ambience is mono, decompressed on
    /// load and kept as uncompressed PCM, so it starts on the frame it is asked for and nothing is lost to a codec: the fight's clips are baked
    /// lossless (Assets/Kage/Editor/SfxSynth) and stay that way in the build. The ambience loops (wind, distant thunder) stay Vorbis-compressed in
    /// memory at quality 1.0. Every clip preloads, so the first parry of a fight doesn't hitch on a load.
    /// </summary>
    public class SfxImportSettings : AssetPostprocessor
    {
        /// <summary>Bumped when these settings change, so Unity reimports every clip with them.</summary>
        public override uint GetVersion() => 3;

        const string Folder = "Assets/Kage/Resources/Audio/SFX/";
        /// <summary>The voiced story and fight lines (StoryVoice.cs, Tools/voice/finish.py): mono Vorbis, kept compressed in memory.</summary>
        const string VoiceFolder = "Assets/Kage/Resources/Audio/Voice/";

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.StartsWith(VoiceFolder)) { Voice((AudioImporter)assetImporter); return; }
            if (!path.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            var s = importer.defaultSampleSettings;
            s.preloadAudioData = true;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            bool longClip = assetPath.Contains("/Ambience/");
            if (longClip)
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 1f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
            }
            importer.defaultSampleSettings = s;
        }

        /// <summary>A voice line is loaded when it is spoken and plays at once: its data comes with the clip, Vorbis at quality 0.6.</summary>
        static void Voice(AudioImporter importer)
        {
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            var s = importer.defaultSampleSettings;
            s.preloadAudioData = true;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            importer.defaultSampleSettings = s;
        }
    }
}
