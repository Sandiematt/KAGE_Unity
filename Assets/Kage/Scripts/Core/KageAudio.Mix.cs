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
            public double last = -10;

            public float[] gains;

            public void Start(AudioClip clip, float pitch, float pan, float gain, float bus)
            {
                // Prefer a free slot. On saturation replace one voice, never stack one-shots.
                int slot = _next;
                for (int i = 0; i < sources.Length; i++)
                {
                    int candidate = (_next + i) % sources.Length;
                    if (!sources[candidate].isPlaying) { slot = candidate; break; }
                }
                _next = (slot + 1) % sources.Length;
                var source = sources[slot];
                source.Stop();
                source.clip = clip;
                source.pitch = pitch;
                source.panStereo = pan;
                gains[slot] = gain;
                source.volume = gain * bus;
                source.Play();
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
                // Keep Akari's eight extra sources out of menus and other fights.
                if (id is SfxCategory.RingFoley or SfxCategory.RingTail or SfxCategory.RingImpact) continue;
                BuildGroup(Mix.Get(id));
            }
        }

        Voices BuildGroup(AudioMix.Category cat)
        {
            var v = new Voices { sources = new AudioSource[Mathf.Max(1, cat.voices)] };
            v.gains = new float[v.sources.Length];
            for (int i = 0; i < v.sources.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.priority = cat.priority;
                v.sources[i] = s;
            }
            return _voices[(int)cat.id] = v;
        }

        // One envelope shared by the score and wind. An immediate -4.73 dB
        // contact, extended by hitstop up to 100 ms, then a 40 ms release.
        float _holdUntil = -1f;
        internal float ContactDuck
        {
            get
            {
                if (!SfxOn || SfxVolume <= 0f) return 1f;
                float now = Time.unscaledTime;
                return Mathf.SmoothStep(.58f, 1f, (now - _holdUntil) / .04f);
            }
        }

        /// <summary>How far the ducked categories are turned down right now (1 = not at all).</summary>
        public float DuckLevel => _duck;

        /// <summary>A parry or blade clash: the ducked categories (movement, ambience) dip, hold, then come back.</summary>
        public void Duck()
        {
            _duckFrom = _duck;
            _duckAt = Time.unscaledTime;
            _holdUntil = _duckAt + .08f;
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
        /// The ambience's level against a boss's score (<see cref="BossMusic"/>): 1 with no music, lower while the score plays, keeping the wind behind the music.
        /// </summary>
        public float MusicBed { get; set; } = 1f;

        float AmbienceVolume(float duck) =>
            Mix.Get(SfxCategory.Ambient).level * Mix.TrimOf("amb_wind_taiko_loop") * duck * Mathf.Clamp01(MusicBed);

        public float SplashGain { get; set; } = 1f;
        float _bed = 1f;

        float BusGain(AudioMix.Category cat)
        {
            if (!SfxOn) return 0f;
            if (cat.id == SfxCategory.Splash) return SplashGain * SfxVolume;
            if (cat.id == SfxCategory.Ambient) return SfxVolume * Mathf.Min(ContactDuck, HushOf(cat.id));
            return (cat.ducked ? Mathf.Min(_duck, _bed) : 1f) * SfxVolume * HushOf(cat.id);
        }

        void LateUpdate()
        {
            // Hold the background down for exactly the simulation freeze. Contacts and
            // warnings ring through at normal speed, including overlapping hit-stops.
            if (GameFeel.InHitstop && Time.unscaledTime - _duckAt < .1f) _holdUntil = _duckAt + .1f;
            _bed = GameFeel.InHitstop ? .32f : Mathf.MoveTowards(_bed, 1f, Time.unscaledDeltaTime * 6f);
            _duck = DuckCurve(Mix, _duckFrom, Time.unscaledTime - _duckAt);
            TickHush();
            if (_voices != null)
                for (int c = 0; c < _voices.Length; c++)
                {
                    var voices = _voices[c];
                    if (voices == null) continue;
                    var cat = Mix.Get((SfxCategory)c);
                    float vol = BusGain(cat);
                    for (int i = 0; i < voices.sources.Length; i++)
                    {
                        var s = voices.sources[i];
                        s.volume = vol * voices.gains[i];
                        s.priority = cat.priority;                                   // the Inspector's priority, live
                    }
                }
            if (_ambience != null)
            {
                _ambience.mute = !SfxOn;                                             // the Sound toggle takes the wind too
                _ambience.volume = AmbienceVolume(BusGain(Mix.Get(SfxCategory.Ambient)));
                _ambience.priority = Mix.Get(SfxCategory.Ambient).priority;
            }
        }
    }
}
