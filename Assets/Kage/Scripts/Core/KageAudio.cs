using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary><c>Clang</c> is Kage's parry (a bright ringing steel), <c>FoeParry</c> a foe's parry of his blow (lower, harsher, a warning).</summary>
    public enum SfxKind { Whoosh, SwordWhoosh, Hit, HitHeavy, Slash, Block, Thud, Land, Grab, KO, Counter, Crescent, Ultimate, Gong, Clang, FoeParry, PerfectChime, Shatter, TimeSlice, ClashRing, PunishConfirm, Thunder }

    /// <summary>
    /// The game's sound effects: clips under Resources/Audio/SFX, played by key (<see cref="Play(string, SfxKind, float)"/>, KageAudio.Bank.cs).
    /// The combat clips are baked by Tools/sfx/combat/generate_all.py. A <see cref="SfxKind"/>
    /// plays its baked <c>kind_</c> clip. Only the stage's far thunder and the wind-and-taiko ambience are still made here at runtime.
    /// Every sound plays in its <see cref="SfxCategory"/>, at the levels, priorities and jitter of the <see cref="AudioMix"/> (KageAudio.Mix.cs).
    /// </summary>
    public partial class KageAudio : MonoBehaviour
    {
        const int Rate = 44100;
        readonly Dictionary<SfxKind, AudioClip[]> _clips = new();
        AudioSource _ambience;
        /// <summary>The ambience loop's own level against the mix (the synthesised fallback sits under the recording).</summary>
        float _ambienceBase = 1f;

        void Awake()
        {
            LoadBank();
            BuildVoices();
            BuildClips();
        }

        // The synthesised clips take a tenth of a second to make and are the same every time, so every player shares one set for the run
        // (the splash's preload makes it: a fight's world is then built without them).
        static AudioClip _synthAmbience;
        static AudioClip[] _synthThunder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSynth() { _synthAmbience = null; _synthThunder = null; }

        static void Synthesise()
        {
            if (_synthAmbience != null && _synthThunder != null && System.Array.TrueForAll(_synthThunder, c => c != null)) return;
            // Waveform noise has its own reproducible start without advancing the scene's cosmetic random sequence.
            var previous = Random.state;
            try
            {
                Random.InitState(7);
                _synthAmbience = Ambience(8f);
                _synthThunder = Variants(2, v => Thunder(3.4f, v));        // after the ambience, so its noise stays as it was
            }
            finally { Random.state = previous; }
        }

        void BuildClips()
        {
            Synthesise();
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = _bank.TryGetValue("amb_wind_taiko_loop", out var recorded) ? recorded[0] : _synthAmbience;
            _ambience.loop = true;
            _ambienceBase = _ambience.clip == _synthAmbience ? 0.8f : 1f;
            _ambience.priority = Mix.Get(SfxCategory.Ambient).priority;
            _ambience.volume = AmbienceVolume(1f);
            _ambience.Play();

            _clips[SfxKind.Thunder] = _synthThunder;
        }

        /// <summary>
        /// The looping wind-and-taiko ambience. The campaign keeps it off on the pre-fight loadout, where the menu theme plays, and
        /// turns it on when the stage begins.
        /// </summary>
        public bool AmbienceOn
        {
            get { return _ambience != null && _ambience.isPlaying; }
            set
            {
                if (_ambience == null || value == _ambience.isPlaying) return;
                if (value) _ambience.Play(); else _ambience.Stop();
            }
        }

        static AudioClip[] Variants(int n, System.Func<int, AudioClip> make)
        {
            var a = new AudioClip[n];
            for (int i = 0; i < n; i++) a[i] = make(i);
            return a;
        }

        /// <summary>
        /// Plays a kind: its baked clip (<c>kind_clang</c>, <c>kind_clashring</c> ... under Resources/Audio/SFX/Core),
        /// in its key's category (<see cref="AudioMix.CategoryOf"/>). Silent when the bank has none. Thunder keeps its own runtime roll, in the
        /// ambience (the stage's recorded storm stands in for it). <paramref name="intensity"/> (0..1) is how hard, within the category's level.
        /// </summary>
        public void Play(SfxKind k, float intensity = 1f)
        {
            if (PlayKey(KindKeys[(int)k], intensity)) return;
            PlayThunderSynth(k, intensity);
        }

        /// <summary>A kind played in <paramref name="category"/> instead of its own (a boss cue reusing the clang must not duck like a parry).</summary>
        public void Play(SfxKind k, SfxCategory category, float intensity = 1f)
        {
            if (PlayKeyIn(KindKeys[(int)k], category, intensity)) return;
            PlayThunderSynth(k, intensity);
        }

        void PlayThunderSynth(SfxKind k, float intensity)
        {
            if (!SfxOn || !_clips.TryGetValue(k, out var arr)) return;
            var cat = Mix.Get(SfxCategory.Ambient);
            var s = _voices[(int)SfxCategory.Ambient].Next();
            s.pitch = Random.Range(0.93f, 1.07f);
            s.PlayOneShot(arr[Random.Range(0, arr.Length)], cat.level * Mathf.Clamp01(intensity));
        }

        /// <summary>Each kind's bank key, by the enum's value: <c>kind_</c> and its name in lower case; none for Thunder.</summary>
        static readonly string[] KindKeys = BuildKindKeys();

        static string[] BuildKindKeys()
        {
            var values = (SfxKind[])System.Enum.GetValues(typeof(SfxKind));
            int max = 0;
            foreach (var v in values) max = Mathf.Max(max, (int)v);
            var keys = new string[max + 1];
            foreach (var v in values) keys[(int)v] = v == SfxKind.Thunder ? null : "kind_" + v.ToString().ToLowerInvariant();
            return keys;
        }

        static float Noise() => Random.value * 2f - 1f;

        static AudioClip Make(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Thunder far off (SAN-148): a short crack, then a low rumble that rolls in swells and dies away.</summary>
        static AudioClip Thunder(float dur, int v)
        {
            int n = (int)(dur * Rate);
            var d = new float[n];
            float lp = 0f, lp2 = 0f, hp = 0f, peak = 1e-4f;
            float aLow = Mathf.Clamp01(2f * Mathf.PI * (95f + v * 25f) / Rate), aCrack = Mathf.Clamp01(2f * Mathf.PI * 1800f / Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise();
                lp += aLow * (nz - lp);
                lp2 += aLow * (lp - lp2);
                hp += aCrack * (nz - hp);
                float roll = 0.5f + 0.5f * Mathf.Sin(t * (4.3f + v * 1.7f) + 1.6f * Mathf.Sin(t * 1.1f + v));
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-t * 1.05f);
                float crack = Mathf.Exp(-t * 16f) * (v == 0 ? 0.45f : 0.25f);
                d[i] = lp2 * roll * env + hp * crack * 0.15f;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] *= 0.85f / peak;
            return Make("thunder", d);
        }

        static AudioClip Ambience(float dur)
        {
            int n = (int)(dur * Rate);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            float[] hits = { 0f, 0.5f, 4f, 4.5f, 5.25f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float gust = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / dur * 2f) * Mathf.Sin(2f * Mathf.PI * t / dur * 3f + 1f);
                float a = 0.006f + 0.01f * gust;
                lp += a * (Noise() - lp);
                lp2 += 0.02f * (lp - lp2);
                float wind = (lp - lp2) * 6f * gust;
                // slow taiko pulse: two strikes every 4 s
                float beat = 0f;
                foreach (var h in hits)
                {
                    float u = t - h;
                    if (u >= 0f && u < 0.6f) beat += Mathf.Sin(2f * Mathf.PI * (58f + 40f * Mathf.Exp(-u * 30f)) * u) * Mathf.Exp(-u * 7f) * (h % 4f == 0f ? 0.55f : 0.35f);
                }
                // loop-safe fade at the seam
                float seam = Mathf.Clamp01(Mathf.Min(t, dur - t) / 0.25f);
                d[i] = (wind * seam + beat) * 0.6f;
            }
            return Make("ambience", d);
        }
    }
}
