using UnityEditor;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Import settings for the sound effects (Resources/Audio/SFX, KageAudio.Bank.cs). Short effects retain their authored channels, decompressed on
    /// load and kept as uncompressed PCM, so it starts on the frame it is asked for and nothing is lost to a codec: the fight's clips are baked
    /// lossless (Assets/Kage/Editor/SfxSynth) and stay that way in the build. The ambience loops (wind, distant thunder) stay Vorbis-compressed in
    /// memory at quality 1.0. Every clip preloads, so the first parry of a fight doesn't hitch on a load.
    /// </summary>
    public class SfxImportSettings : AssetPostprocessor
    {
        /// <summary>Bumped when these settings change, so Unity reimports every clip with them.</summary>
        public override uint GetVersion() => 4;

        const string Folder = "Assets/Kage/Resources/Audio/SFX/", MenuFolder = Kage.CoreContent.Root + "Audio/SFX/";
        /// <summary>The voiced story and fight lines (StoryVoice.cs, Tools/voice/finish.py): mono Vorbis, kept compressed in memory.</summary>
        const string VoiceFolder = "Assets/Kage/Resources/Audio/Voice/";
        /// <summary>The bosses' adaptive scores (BossMusic.cs, Tools/music): stereo Vorbis, kept compressed in memory and loaded in the background.</summary>
        const string MusicFolder = "Assets/Kage/Resources/Audio/Music/";

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.StartsWith(VoiceFolder)) { Voice((AudioImporter)assetImporter); return; }
            if (path.StartsWith(MusicFolder)) { Music((AudioImporter)assetImporter); return; }
            if (!path.StartsWith(Folder) && !path.StartsWith(MenuFolder)) return;
            var importer = (AudioImporter)assetImporter;
            // Most plates are mono. Only the short bloom and titan strikes
            // carry a stereo side signal. Never normalise away the baked trims.
            string key = Kage.KageAudio.KeyOf(System.IO.Path.GetFileNameWithoutExtension(path));
            importer.forceToMono = key is not ("def_parry_perfect" or "kind_perfectchime"
                or "def_guard_broken_player" or "def_guard_break_foe"
                or "boss_takashi_susanoo_burst" or "boss_takashi_susanoo_cleave" or "boss_takashi_susanoo_wave"
                or "boss_takashi_susanoo_fist" or "boss_takashi_susanoo_ribs" or "boss_takashi_susanoo_sweep"
                or "boss_takashi_susanoo_rake" or "boss_takashi_susanoo_closes" or "boss_takashi_susanoo_flings"
                or "boss_takashi_susanoo_stagger");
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

        /// <summary>
        /// A score's section: stereo, Vorbis at quality 0.8, compressed in memory rather than streamed, so a loop wraps without a gap and a
        /// section starts on its beat (<see cref="AudioSource.PlayScheduled"/>); its data loads in the background when the fight is built.
        /// </summary>
        static void Music(AudioImporter importer)
        {
            importer.forceToMono = false;
            importer.loadInBackground = true;
            importer.ambisonic = false;
            var s = importer.defaultSampleSettings;
            s.preloadAudioData = true;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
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
