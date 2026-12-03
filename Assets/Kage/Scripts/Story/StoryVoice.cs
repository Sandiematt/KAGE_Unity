using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Plays the recorded voice of a story line or a fight line (Resources/Audio/Voice, <see cref="VoiceLine"/>). One voice at a time: a new
    /// line cuts the one before, and leaving or skipping a scene stops it. A line with no clip (not voiced yet, or reworded since) is silent,
    /// as every line was before. Play mode only, at the Settings screen's Voices volume.
    /// </summary>
    public static class StoryVoice
    {
        static AudioSource _source;
        static float _line = 1f, _volume = 1f;

        /// <summary>How loud the voices are, 0 (off) to 1; a line being spoken follows it.</summary>
        public static float Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Clamp01(value);
                if (_source != null) _source.volume = _line * _volume;
            }
        }

        /// <summary>Speaks <paramref name="text"/> as <paramref name="speaker"/>; <paramref name="clipId"/>, when set, names the clip instead of the text's hash.</summary>
        public static void Say(string speaker, string text, string clipId = null, float volume = 1f)
        {
            if (!Application.isPlaying || _volume <= 0f || string.IsNullOrEmpty(text)) return;
            string path = clipId != null ? "Audio/Voice/" + speaker + "/" + clipId : VoiceLine.ResourcePath(speaker, text);
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null) return;
            var s = Source();
            s.Stop();
            s.clip = clip;
            _line = volume;
            s.volume = volume * _volume;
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
