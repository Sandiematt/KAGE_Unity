using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sound-effect clips: every clip under Resources/Audio/SFX, and the menus' under Content/CoreUI/Audio/SFX, banked by key. The fight's (Defence, Unarmed, Weapons, RageArts, Locomotion,
    /// Boss, Core) are edited from plates by Tools/sfx/foley/bake.py. A clip named
    /// <c>key_01</c>, <c>key_02</c> ... is one variant of <c>key</c>; a clip named <c>key</c> is its only one. A key plays its variants as a
    /// rotation from a random start, with a little pitch and level jitter. A key with no clip plays its <see cref="SfxKind"/>
    /// fallback's baked <c>kind_</c> clip.
    /// </summary>
    public partial class KageAudio
    {
        /// <summary>Sound effects on (the Settings screen's Sound toggle, <c>SaveData.settings.sound</c>). Off silences every effect.</summary>
        public static bool SfxOn = true;

        /// <summary>How loud the effects are, 0 to 1 (the Settings screen's Sound Effects volume), over the mix.</summary>
        public static float SfxVolume = 1f;

        readonly Dictionary<string, AudioClip[]> _bank = new();
        readonly Dictionary<string, int> _lastVariant = new();
        readonly Dictionary<string, double> _lastPlayed = new();

        /// <summary>Keep tonal cues in tune and authored bolt sequences in time.</summary>
        static readonly HashSet<string> Steady = new()
        {
            "boss_raikon_ascension", "boss_raikon_overload_pull", "boss_raikon_meteor",
            "boss_raikon_overload", "def_parry_perfect", "combat_ko", "hud_boss_phase", "hud_title_card", "hud_stage_clear",
            "hud_stage_fail", "hud_wave_clear", "hud_prompt_clear", "boss_phase_shift",
            "wpn_tsubame_storm_max", "ui_splash_reveal", "ui_toast_normal", "ui_toast_alert", "ui_clue_hint", "ui_results_stamp", "amb_wind_taiko_loop",
            "kind_ko", "kind_gong", "kind_counter", "kind_perfectchime",
            "boss_rem_blink_freeze", "boss_rem_scar_shard",
            AkariRings.RequiemBellKey, AkariRings.RequiemLastBellKey,
        };

        /// <summary>The fight's sounds, and the menus' (<see cref="CoreContent"/>).</summary>
        public static IEnumerable<AudioClip> Clips()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/SFX")) yield return clip;
            foreach (var clip in CoreContent.LoadAll<AudioClip>("Audio/SFX")) yield return clip;
        }

        void LoadBank()
        {
            var groups = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in Clips())
            {
                string key = KeyOf(clip.name);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
            foreach (var g in groups)
            {
                g.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                _bank[g.Key] = g.Value.ToArray();
            }
        }

        /// <summary>The bank key of a clip name: <c>move_dash_ground_02</c> is <c>move_dash_ground</c>.</summary>
        public static string KeyOf(string clipName)
        {
            int u = clipName.LastIndexOf('_');
            if (u > 0 && u == clipName.Length - 3 && char.IsDigit(clipName[u + 1]) && char.IsDigit(clipName[u + 2])) return clipName.Substring(0, u);
            return clipName;
        }

        /// <summary>True when the key has recorded clips.</summary>
        public bool Has(string key) => key != null && _bank.ContainsKey(key);

        /// <summary>How many recorded keys the bank holds.</summary>
        public int BankCount => _bank.Count;

        /// <summary>
        /// Plays a variant of <paramref name="key"/>'s clips in its category (<see cref="AudioMix.CategoryOf"/>): at the category's level, the
        /// key's trim and <paramref name="intensity"/> (0..1, how hard: a landing's force, a storm's power), with the category's pitch and
        /// volume jitter on top of <paramref name="pitch"/>, on the category's voices. False, and nothing plays, when the key has no clips.
        /// The same key asked twice within a few milliseconds plays once (two hit points landing on one frame), and a category with a
        /// cooldown skips a sound asked for too soon after its last (a run of footsteps). A parry or clash ducks movement and ambience.
        /// </summary>
        public bool PlayKey(string key, float intensity = 1f, float pitch = 1f) => PlayKeyIn(key, AudioMix.CategoryOf(key), intensity, pitch);

        /// <summary>Place a dry mono spot in the stereo field. The camera follows the fight.</summary>
        public bool PlayAt(Vector2 at, string key, SfxKind? fallback = null, float intensity = 1f, float pitch = 1f)
        {
            var camera = Camera.main;
            float pan = camera == null ? 0f : Pan(camera.WorldToViewportPoint(at).x);
            if (PlayKeyIn(key, AudioMix.CategoryOf(key), intensity, pitch, pan)) return true;
            if (fallback.HasValue) Play(fallback.Value, intensity);
            return false;
        }

        public static float Pan(float viewportX) => Mathf.Clamp(viewportX * 2f - 1f, -1f, 1f) * .32f;

        /// <summary><see cref="PlayKey"/> in a category of the caller's choosing (a generic kind reused for something else).</summary>
        public bool PlayKeyIn(string key, SfxCategory id, float intensity = 1f, float pitch = 1f, float pan = 0f)
        {
            if (key == null || !_bank.TryGetValue(key, out var arr)) return false;
            if (!SfxOn) return true;
            var cat = Mix.Get(id);
            var voices = _voices[(int)id] ?? BuildGroup(cat);
            double now = AudioSettings.dspTime;
            // The sky calls a new sword every two frames, even on a 1024-sample DSP buffer.
            double spacing = key == "boss_takashi_domain_gathers" ? .012 : .03;
            if (_lastPlayed.TryGetValue(key, out double at) && now >= at && now - at < spacing) return true;
            if (cat.cooldown > 0f && now >= voices.last && now - voices.last < cat.cooldown) return true;
            _lastPlayed[key] = now;
            voices.last = now;
            // Audio must never consume gameplay or VFX randomness.
            float jitter = (float)(_variation.NextDouble() * 2 - 1);
            int i = _variation.Next(arr.Length);
            if (arr.Length > 1)
            {
                if (_lastVariant.TryGetValue(key, out int last))
                    i = (last + 1) % arr.Length;
                _lastVariant[key] = i;
            }
            // Art pitches follow the frame choreography. Jitter can reverse a rising cut
            // or move a real-time eclipse relative to its picture.
            bool steady = key.StartsWith("def_parry_", System.StringComparison.Ordinal) || Steady.Contains(key) || key.StartsWith("art_", System.StringComparison.Ordinal);
            float level = steady ? 1f : 1f + cat.volumeJitter * (float)(2.0 * _variation.NextDouble() - 1.0);
            if (id is not (SfxCategory.Ambient or SfxCategory.Ui or SfxCategory.Splash)
                && (id != SfxCategory.Hud || key.StartsWith("boss_", System.StringComparison.Ordinal)))
                level *= _combatGain;
            voices.Start(arr[i], pitch * (steady ? 1f : 1f + cat.pitchVariance * jitter), pan,
                cat.level * Mix.TrimOf(key) * Mathf.Clamp01(intensity) * level, BusGain(cat));
            if (cat.ducks || key is "boss_phase_shift" or "boss_takashi_susanoo_burst"
                or "boss_takashi_domain_breaks" or "boss_takashi_domain_seal") Duck();
            return true;
        }

        readonly System.Random _variation = new(11);

        /// <summary>Plays <paramref name="key"/>'s clips, or <paramref name="fallback"/>'s (<c>kind_</c>) when it has none.</summary>
        public void Play(string key, SfxKind fallback, float intensity = 1f, float pitch = 1f)
        {
            if (!PlayKey(key, intensity, pitch)) Play(fallback, intensity);
        }

        /// <summary>Plays <paramref name="key"/>'s clips; silent when it has none.</summary>
        public void Play(string key, float intensity = 1f, float pitch = 1f) => PlayKey(key, intensity, pitch);

        /// <summary>The menus' player (GameFlow makes it, so the title, map, armory and pause sound outside a fight).</summary>
        public static KageAudio Menu { get; set; }

        /// <summary>A menu or HUD sound: through the menus' player, else the quick fight's. Silent when neither exists (tests, a bare scene).</summary>
        public static void PlayUi(string key)
        {
            var a = Menu != null ? Menu : KageGame.I != null ? KageGame.I.Audio : null;
            if (a != null) a.PlayKey(key);
        }
    }
}
