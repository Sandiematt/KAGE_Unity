using UnityEngine;

namespace Kage
{
    /// <summary><c>Clang</c> is Kage's parry (a bright ringing steel), <c>FoeParry</c> a foe's parry of his blow (lower, harsher, a warning).</summary>
    public enum SfxKind { Whoosh, SwordWhoosh, Hit, HitHeavy, Slash, Block, Thud, Land, Grab, KO, Counter, Crescent, Ultimate, Gong, Clang, FoeParry, PerfectChime, Shatter, TimeSlice, ClashRing, PunishConfirm, Thunder }

    /// <summary>
    /// The game's sound effects: clips under Resources/Audio/SFX, played by key (<see cref="Play(string, SfxKind, float)"/>, KageAudio.Bank.cs).
    /// The combat clips are baked by Tools/sfx/foley/bake.py. A <see cref="SfxKind"/>
    /// plays its baked <c>kind_</c> clip.
    /// Every sound plays in its <see cref="SfxCategory"/>, at the levels, priorities and jitter of the <see cref="AudioMix"/> (KageAudio.Mix.cs).
    /// </summary>
    public partial class KageAudio : MonoBehaviour
    {
        AudioSource _ambience;
        float _combatGain = 1f;

        // The layered boss cues can coincide with steel, a weapon accent and
        // a break. Leave the score, ambience and menu sliders independent.
        internal void SetOpponent(string id)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Web Audio bypasses the listener filter. Reserve another 3 dB.
            const float gain = .32f;
#else
            const float gain = .46f;
#endif
            _combatGain = HollowEchoes.Original(id) is Akari.Id or Takashi.Id or CorruptedRem.Id ? gain : 1f;
        }

        void Awake()
        {
            if (Application.isPlaying) MasterLimiter.Install();
            LoadBank();
            BuildVoices();
            if (!_bank.TryGetValue("amb_wind_taiko_loop", out var wind)) return;
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = wind[0];
            _ambience.loop = true;
            _ambience.priority = Mix.Get(SfxCategory.Ambient).priority;
            _ambience.volume = AmbienceVolume(BusGain(Mix.Get(SfxCategory.Ambient)));
            _ambience.Play();
        }

        /// <summary>
        /// The looping courtyard wind. The campaign keeps it off on the pre-fight loadout, where the menu theme plays, and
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

        public void Play(SfxKind k, float intensity = 1f) => PlayKey(KindKeys[(int)k], intensity);

        public void Play(SfxKind k, SfxCategory category, float intensity = 1f) =>
            PlayKeyIn(KindKeys[(int)k], category, intensity);

        static readonly string[] KindKeys = BuildKindKeys();

        static string[] BuildKindKeys()
        {
            var values = (SfxKind[])System.Enum.GetValues(typeof(SfxKind));
            int max = 0;
            foreach (var v in values) max = Mathf.Max(max, (int)v);
            var keys = new string[max + 1];
            foreach (var v in values) keys[(int)v] = v == SfxKind.Thunder ? "amb_thunder_distant" : "kind_" + v.ToString().ToLowerInvariant();
            return keys;
        }
    }
}
