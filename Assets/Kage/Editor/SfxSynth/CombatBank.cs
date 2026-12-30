using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// One layer of a clip: an arena sound (<see cref="arena"/>, an <see cref="ArenaSounds"/> name) or, when that is null, the clip's own
    /// ElevenLabs take. <see cref="pitch"/> is the arena sound's own pitch option; <see cref="speed"/> varispeeds the layer; <see cref="gain"/>
    /// scales it on the shared bus (arena layers keep the browser's own levels at 1); <see cref="at"/> starts it later, in seconds.
    /// </summary>
    public sealed class Layer
    {
        public string arena;
        public double pitch = 1.0, speed = 1.0, gain = 1.0, at;
    }

    /// <summary>
    /// One key of the bank (KageAudio.Bank.cs plays it by that name): its folder under Resources/Audio/SFX, how many variants to write, its
    /// layers, and for a key with an ElevenLabs layer, the prompt its takes were generated from (Tools/sfx/combat.py reads them from here).
    /// </summary>
    public sealed class ClipDef
    {
        public string key, folder;
        public int variants;
        public Layer[] layers;
        /// <summary>The ElevenLabs prompt and the length asked for. Null: an arena-only key.</summary>
        public string prompt;
        public double seconds;
        /// <summary>How many takes the clip keeps (its variants cycle through them).</summary>
        public int takes;
        /// <summary>True for a blow: the take is cut to start on its transient, not on its first sound (a swing or a swell keeps its lead-in).</summary>
        public bool hit;
        /// <summary>The take's level against the arena layers' peak, in dB.</summary>
        public double takeDb;
        /// <summary>How far the take's spectrum is pulled onto the arena layers' (0 = left alone, 1 = matched band for band).</summary>
        public double match = 0.5;
        /// <summary>Final peak level, dB below -1 dBFS.</summary>
        public double trimDb;
        /// <summary>The pitch spread across the variants (the browser jittered its hits by 0.92 to 1.08).</summary>
        public double jitter = 0.04;
        /// <summary>A recorded clip the owner supplied (Tools/sfx/combat/recorded): its take plays as it is, no arena layer, no match, no compressor.</summary>
        public bool recorded;
        /// <summary>An ElevenLabs key: it has a prompt, and Tools/sfx/combat/combat.py generates and picks its takes.</summary>
        public bool HasPrompt => prompt != null;
        /// <summary>A key with a take file in Tools/sfx/combat/takes (an ElevenLabs take or a recorded clip).</summary>
        public bool HasTake => prompt != null || recorded;
    }

    /// <summary>
    /// Every combat sound the campaign plays, rebuilt on the arena game's (E:/PROJECTS/KAGE/KAGE) sound. Keys the arena already had a sound
    /// for play it exactly (a punch is the arena's <c>punch</c>, Kage's parry its <c>parry</c>, a blade's guard its <c>clang</c>). Keys the
    /// campaign added (the weapons' own swings and cuts, the defence specials, Raikon) layer an ElevenLabs take, prompted as
    /// plain foley (isolated sound effect, no voice, no vocals), over the arena sound the browser played on that beat; the take is EQ-matched toward that sound and
    /// both run through the arena's master compressor together, so the whole set comes out of one mixer.
    /// </summary>
    public static class CombatBank
    {
        /// <summary>The folders this bake owns: it clears their WAVs and writes every clip in them.</summary>
        public static readonly string[] Folders = { "Defence", "Unarmed", "Weapons", "RageArts", "Locomotion", "Boss", "Core" };

        /// <summary>The UI clips this bake writes (the folder's other clips are ElevenLabs takes, Tools/sfx/finish.py).</summary>
        public static readonly string[] UiKeys = { "ui_nav_confirm" };

        static readonly List<ClipDef> Defs = new List<ClipDef>();

        public static IReadOnlyList<ClipDef> All()
        {
            if (Defs.Count == 0) Build();
            return Defs;
        }

#if UNITY_EDITOR
        /// <summary>Bakes only Akari's ring clips into Resources/Audio/SFX/Boss without disturbing the rest of the shipped bank.</summary>
        [MenuItem("Kage/Audio/Legacy/Bake Akari Ring Sounds")]
        public static void BakeAkari()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode before baking Akari's ring sounds.");
                return;
            }
            string root = Path.GetFullPath("Assets/Kage/Resources/Audio/SFX");
            int count = 0;
            foreach (var d in All())
            {
                if (!d.key.StartsWith("boss_akari_", StringComparison.Ordinal)) continue;
                for (int v = 0; v < d.variants; v++)
                {
                    string name = d.variants > 1 ? $"{d.key}_{v + 1:00}" : d.key;
                    ulong h = 1469598103934665603UL;
                    foreach (char c in name) { h ^= c; h *= 1099511628211UL; }
                    var clip = CombatBake.Render(d, v, null);
                    Wav.Write(Path.Combine(root, d.folder, name + ".wav"), clip, (int)(h & 0x7fffffff));
                    count++;
                }
            }
            Debug.Log($"baked {count} Akari ring clips into {root}/Boss");
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }
#endif

        static Layer A(string name, double pitch = 1.0, double gain = 1.0, double at = 0.0, double speed = 1.0) =>
            new Layer { arena = name, pitch = pitch, gain = gain, at = at, speed = speed };

        static Layer Take(double at = 0.0) => new Layer { arena = null, at = at };

        /// <summary>An arena-only key.</summary>
        static ClipDef K(string key, string folder, int variants, params Layer[] layers)
        {
            var d = new ClipDef { key = key, folder = folder, variants = variants, layers = layers };
            Defs.Add(d);
            return d;
        }

        /// <summary>A key with an ElevenLabs take over its arena layers.</summary>
        static ClipDef E(string key, string folder, int variants, double seconds, string prompt, params Layer[] layers)
        {
            var all = new List<Layer>(layers) { Take() };
            var d = new ClipDef { key = key, folder = folder, variants = variants, layers = all.ToArray(), prompt = prompt, seconds = seconds, takes = variants > 1 ? 2 : 1 };
            Defs.Add(d);
            return d;
        }

        /// <summary>A recorded clip, as supplied: its take (Tools/sfx/combat/takes/&lt;key&gt;_01.wav) trimmed, folded to mono and normalised.</summary>
        static ClipDef R(string key, string folder, int variants)
        {
            var d = new ClipDef { key = key, folder = folder, variants = variants, layers = new[] { Take() }, recorded = true, takes = 1, match = 0.0 };
            Defs.Add(d);
            return d;
        }

        static ClipDef Hit(this ClipDef d, double takeDb = -2.0) { d.hit = true; d.takeDb = takeDb; return d; }
        static ClipDef Over(this ClipDef d, double takeDb) { d.takeDb = takeDb; return d; }
        static ClipDef Match(this ClipDef d, double m) { d.match = m; return d; }
        static ClipDef Trim(this ClipDef d, double db) { d.trimDb = db; return d; }
        static ClipDef Jitter(this ClipDef d, double j) { d.jitter = j; return d; }

        // Said once, at the end of every prompt: plain foley words (naming a character, a move or "anime" drew shouted onomatopoeia
        // from the model), and the explicit ask for no voice.
        const string Style = ", foley, close and dry, isolated sound effect, no voice, no vocals";

        static void Build()
        {
            Locomotion();
            Unarmed();
            Defence();
            Weapons();
            Requiem();
            Boss();
            Core();
            Ui();
        }

        // ============================================================================================ arena only

        static void Locomotion()
        {
            const string F = "Locomotion";
            K("move_dash_ground", F, 3, A("dash"));
            K("move_dash_air", F, 2, A("dash", speed: 1.2), A("djump", gain: 0.5));
            K("move_backstep", F, 2, A("dash", speed: 0.85));
            K("move_shadow_slide", F, 2, A("whoosh"), A("smoke", gain: 0.5));
            K("move_jump", F, 2, A("jump"));
            K("move_air_jump", F, 2, A("djump"));
            K("move_land_light", F, 2, A("land"));
            K("move_land_heavy", F, 2, A("land", speed: 0.85), A("slam", gain: 0.35));
            K("move_heavy_step", F, 3, A("land", speed: 0.8), A("stamp", gain: 0.2));
            K("move_skid", F, 2, A("dash", speed: 0.6), A("smoke", gain: 0.5, speed: 1.5));
            K("body_bounce", F, 2, A("slam", gain: 0.6), A("land"));
            K("body_down", F, 2, A("land"), A("smoke", gain: 0.4));
            K("throw_grab", F, 2, A("grab"));
            K("throw_slam", F, 1, A("slam"), A("punch", gain: 0.5));
            K("throw_nograb", F, 1, A("block"), A("grab", gain: 0.5));
        }

        static void Unarmed()
        {
            const string F = "Unarmed";
            K("unarmed_punch_hit", F, 3, A("punch")).Jitter(0.08);
            K("unarmed_punch_heavy", F, 2, A("heavy")).Jitter(0.08);
            K("unarmed_kick_hit", F, 3, A("kick")).Jitter(0.08);
            K("unarmed_kick_heavy", F, 2, A("heavy", pitch: 0.9), A("kick", gain: 0.5)).Jitter(0.08);
            K("unarmed_hilt_hit", F, 2, A("punch"), A("block", gain: 0.8)).Jitter(0.08);
        }

        static void Core()
        {
            // The game's generic kinds (KageAudio's SfxKind): KageAudio.Play(SfxKind) plays kind_<name>.
            const string F = "Core";
            K("kind_whoosh", F, 3, A("whoosh"));
            K("kind_swordwhoosh", F, 3, A("swing"));
            K("kind_hit", F, 3, A("punch")).Jitter(0.08);
            K("kind_hitheavy", F, 2, A("heavy")).Jitter(0.08);
            K("kind_slash", F, 3, A("slash")).Jitter(0.08);
            K("kind_block", F, 2, A("block"));
            K("kind_thud", F, 2, A("kick", pitch: 0.8));
            K("kind_land", F, 2, A("land"));
            K("kind_grab", F, 1, A("grab"));
            K("kind_ko", F, 1, A("ko"));
            K("kind_counter", F, 1, A("parry", pitch: 1.2));
            K("kind_crescent", F, 1, A("heavyswing"));
            K("kind_ultimate", F, 1, A("teleport", speed: 0.55), A("charge"));
            K("kind_gong", F, 1, A("round"));
            K("kind_clang", F, 2, A("parry"));
            K("kind_foeparry", F, 2, A("clang", pitch: 0.8));
            K("kind_perfectchime", F, 1, A("parry", pitch: 1.2));
            K("kind_shatter", F, 2, A("guardbreak"));
            K("kind_timeslice", F, 1, A("whoosh", speed: 1.4), A("teleport", gain: 0.5));
            K("kind_clashring", F, 2, A("clang"));
            K("kind_punishconfirm", F, 1, A("block", speed: 1.6));
        }

        static void Ui()
        {
            // The menus' click (UiNav): the arena's own click, rendered clean at full resolution. No hover sound.
            K("ui_nav_confirm", "UI", 1, A("ui")).Jitter(0.0).Trim(-4.0);
        }

        // ============================================================================================ arena + ElevenLabs

        static void Defence()
        {
            const string F = "Defence";
            K("def_block_blade", F, 3, A("clang"));
            K("def_block_blunt", F, 2, A("block"));
            K("def_parry_kage", F, 3, A("parry")).Jitter(0.02);
            K("def_parry_foe", F, 2, A("clang", pitch: 0.78), A("block", gain: 0.7));
            K("combat_ko", F, 1, A("ko"));
            K("off_counter_hit", F, 2, A("impact", gain: 0.8));
            K("proj_kunai_throw", F, 2, A("throw"));

            E("def_parry_perfect", F, 2, 0.8, "Two steel blades colliding, a bright metallic shing with a long crystalline ring and sparkling high chimes" + Style,
                A("parry")).Hit(-3.0).Jitter(0.0);
            E("def_answer_tell", F, 1, 0.5, "Single short high glass ting, one bright crystal ping" + Style,
                A("orb", pitch: 1.9)).Hit(-2.0);
            E("def_counter_catch", F, 2, 0.6, "Steel blade catching another with a quick metallic clink, then a fast sword swish through air" + Style,
                A("clang", pitch: 1.3), A("swing", pitch: 1.2, at: 0.06)).Hit(-2.0);
            E("def_guard_break_foe", F, 2, 0.8, "Heavy steel plate cracking apart, a sharp shattering crack with a deep punchy thud" + Style,
                A("guardbreak")).Hit(-1.0);
            E("def_guard_broken_player", F, 1, 1.0, "Thick metal shield cracking, a deep heavy crack followed by a wobbling metallic ringing tone" + Style,
                A("guardbreak", speed: 0.85), A("impact", gain: 0.4)).Hit(-1.0);
            E("def_perfect_dodge", F, 2, 0.8, "Quick airy whoosh rushing past, rising into a shimmering high glass ring" + Style,
                A("teleport"), A("whoosh", gain: 0.6)).Over(-1.0);
            E("def_sword_break", F, 1, 1.0, "Steel katana blade snapping in two, a sharp metallic crack and tinkling steel fragments falling" + Style,
                A("clang", pitch: 1.6), A("guardbreak", gain: 0.5)).Hit(-1.0);
            E("off_crit_accent", F, 2, 0.5, "Sharp electric crack, a bright snappy spark discharge" + Style,
                A("slash", pitch: 1.5, gain: 0.6)).Hit(-2.0);
            E("off_whiff_punish", F, 2, 0.5, "Short bright metallic tick, a quick steel snap" + Style,
                A("clang", pitch: 1.6, gain: 0.6), A("block", speed: 1.4)).Hit(-2.0);
        }

        static void Weapons()
        {
            // No swings: attacks start silent (Fighter.Sfx.cs PlaySwingSfx); the hits, guards and specials carry the weapons.
            const string F = "Weapons";
            // Mumei: the plain katana.
            E("wpn_mumei_hit_light", F, 3, 0.5, "Sword blade slicing, a sharp clean cut with a bright metallic edge" + Style, A("slash")).Hit().Jitter(0.06);
            E("wpn_mumei_hit_heavy", F, 2, 0.6, "Heavy sword slash impact, a deep punchy cut with a short metallic clang" + Style,
                A("slash", pitch: 0.85), A("heavy", gain: 0.6)).Hit().Jitter(0.06);
            E("wpn_katana_crescent_cast", F, 1, 0.8, "Sharp swooshing energy blade launched through air, a bright rising whoosh" + Style, A("heavyswing"));

            // Kagetsu: the hot crimson edge.
            E("wpn_kagetsu_hit_light", F, 3, 0.5, "Burning blade slicing, a sharp cut with a burst of crackling embers" + Style, A("slash")).Hit().Jitter(0.06);
            E("wpn_kagetsu_hit_heavy", F, 2, 0.7, "Heavy flaming blade impact, a powerful cut with a fiery burst" + Style,
                A("slash", pitch: 0.85), A("heavy", gain: 0.5)).Hit().Jitter(0.06);
            E("wpn_kagetsu_iai_counter", F, 1, 0.8, "Katana drawn fast from a scabbard, a quick metal scrape into a sharp slicing cut" + Style,
                A("clang", pitch: 1.3), A("slash", at: 0.08));

            // Shizuka: iaijutsu, everything from the scabbard.
            E("wpn_shizuka_saya_click", F, 2, 0.5, "Katana sliding back into a wooden scabbard, ending in a crisp click" + Style, A("block", speed: 1.6)).Hit(-1.0);
            E("wpn_shizuka_silent_cut_small", F, 1, 0.6, "Razor sharp blade slice with a crisp high metallic ring" + Style, A("slash", pitch: 1.35)).Hit();
            E("wpn_shizuka_silent_cut_big", F, 1, 1.0, "Massive sword slash with a deep booming impact" + Style,
                A("impact"), A("slash", pitch: 1.2)).Hit(-1.0);
            E("wpn_shizuka_iai_counter", F, 1, 0.8, "Fast sword slash followed by the crisp click of a scabbard" + Style,
                A("clang", pitch: 1.4), A("slash", at: 0.06));

            // Tsubame: twin daggers, fast and charged.
            E("wpn_tsubame_hit_light", F, 3, 0.5, "Small electrified blade cutting, a quick sharp slice with an electric zap" + Style, A("slash", pitch: 1.3)).Hit().Jitter(0.06);
            E("wpn_tsubame_hit_heavy", F, 2, 0.6, "Two quick electrified blade cuts with a crackling lightning zap" + Style,
                A("slash", pitch: 1.2), A("slash", pitch: 1.4, at: 0.045)).Hit().Jitter(0.06);
            E("wpn_tsubame_dash_cancel", F, 2, 0.5, "Quick electric zip whoosh, a fast crackling streak" + Style, A("dash", speed: 1.5), A("teleport", gain: 0.6));
            E("wpn_tsubame_storm_max", F, 1, 1.5, "Crackling electricity surging stronger and stronger, ending in a bright metallic ring" + Style, A("thunder", pitch: 1.4));

            // Mizuchi: the water spear.
            E("wpn_mizuchi_hit_inner", F, 2, 0.5, "Wooden staff striking hard, a solid wooden thwack" + Style, A("block"), A("punch", gain: 0.7)).Hit().Jitter(0.06);
            E("wpn_mizuchi_hit_normal", F, 3, 0.5, "Wet blade slicing, a sharp cut with a watery splash" + Style, A("slash", pitch: 0.95)).Hit().Jitter(0.06);
            E("wpn_mizuchi_hit_tip", F, 2, 0.6, "Spear tip stabbing, a sharp piercing hit with a bright splash" + Style,
                A("slash", pitch: 1.25), A("clang", pitch: 1.5, gain: 0.4)).Hit().Jitter(0.06);
            E("wpn_mizuchi_counter_riposte", F, 1, 0.8, "Steel deflect clang turning into a rushing water swing" + Style,
                A("clang"), A("swing", at: 0.14));

            // Yamigama: the chain-sickle.
            E("wpn_yamigama_hit_hook", F, 2, 0.5, "Hooked blade cutting, a sharp slice with a metal chain rattle" + Style, A("slash"), A("chain", gain: 0.7)).Hit().Jitter(0.06);
            E("wpn_yamigama_hit_reap", F, 2, 0.7, "Heavy curved blade slash, a deep tearing cut with a short metallic scrape" + Style,
                A("slash", pitch: 0.8), A("heavy", gain: 0.4)).Hit().Jitter(0.06);

            // Onikiri: the iron cleaver.
            E("wpn_onikiri_hit_light", F, 3, 0.5, "Heavy cleaver chopping, a thick meaty impact with a metal clank" + Style,
                A("heavy", pitch: 1.1), A("slash", pitch: 0.8, gain: 0.6)).Hit().Jitter(0.06);
            E("wpn_onikiri_hit_heavy", F, 2, 0.8, "Massive iron blade smashing down, a crushing heavy impact with a fiery burst" + Style,
                A("heavy"), A("impact", gain: 0.5)).Hit().Jitter(0.06);
            E("wpn_onikiri_guard_crush", F, 2, 0.8, "Giant blade grinding into steel, a metal crunch with sparks" + Style,
                A("guardbreak"), A("clang", pitch: 0.7)).Hit(-1.0);

            // Iwakudaki: the war hammer.
            E("wpn_iwakudaki_hit_blunt", F, 3, 0.6, "War hammer striking, a massive punchy thud with cracking stone" + Style,
                A("heavy"), A("slam", gain: 0.4)).Hit().Jitter(0.06);
            E("wpn_iwakudaki_ground_slam", F, 2, 1.2, "Hammer slammed into the ground, a huge boom with shattering rock debris" + Style,
                A("slam"), A("quake", gain: 0.5)).Hit(-1.0);
            E("wpn_iwakudaki_counter_anvil", F, 1, 1.0, "Deep anvil clang followed by a crushing hammer blow" + Style,
                A("clang", pitch: 0.6), A("heavy", at: 0.15));

            // The heavy tachi (foes).
            E("wpn_tachi_hit_heavy", F, 2, 0.6, "Long heavy sword slash impact, a deep powerful cut" + Style,
                A("slash", pitch: 0.8), A("heavy", gain: 0.6)).Hit().Jitter(0.06);
        }

        static void Requiem()
        {
            // Yamigama's chain and scythe (Fighter.Legendary.cs, Fighter.Sfx.cs). The folder keeps the name of the arts these came from.
            const string F = "RageArts";
            E("art_requiem_chains", F, 1, 0.8, "Heavy metal chains rattling, whipping and snapping tight" + Style, A("chain"));
            E("art_requiem_clone_cut", F, 3, 0.6, "Sharp curved blade slash, a fast dark swish into a crisp cut" + Style, A("slash", pitch: 0.8)).Hit().Jitter(0.06);
        }

        static void Boss()
        {
            const string F = "Boss";
            K("boss_phase_shift", F, 1, A("boss"));
            E("boss_raikon_thunder_strike", F, 3, 1.5, "Lightning bolt striking close, a sharp crack and a heavy boom" + Style, A("thunder")).Hit(0.0).Jitter(0.08);
            // Raikon's swings and attacks (Fighter.Sfx.cs PlayStrikeOnsetSfx): the owner's thunder swing (recorded/thunder_swings.mp3), one per cut.
            R("boss_raikon_swing", F, 3).Jitter(0.05);
            E("boss_raikon_spark", F, 3, 0.5, "Short crackling electric spark zap" + Style, A("teleport", speed: 1.5, gain: 0.6)).Hit(-1.0);

            // Raikon. The legacy baker uses its closest arena layers.
            K("boss_raikon_tell_steel", F, 2, A("clang"));
            K("boss_raikon_tell_eye", F, 1, A("orb"));
            K("boss_raikon_tell_aura", F, 1, A("charge"));
            K("boss_raikon_charge_blade", F, 2, A("charge"));
            K("boss_raikon_cloud_gather", F, 2, A("rumble"));
            K("boss_raikon_ground_wave", F, 2, A("quake"));
            K("boss_raikon_slam_fissure", F, 2, A("slam"));
            K("boss_raikon_arc_detonate", F, 2, A("impact"));
            K("boss_raikon_palm_release", F, 1, A("heavy"));
            K("boss_raikon_overload_pull", F, 1, A("charge"));
            K("boss_raikon_finisher", F, 1, A("thunder"));
            K("boss_raikon_blink", F, 2, A("teleport"));
            K("boss_raikon_mantle", F, 1, A("charge"));
            K("boss_raikon_redline_guard", F, 1, A("block"));
            K("boss_raikon_charge_palm", F, 1, A("charge"));
            K("boss_raikon_arc_slice", F, 2, A("slash"));
            K("boss_raikon_arc_wheel", F, 1, A("swing"));
            K("boss_raikon_mark_static", F, 1, A("orb"));
            K("boss_raikon_anchor", F, 1, A("impact"));
            K("boss_raikon_tether", F, 1, A("chain"));
            K("boss_raikon_air_shear", F, 2, A("whoosh"));
            K("boss_raikon_ground_scrape", F, 1, A("land"));

            // Kuroe. The legacy baker uses its closest arena layers.
            K("boss_kuroe_tell_seal", F, 2, A("orb"));
            K("boss_kuroe_brush_down", F, 2, A("slash"));
            K("boss_kuroe_brush_up", F, 1, A("slash"));
            K("boss_kuroe_ink_cut", F, 2, A("slash"));
            K("boss_kuroe_ink_slam", F, 2, A("slam"));
            K("boss_kuroe_charge_ink", F, 1, A("charge"));
            K("boss_kuroe_ink_wave", F, 1, A("whoosh"));
            K("boss_kuroe_ink_splat", F, 2, A("impact"));
            K("boss_kuroe_redaction_bolt", F, 1, A("impact"));

            // Garan. The legacy baker uses its closest arena layers.
            K("boss_garan_palm_shock", F, 2, A("heavy"));
            K("boss_garan_charge_earth", F, 2, A("rumble"));
            K("boss_garan_palm_wave", F, 2, A("punch"));
            K("boss_garan_shiko_stomp", F, 2, A("stamp"));
            K("boss_garan_seiken", F, 1, A("punch"));
            K("boss_garan_gedan", F, 1, A("kick"));
            K("boss_garan_fissure", F, 2, A("quake"));

            // Hisame. The legacy baker uses its closest arena layers.
            K("boss_hisame_tell_fan", F, 2, A("clang"));
            K("boss_hisame_mist_static", F, 1, A("smoke"));
            K("boss_hisame_mist", F, 2, A("smoke"));
            K("boss_hisame_fan_cut", F, 2, A("slash"));
            K("boss_hisame_storm_fan", F, 2, A("slash"));
            K("boss_hisame_fan_wheel", F, 1, A("swing"));
            K("boss_hisame_blink_mist", F, 1, A("teleport"));
            K("boss_hisame_rain_gust", F, 1, A("whoosh"));
            K("boss_hisame_rain_cut", F, 2, A("slash"));
            K("boss_hisame_rain_cleave", F, 1, A("thunder"));
            K("boss_hisame_atemi", F, 1, A("block"));

            // Shiden. The legacy baker uses its closest arena layers.
            K("boss_shiden_tell_tip", F, 2, A("clang"));
            K("boss_shiden_charge_tip", F, 2, A("charge"));
            K("boss_shiden_spear_shock", F, 2, A("thunder"));
            K("boss_shiden_pierce", F, 2, A("slash"));
            K("boss_shiden_storm_pierce", F, 2, A("slash"));
            K("boss_shiden_rising_fang", F, 1, A("slash"));
            K("boss_shiden_vanguard_wave", F, 1, A("orb"));
            K("boss_shiden_spear_bind", F, 1, A("block"));
            K("boss_shiden_low_sweep", F, 1, A("swing"));

            // Akari, the Memory Blade: ten iron-and-gold rings, built from arena layers.
            K("boss_akari_ring_clang_light", F, 3, A("clang", pitch: 1.38, gain: 0.85), A("chain", gain: 0.35, speed: 1.35)).Jitter(0.05);
            K("boss_akari_ring_clang_mid", F, 3, A("clang", pitch: 1.08, gain: 0.95), A("parry", pitch: 0.92, gain: 0.45), A("punch", gain: 0.45)).Jitter(0.05);
            K("boss_akari_ring_clang_heavy", F, 2, A("clang", pitch: 0.78, gain: 1.0), A("heavy", pitch: 0.95, gain: 0.75), A("parry", pitch: 0.72, gain: 0.45)).Jitter(0.04);
            K("boss_akari_tell_gold", F, 2, A("parry", pitch: 1.48, gain: 0.65), A("orb", pitch: 1.65, gain: 0.45)).Jitter(0.02);
            K("boss_akari_tell_crimson", F, 2, A("clang", pitch: 0.72, gain: 0.8), A("charge", pitch: 1.35, gain: 0.65, speed: 1.5)).Jitter(0.02);
            K("boss_akari_ring_step", F, 2, A("clang", pitch: 1.52, gain: 0.75), A("djump", gain: 0.55)).Jitter(0.04);
            K("boss_akari_ring_whip", F, 3, A("whoosh", speed: 1.35, gain: 0.85), A("chain", gain: 0.6, speed: 1.2), A("swing", pitch: 1.3, gain: 0.55)).Jitter(0.05);
            K("boss_akari_ring_wave", F, 2, A("heavyswing", pitch: 0.85, gain: 0.85), A("quake", gain: 0.5, speed: 1.4), A("clang", pitch: 0.82, gain: 0.45)).Jitter(0.04);
            K("boss_akari_ring_hold", F, 1, A("parry", pitch: 1.25, gain: 0.55), A("chain", gain: 0.45, speed: 0.9), A("orb", pitch: 1.3, gain: 0.35)).Jitter(0.0);
            K("boss_akari_blade_catch", F, 2, A("parry", pitch: 1.12, gain: 1.0), A("clang", pitch: 1.45, gain: 0.85, at: 0.03), A("block", pitch: 1.3, gain: 0.65)).Jitter(0.03);
            K("boss_akari_prison_lock", F, 1, A("clang", pitch: 0.85, gain: 0.9), A("chain", gain: 0.75, at: 0.03), A("slam", gain: 0.55, at: 0.06, speed: 1.3), A("orb", pitch: 0.85, gain: 0.5)).Jitter(0.0);
            K("boss_akari_prison_shatter", F, 2, A("guardbreak", gain: 1.0), A("parry", pitch: 1.35, gain: 0.85), A("clang", pitch: 0.92, gain: 0.75, at: 0.05), A("chain", gain: 0.55, at: 0.08)).Jitter(0.03);
            K("boss_akari_ring_return", F, 2, A("throw", speed: 1.25, gain: 0.5), A("clang", pitch: 1.62, gain: 0.7, at: 0.045), A("block", speed: 1.7, gain: 0.45, at: 0.05)).Jitter(0.04);
            K("boss_akari_purple_plant", F, 2, A("orb", pitch: 1.28, gain: 0.75), A("clang", pitch: 1.55, gain: 0.45, at: 0.04)).Jitter(0.03);
            K("boss_akari_purple_close", F, 2, A("teleport", speed: 1.35, gain: 0.7), A("parry", pitch: 1.42, gain: 0.75, at: 0.04), A("slash", pitch: 1.25, gain: 0.6, at: 0.05)).Jitter(0.03);
            K("boss_akari_ring_saw", F, 2, A("chain", gain: 0.85, speed: 1.45), A("heavyswing", pitch: 1.3, gain: 0.75), A("clang", pitch: 1.18, gain: 0.6, at: 0.06), A("chain", gain: 0.65, at: 0.16, speed: 1.25)).Jitter(0.04);
            K("boss_akari_heart_gather", F, 1, A("charge", gain: 0.85, speed: 0.85), A("rumble", gain: 0.65, speed: 1.1), A("orb", pitch: 0.72, gain: 0.55, at: 0.12), A("chain", gain: 0.4, at: 0.18, speed: 0.75)).Jitter(0.0);
            K("boss_akari_heart_open", F, 1, A("impact", gain: 1.0), A("thunder", pitch: 0.88, gain: 0.75), A("clang", pitch: 0.68, gain: 0.75), A("quake", gain: 0.65, at: 0.04)).Jitter(0.0);
            K("boss_akari_ivory_floor", F, 1, A("orb", pitch: 1.5, gain: 0.65), A("parry", pitch: 1.75, gain: 0.4, at: 0.03)).Jitter(0.0);
            K("boss_akari_ring_burst", F, 2, A("slam", gain: 0.85), A("clang", pitch: 0.74, gain: 0.75), A("impact", gain: 0.6)).Jitter(0.04);
            K("boss_akari_requiem_bell", F, 1, A("parry", pitch: 0.82, gain: 0.95), A("round", pitch: 1.15, gain: 0.7), A("clang", pitch: 1.0, gain: 0.65)).Jitter(0.0);
            K("boss_akari_requiem_last", F, 1, A("round", pitch: 0.52, gain: 1.0), A("ko", gain: 0.85, at: 0.02), A("clang", pitch: 0.48, gain: 0.85), A("guardbreak", gain: 0.9, at: 0.09)).Jitter(0.0);
        }
    }
}
