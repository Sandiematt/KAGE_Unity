using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Where a sound sits in the mix, loudest first. Parry and clash cut through everything; attacks and hits sit just under them so a parry
    /// stands out; dodges and dashes are a clear whoosh under the hits; movement (steps, jumps, landings, skids) stays low and grounded.
    /// The HUD, the menus and the stage ambience have their own.
    /// </summary>
    public enum SfxCategory { Parry, Attack, Dodge, Movement, Hud, Ui, Ambient, Swing, Tell, Splash, RingFoley, RingTail, RingImpact }

    /// <summary>
    /// The game's mix, in one place (Content/CoreUI/Audio/AudioMix.asset, read by <see cref="KageAudio"/> on every sound so a change made in the
    /// Inspector during Play mode is heard at once). Each <see cref="SfxCategory"/> has its level, its voice priority (lower wins a channel),
    /// its pitch and volume jitter, a cooldown between two of its sounds, and whether a parry ducks it. A parry or blade clash ducks the
    /// ducked categories (movement, ambience) by <see cref="duckDepth"/> for <see cref="duckHold"/>, then they come back over
    /// <see cref="duckRelease"/>. <see cref="trims"/> balance single keys inside their category (an accent layered on a hit, a rapid flurry).
    /// Which category a key is in is <see cref="CategoryOf"/>, by its name.
    /// </summary>
    [CreateAssetMenu(menuName = "Kage/Audio Mix", fileName = "AudioMix")]
    public class AudioMix : ScriptableObject
    {
        [Serializable]
        public class Category
        {
            public SfxCategory id;
            [Tooltip("This category's volume (1 = the clip at its full baked level).")]
            [Range(0f, 1f)] public float level = 1f;
            [Tooltip("AudioSource priority: 0 is the most important, 256 the least. A busy mix drops the least important voices first.")]
            [Range(0, 256)] public int priority = 128;
            [Tooltip("How many voices this category can sound at once.")]
            [Range(1, 32)] public int voices = 4;
            [Tooltip("Each play's pitch is shifted by up to this much either way (0.05 = ±5 %).")]
            [Range(0f, 0.2f)] public float pitchVariance = 0.04f;
            [Tooltip("Each play's volume is shifted by up to this much either way.")]
            [Range(0f, 0.2f)] public float volumeJitter = 0.03f;
            [Tooltip("The shortest gap between two sounds of this category, in seconds; one asked for sooner is skipped (0 = none).")]
            [Range(0f, 0.5f)] public float cooldown;
            [Tooltip("A parry or blade clash turns this category down for a moment.")]
            public bool ducked;
            [Tooltip("This category's sounds duck the ducked categories when they play (the parry and clash).")]
            public bool ducks;
        }

        [Serializable]
        public struct KeyTrim
        {
            [Tooltip("A sound key, or a pattern with * (wpn_*_swing*).")]
            public string key;
            [Range(0f, 1.5f)] public float trim;
        }

        [Tooltip("Every category's levels and voice rules.")]
        public Category[] categories = Defaults();

        [Header("Parry ducking")]
        [Tooltip("How far a parry turns the ducked categories down (0.55 = to 45 % of their level).")]
        [Range(0f, 1f)] public float duckDepth = 0.55f;
        [Tooltip("How quickly the duck comes in, in seconds.")]
        [Range(0f, 0.1f)] public float duckAttack = 0.012f;
        [Tooltip("How long the duck holds, in seconds.")]
        [Range(0f, 1f)] public float duckHold = 0.15f;
        [Tooltip("How long the ducked sounds take to come back, in seconds.")]
        [Range(0.01f, 1f)] public float duckRelease = 0.2f;

        [Header("Single keys")]
        [Tooltip("A key's own trim on top of its category's level (first match wins).")]
        public KeyTrim[] trims = DefaultTrims();

        // ------------------------------------------------------------------------------------------------ the current mix

        static AudioMix _current;

        /// <summary>The mix in use: Content/CoreUI/Audio/AudioMix, or these defaults when the asset is missing (a bare test).</summary>
        public static AudioMix Current
        {
            get
            {
                if (_current == null)
                {
                    _current = CoreContent.Load<AudioMix>("Audio/AudioMix");
                    if (_current == null)
                    {
                        _current = CreateInstance<AudioMix>();
                        _current.hideFlags = HideFlags.DontSave;
                    }
                }
                return _current;
            }
            set => _current = value;
        }

        public Category Get(SfxCategory id)
        {
            if (categories != null)
                foreach (var c in categories)
                    if (c != null && c.id == id) return c;
            foreach (var c in Defaults())
                if (c.id == id) return c;
            return new Category { id = id };
        }

        readonly Dictionary<string, float> _trimCache = new();
        Regex[] _trimRx;
        KeyTrim[] _trimRxOf;

        /// <summary>The key's trim (1 when no entry matches).</summary>
        public float TrimOf(string key)
        {
            if (key == null || trims == null || trims.Length == 0) return 1f;
            if (_trimRxOf != trims || _trimRx == null || _trimRx.Length != trims.Length)
            {
                _trimRx = new Regex[trims.Length];
                for (int i = 0; i < trims.Length; i++)
                    _trimRx[i] = new Regex("^" + Regex.Escape(trims[i].key ?? "").Replace("\\*", ".*") + "$", RegexOptions.CultureInvariant);
                _trimRxOf = trims;
                _trimCache.Clear();
            }
            if (_trimCache.TryGetValue(key, out float t)) return t;
            t = 1f;
            for (int i = 0; i < trims.Length; i++)
                if (_trimRx[i].IsMatch(key)) { t = trims[i].trim; break; }
            _trimCache[key] = t;
            return t;
        }

        void OnValidate()
        {
            _trimRx = null;
            _trimCache.Clear();
        }

        // ------------------------------------------------------------------------------------------------ which category a key is in

        /// <summary>
        /// A key's category, by its name (the bank's keys, KageAudio.Bank.cs; <c>kind_</c> keys are the <see cref="SfxKind"/> clips):
        /// <list type="bullet">
        /// <item><b>Parry</b>: Kage's parry and perfect parry, a foe's parry, the blade clash and their kinds.</item>
        /// <item><b>Dodge</b>: the dashes, the backstep and the slide, the perfect dodge, Tsubame's dash cancel.</item>
        /// <item><b>Movement</b>: jumps, landings, heavy steps, skids, a body settling after a fall.</item>
        /// <item><b>Hud</b> / <b>Ui</b> / <b>Ambient</b>: <c>hud_</c> (but the rage arts' screen crack and shatter), <c>ui_</c>, <c>amb_</c>,
        /// and a boss's phase change.</item>
        /// <item><b>Swing</b>: the air and blade passes that duck behind parries.</item>
        /// <item><b>Attack</b>: hits, guards, throws, counters and Raikon's lightning.</item>
        /// </list>
        /// </summary>
        public static SfxCategory CategoryOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return SfxCategory.Attack;
            switch (key)
            {
                case "boss_akari_wrist": case "boss_akari_ring_whip": case "boss_akari_ring_return":
                case "boss_akari_ring_step": case "boss_akari_ring_saw": case "boss_akari_ring_wave":
                    return SfxCategory.RingFoley;
                case "boss_akari_ring_tail": return SfxCategory.RingTail;
                case "boss_akari_ring_burst": case "boss_akari_heart_open": case "boss_akari_prison_shatter":
                case "boss_akari_ring_clang_heavy": case "boss_akari_requiem_last":
                    return SfxCategory.RingImpact;
                case "boss_takashi_susanoo_gold": case "boss_takashi_susanoo_glint":
                case "boss_takashi_domain_dives": case "boss_takashi_domain_line":
                case "boss_rem_glint": case "boss_rem_claw_warn": case "boss_rem_blink_freeze": case "boss_rem_scar_mark":
                    return SfxCategory.Tell;
                case "boss_takashi_deflect_palm": case "boss_takashi_deflect_steel":
                case "boss_akari_blade_catch": return SfxCategory.Parry;
                case "boss_akari_requiem_bell": return SfxCategory.Hud;
                case "boss_akari_purple_plant": case "boss_akari_ivory_floor": return SfxCategory.Tell;
                case "def_guard_broken_player": case "def_guard_break_foe": case "ultimate_stomp":
                case "def_bokken": case "def_parry_kage": case "def_parry_perfect": case "def_parry_foe":
                case "def_parry_kannuki": case "def_parry_hibari": case "def_parry_tetsugan":
                case "def_parry_yamaneko": case "def_parry_shiranui": case "def_parry_kurokiba":
                case "def_parry_nisshoku": case "def_parry_ryujin": case "def_parry_tenkai":
                case "kind_clang": case "kind_clashring": case "kind_foeparry": case "kind_perfectchime":
                    return SfxCategory.Parry;
                case "move_dash_ground": case "move_dash_air": case "move_backstep": case "move_shadow_slide":
                case "def_perfect_dodge": case "wpn_tsubame_dash_cancel": case "kind_whoosh": case "kind_timeslice":
                    return SfxCategory.Dodge;
                case "move_jump": case "move_air_jump": case "move_land_light": case "move_land_heavy": case "move_heavy_step":
                case "move_skid": case "body_down": case "kind_land": case "boss_raikon_ground_scrape":
                    return SfxCategory.Movement;
                case "boss_raikon_swing": case "boss_raikon_draw": case "boss_raikon_air_shear":
                case "boss_raikon_needle": case "boss_raikon_meteor":
                    return SfxCategory.Swing;
                case "hud_screen_crack": case "hud_screen_shatter":
                    return SfxCategory.Attack;
                case "boss_phase_shift": case "kind_gong":
                    return SfxCategory.Hud;
            }
            if (key.StartsWith("swing_", StringComparison.Ordinal)) return SfxCategory.Swing;
            if (key.StartsWith("tell_", StringComparison.Ordinal) || key == "def_answer_tell" ||
                key.Contains("_tell_") || key.Contains("_charge_")) return SfxCategory.Tell;
            if (key.StartsWith("hud_", StringComparison.Ordinal)) return SfxCategory.Hud;
            if (key.StartsWith("ui_", StringComparison.Ordinal)) return SfxCategory.Ui;
            if (key.StartsWith("amb_", StringComparison.Ordinal)) return SfxCategory.Ambient;
            if (key.StartsWith("move_", StringComparison.Ordinal)) return SfxCategory.Movement;
            return SfxCategory.Attack;
        }

        // ------------------------------------------------------------------------------------------------ defaults

        /// <summary>The hierarchy: parry 1.0, attacks and hits 0.8, dodges 0.5, movement 0.25.</summary>
        public static Category[] Defaults() => new[]
        {
            new Category { id = SfxCategory.Parry, level = 1f, priority = 16, voices = 6, pitchVariance = 0.02f, volumeJitter = 0f, ducks = true },
            new Category { id = SfxCategory.Attack, level = 0.8f, priority = 64, voices = 12, pitchVariance = 0.04f, volumeJitter = 0.04f },
            new Category { id = SfxCategory.Dodge, level = 0.5f, priority = 110, voices = 4, pitchVariance = 0.05f, volumeJitter = 0.03f, cooldown = 0.05f },
            new Category { id = SfxCategory.Movement, level = 0.25f, priority = 180, voices = 4, pitchVariance = 0.08f, volumeJitter = 0.03f, cooldown = 0.08f, ducked = true },
            new Category { id = SfxCategory.Hud, level = 0.8f, priority = 40, voices = 4, pitchVariance = 0f, volumeJitter = 0f },
            new Category { id = SfxCategory.Ui, level = 0.55f, priority = 40, voices = 4, pitchVariance = 0.02f, volumeJitter = 0f },
            new Category { id = SfxCategory.Splash, level = .76f, priority = 40, voices = 3, pitchVariance = 0f, volumeJitter = 0f },
            new Category { id = SfxCategory.Swing, level = 0.45f, priority = 115, voices = 4, pitchVariance = .045f, cooldown = .025f, ducked = true },
            new Category { id = SfxCategory.Tell, level = .72f, priority = 28, voices = 5, pitchVariance = .02f, volumeJitter = 0f },
            new Category { id = SfxCategory.Ambient, level = 0.6f, priority = 200, voices = 2, pitchVariance = 0.04f, volumeJitter = 0.03f, ducked = true },
            new Category { id = SfxCategory.RingFoley, level = .48f, priority = 125, voices = 3, pitchVariance = .03f, volumeJitter = .065f, cooldown = .022f, ducked = true },
            new Category { id = SfxCategory.RingTail, level = .38f, priority = 145, voices = 2, pitchVariance = .025f, volumeJitter = .05f, cooldown = .095f, ducked = true },
            new Category { id = SfxCategory.RingImpact, level = .8f, priority = 36, voices = 3, pitchVariance = .025f, volumeJitter = .035f, ducks = true },
        };

        /// <summary>The keys that sit under their category's level (the old call sites' balance, moved here).</summary>
        public static KeyTrim[] DefaultTrims() => new[]
        {
            // accents and layers that sound with a hit, not instead of it
            new KeyTrim { key = "off_counter_hit", trim = 0.85f },
            new KeyTrim { key = "off_crit_accent", trim = 0.75f },
            new KeyTrim { key = "boss_raikon_spark", trim = 0.6f },
            new KeyTrim { key = "boss_raikon_swing", trim = 0.85f },         // under the hit it leads into
            new KeyTrim { key = "boss_raikon_saya", trim = 0.65f },
            new KeyTrim { key = "boss_raikon_ignite", trim = 0.72f },
            new KeyTrim { key = "boss_raikon_drag", trim = 0.74f },
            new KeyTrim { key = "boss_raikon_pillar", trim = 0.72f },
            new KeyTrim { key = "boss_raikon_residue", trim = 0.78f },
            new KeyTrim { key = "boss_raikon_tell_steel", trim = 0.74f },
            new KeyTrim { key = "boss_raikon_tell_eye", trim = 0.90f },
            new KeyTrim { key = "boss_raikon_tell_aura", trim = 0.73f },
            // Quiet tells and repeated textures precede the broader boss trims (first match wins).
            new KeyTrim { key = "boss_*_tell_*", trim = 0.64f },
            new KeyTrim { key = "boss_*_charge_*", trim = 0.55f },
            new KeyTrim { key = "boss_*_blink*", trim = 0.68f },
            new KeyTrim { key = "boss_raikon_cloud_gather", trim = 0.64f },
            new KeyTrim { key = "boss_raikon_mark_static", trim = 0.60f },
            new KeyTrim { key = "boss_raikon_overload_pull", trim = 0.70f },
            new KeyTrim { key = "boss_raikon_ground_scrape", trim = 0.70f },
            new KeyTrim { key = "boss_hisame_mist_static", trim = 0.59f },
            new KeyTrim { key = "boss_raikon_arc_slice", trim = 0.80f },
            new KeyTrim { key = "boss_raikon_arc_wheel", trim = 0.80f },
            new KeyTrim { key = "boss_kuroe_*", trim = 0.90f },
            new KeyTrim { key = "boss_garan_*", trim = 0.90f },
            // Act III's were made 2 to 6 dB under Act II's (measured in the files): these bring them up to it, the two silent ones a little less
            new KeyTrim { key = "boss_nagi_note", trim = 0.90f },
            new KeyTrim { key = "boss_gonryu_*", trim = 1.15f },
            new KeyTrim { key = "boss_shizune_*", trim = 1.35f },
            new KeyTrim { key = "boss_moro_*", trim = 1.20f },
            new KeyTrim { key = "boss_nagi_*", trim = 1.15f },
            new KeyTrim { key = "boss_soma_*", trim = 1.35f },
            new KeyTrim { key = "boss_hisame_*", trim = 0.89f },
            new KeyTrim { key = "boss_shiden_*", trim = 0.90f },
            new KeyTrim { key = "def_answer_tell", trim = 0.75f },
            new KeyTrim { key = "wpn_shizuka_saya_click", trim = 0.75f },
            new KeyTrim { key = "wpn_shizuka_silent_cut_small", trim = 0.75f },
            new KeyTrim { key = "art_earth_rise", trim = 0.8f },
            new KeyTrim { key = "art_cutin_freeze", trim = .28f },         // leave the first material of each art audible
            // the HUD's and menus' own balance
            new KeyTrim { key = "hud_wave_start", trim = 0.75f },
            new KeyTrim { key = "hud_wave_clear", trim = 0.8f },
            new KeyTrim { key = "hud_combo_milestone", trim = 0.75f },
            new KeyTrim { key = "hud_rage_ready", trim = 0.9f },
            new KeyTrim { key = "hud_title_card", trim = 0.9f },
            new KeyTrim { key = "hud_pause_*", trim = 0.65f },
            new KeyTrim { key = "ui_ink_wipe", trim = 0.8f },
            new KeyTrim { key = "ui_nav_back", trim = 0.8f },
            // the courtyard wind loop under the fight
            new KeyTrim { key = "amb_wind_taiko_loop", trim = 0.67f },
        };
    }
}
