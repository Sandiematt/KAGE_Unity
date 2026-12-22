using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The mix (<see cref="AudioMix"/>): each <see cref="SfxCategory"/> plays on its own voices at its own priority, so a burst of footsteps can
    /// never take a channel from a parry; a parry or blade clash ducks the movement voices and the ambience for a moment (<see cref="Duck"/>).
    /// Times are unscaled: hit-stop and slow motion don't stretch the duck.
    /// </summary>
    public partial class KageAudio
    {
        /// <summary>One category's voices, played round-robin.</summary>
        sealed class Voices
        {
            public AudioSource[] sources;
            int _next;
            /// <summary>When this category last sounded (unscaled), for its cooldown.</summary>
            public float last = -10f;

            public AudioSource Next()
            {
                var s = sources[_next];
                _next = (_next + 1) % sources.Length;
                return s;
            }
        }

        static AudioMix Mix => AudioMix.Current;

        Voices[] _voices;
        float _duck = 1f, _duckFrom = 1f, _duckAt = -10f;

        void BuildVoices()
        {
            var ids = (SfxCategory[])System.Enum.GetValues(typeof(SfxCategory));
            _voices = new Voices[ids.Length];
            foreach (var id in ids)
            {
                var cat = Mix.Get(id);
                var v = new Voices { sources = new AudioSource[Mathf.Max(1, cat.voices)] };
                for (int i = 0; i < v.sources.Length; i++)
                {
                    var s = gameObject.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    s.priority = cat.priority;
                    v.sources[i] = s;
                }
                _voices[(int)id] = v;
            }
        }

        /// <summary>How far the ducked categories are turned down right now (1 = not at all).</summary>
        public float DuckLevel => _duck;

        /// <summary>A parry or blade clash: the ducked categories (movement, ambience) dip, hold, then come back.</summary>
        public void Duck()
        {
            _duckFrom = _duck;
            _duckAt = Time.unscaledTime;
        }

        /// <summary>
        /// The duck's level <paramref name="t"/> seconds after it was asked for, starting from <paramref name="from"/>: down to
        /// 1 - duckDepth over duckAttack, held for duckHold, then back to 1 over duckRelease on a smooth curve.
        /// </summary>
        public static float DuckCurve(AudioMix m, float from, float t)
        {
            float floor = 1f - Mathf.Clamp01(m.duckDepth);
            if (t < 0f) return 1f;
            if (t < m.duckAttack) return Mathf.Lerp(from, floor, t / m.duckAttack);
            t -= m.duckAttack;
            if (t < m.duckHold) return floor;
            t -= m.duckHold;
            if (t < m.duckRelease) return Mathf.Lerp(floor, 1f, Mathf.SmoothStep(0f, 1f, t / m.duckRelease));
            return 1f;
        }

        /// <summary>
        /// The ambience's level against a boss's score (<see cref="BossMusic"/>): 1 with no music, lower while the score plays, so the
        /// ambience's taiko never beats against the score's.
        /// </summary>
        public float MusicBed { get; set; } = 1f;

        float AmbienceVolume(float duck) =>
            Mix.Get(SfxCategory.Ambient).level * Mix.TrimOf("amb_wind_taiko_loop") * _ambienceBase * duck * Mathf.Clamp01(MusicBed);

        void LateUpdate()
        {
            _duck = DuckCurve(Mix, _duckFrom, Time.unscaledTime - _duckAt);
            if (_voices != null)
                for (int c = 0; c < _voices.Length; c++)
                {
                    var cat = Mix.Get((SfxCategory)c);
                    float vol = (cat.ducked ? _duck : 1f) * SfxVolume;
                    foreach (var s in _voices[c].sources)
                    {
                        s.volume = vol;
                        s.priority = cat.priority;                                   // the Inspector's priority, live
                    }
                }
            if (_ambience != null)
            {
                _ambience.mute = !SfxOn;                                             // the Sound toggle takes the wind and the taiko too
                _ambience.volume = AmbienceVolume(Mix.Get(SfxCategory.Ambient).ducked ? _duck : 1f) * SfxVolume;
                _ambience.priority = Mix.Get(SfxCategory.Ambient).priority;
            }
        }
    }
}
