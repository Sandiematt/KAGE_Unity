using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Plays the recorded voice of a story line or a fight line (Resources/Audio/Voice, <see cref="VoiceLine"/>). One voice at a time: a new
    /// line cuts the one before, and leaving or skipping a scene stops it. A line with no clip (not voiced yet, or reworded since) is silent,
    /// as every line was before. Play mode only, and off with the Settings screen's Sound toggle.
    /// </summary>
    public static class StoryVoice
    {
        static AudioSource _source;

        /// <summary>Speaks <paramref name="text"/> as <paramref name="speaker"/>; <paramref name="clipId"/>, when set, names the clip instead of the text's hash.</summary>
        public static void Say(string speaker, string text, string clipId = null, float volume = 1f)
        {
            if (!Application.isPlaying || !KageAudio.SfxOn || string.IsNullOrEmpty(text)) return;
            string path = clipId != null ? "Audio/Voice/" + speaker + "/" + clipId : VoiceLine.ResourcePath(speaker, text);
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null) return;
            var s = Source();
            s.Stop();
            s.clip = clip;
            s.volume = volume;
            s.Play();
        }

        /// <summary>Stops the voice speaking now, if any.</summary>
        public static void Stop()
        {
            if (_source != null) _source.Stop();
        }

        /// <summary>True while a line is being spoken.</summary>
        public static bool Speaking => _source != null && _source.isPlaying;

        static AudioSource Source()
        {
            if (_source != null) return _source;
            var go = new GameObject("StoryVoice");
            Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;        // the pause overlay doesn't cut a line mid-word
            return _source;
        }
    }
}
