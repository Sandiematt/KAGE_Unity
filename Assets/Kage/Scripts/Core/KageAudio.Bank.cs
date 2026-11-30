using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sound-effect clips: every clip under Resources/Audio/SFX, banked by key. The fight's (Defence, Unarmed, Weapons, RageArts, Locomotion,
    /// Boss, Core) and the menus' click are baked by Assets/Kage/Editor/SfxSynth: the arena game's sounds, with ElevenLabs takes
    /// (Tools/sfx/combat) layered on the campaign's own moves. The HUD's, the other menu sounds and the stage ambience are recorded (ElevenLabs,
    /// Tools/sfx/manifest.py). A clip named
    /// <c>key_01</c>, <c>key_02</c> ... is one variant of <c>key</c>; a clip named <c>key</c> is its only one. A key plays its variants as a
    /// shuffle that never repeats the last one, with a little pitch and level jitter. A key with no clip plays its <see cref="SfxKind"/>
    /// fallback's baked <c>kind_</c> clip.
    /// </summary>
    public partial class KageAudio
    {
        /// <summary>Sound effects on (the Settings screen's Sound toggle, <c>SaveData.settings.sound</c>). Off silences every effect, recorded or synthesised.</summary>
        public static bool SfxOn = true;

        readonly Dictionary<string, AudioClip[]> _bank = new();
        readonly Dictionary<string, int> _lastVariant = new();
        readonly Dictionary<string, float> _lastPlayed = new();

        /// <summary>Keys whose clips are tonal (chimes, bells, gongs, stingers): no pitch jitter, so they stay in tune.</summary>
        static readonly HashSet<string> Steady = new()
        {
            "def_parry_perfect", "combat_ko", "hud_rage_ready", "hud_rage_cue_open", "hud_boss_phase", "hud_title_card", "hud_stage_clear",
            "hud_stage_fail", "hud_wave_clear", "hud_prompt_clear", "boss_phase_shift", "art_legendary_prism", "art_silent_fall",
            "wpn_tsubame_storm_max", "ui_splash_reveal", "ui_toast_normal", "ui_clue_hint", "ui_results_stamp", "amb_wind_taiko_loop",
            "kind_ko", "kind_gong", "kind_counter", "kind_perfectchime", "art_silent_stillness",
        };

        void LoadBank()
        {
            var groups = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/SFX"))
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

        /// <summary><see cref="PlayKey"/> in a category of the caller's choosing (a generic kind reused for something else).</summary>
        public bool PlayKeyIn(string key, SfxCategory id, float intensity = 1f, float pitch = 1f)
        {
            if (key == null || !_bank.TryGetValue(key, out var arr)) return false;
            if (!SfxOn) return true;
            var cat = Mix.Get(id);
            var voices = _voices[(int)id];
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(key, out float at) && now - at < 0.03f) return true;
            if (cat.cooldown > 0f && now - voices.last < cat.cooldown) return true;
            _lastPlayed[key] = now;
            voices.last = now;
            // two draws of UnityEngine.Random (pitch, variant), as the bank always made, so the cosmetic sequence moves as it always did
            float jitter = Random.Range(-1f, 1f);
            int i = Random.Range(0, Mathf.Max(1, arr.Length - 1));
            if (arr.Length > 1)
            {
                if (!_lastVariant.TryGetValue(key, out int last)) last = -1;
                if (last >= 0 && i >= last) i++;                     // never the variant that played last
                _lastVariant[key] = i;
            }
            else i = 0;
            bool steady = Steady.Contains(key);
            float level = steady ? 1f : 1f + cat.volumeJitter * (float)(2.0 * _levelRng.NextDouble() - 1.0);
            var s = voices.Next();
            s.pitch = pitch * (steady ? 1f : 1f + cat.pitchVariance * jitter);
            s.PlayOneShot(arr[i], cat.level * Mix.TrimOf(key) * Mathf.Clamp01(intensity) * level);
            if (cat.ducks) Duck();
            return true;
        }

        readonly System.Random _levelRng = new(11);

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
