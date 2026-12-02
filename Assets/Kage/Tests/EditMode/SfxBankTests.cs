using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The sound bank (Resources/Audio/SFX, KageAudio.Bank.cs): every key the game asks for has at least one clip, clip names group into keys
    /// as the bank reads them, every synthesised kind has its baked clip, and the clips are short mono files.
    /// </summary>
    public class SfxBankTests
    {
        /// <summary>Every key the code plays (Fighter.Sfx.cs, the call sites, FightSfx, HudModel, GameFlow, UiNav, ThunderFx).</summary>
        static readonly string[] UsedKeys =
        {
            "amb_thunder_distant", "amb_wind_taiko_loop",
            "art_crimson_cut", "art_crimson_finisher", "art_cutin_freeze", "art_earth_rise", "art_earth_smash", "art_earth_wave", "art_hell_aura",
            "art_hell_impact", "art_hell_pillar", "art_legendary_prism", "art_requiem_chains", "art_requiem_clone_cut", "art_requiem_dark",
            "art_shadows_cut", "art_silent_draw", "art_silent_lattice", "art_silent_stillness", "art_swallow_bolt", "art_swallow_charge",
            "art_swallow_raijin", "art_water_coil_hit", "art_water_crash", "art_water_dragon_burst", "art_water_gather",
            "boss_raikon_tell_steel",
            "boss_raikon_tell_eye",
            "boss_raikon_tell_aura",
            "boss_raikon_charge_blade",
            "boss_raikon_cloud_gather",
            "boss_raikon_ground_wave",
            "boss_raikon_slam_fissure",
            "boss_raikon_arc_detonate",
            "boss_raikon_palm_release",
            "boss_raikon_overload_pull",
            "boss_raikon_finisher",
            "boss_raikon_blink",
            "boss_raikon_mantle",
            "boss_raikon_redline_guard",
            "boss_raikon_charge_palm",
            "boss_raikon_arc_slice",
            "boss_raikon_arc_wheel",
            "boss_raikon_mark_static",
            "boss_raikon_anchor",
            "boss_raikon_tether",
            "boss_raikon_air_shear",
            "boss_raikon_ground_scrape",
            "boss_kuroe_tell_seal",
            "boss_kuroe_brush_down",
            "boss_kuroe_brush_up",
            "boss_kuroe_ink_cut",
            "boss_kuroe_ink_slam",
            "boss_kuroe_charge_ink",
            "boss_kuroe_ink_wave",
            "boss_kuroe_ink_splat",
            "boss_kuroe_redaction_bolt",
            "boss_garan_palm_shock",
            "boss_garan_charge_earth",
            "boss_garan_palm_wave",
            "boss_garan_shiko_stomp",
            "boss_garan_seiken",
            "boss_garan_gedan",
            "boss_garan_fissure",
            "boss_hisame_tell_fan",
            "boss_hisame_mist_static",
            "boss_hisame_mist",
            "boss_hisame_fan_cut",
            "boss_hisame_storm_fan",
            "boss_hisame_fan_wheel",
            "boss_hisame_blink_mist",
            "boss_hisame_rain_gust",
            "boss_hisame_rain_cut",
            "boss_hisame_rain_cleave",
            "boss_hisame_atemi",
            "boss_shiden_tell_tip",
            "boss_shiden_charge_tip",
            "boss_shiden_spear_shock",
            "boss_shiden_pierce",
            "boss_shiden_storm_pierce",
            "boss_shiden_rising_fang",
            "boss_shiden_vanguard_wave",
            "boss_shiden_spear_bind",
            "boss_shiden_low_sweep",
            "body_bounce", "body_down", "boss_phase_shift", "boss_raikon_spark", "boss_raikon_swing", "boss_raikon_thunder_strike", "combat_ko",
            "def_answer_tell", "def_block_blade", "def_block_blunt", "def_counter_catch", "def_guard_break_foe", "def_guard_broken_player",
            "def_parry_foe", "def_parry_kage", "def_parry_perfect", "def_perfect_dodge", "def_rage_countered", "def_sword_break",
            "hud_combo_milestone", "hud_fight_start", "hud_low_hp_pulse", "hud_pause_close", "hud_pause_open", "hud_rage_ready",
            "hud_screen_crack", "hud_screen_shatter", "hud_stage_clear", "hud_stage_fail", "hud_title_card", "hud_wave_clear", "hud_wave_start",
            "move_air_jump", "move_backstep", "move_dash_air", "move_dash_ground", "move_heavy_step", "move_jump", "move_land_heavy",
            "move_land_light", "move_shadow_slide", "move_skid",
            "off_counter_hit", "off_crit_accent", "off_whiff_punish", "proj_kunai_throw", "throw_grab", "throw_nograb", "throw_slam",
            "ui_ink_wipe", "ui_nav_back", "ui_nav_confirm", "ui_toast_alert", "ui_toast_normal",
            "unarmed_hilt_hit", "unarmed_kick_heavy", "unarmed_kick_hit", "unarmed_punch_heavy",
            "unarmed_punch_hit",
            "wpn_iwakudaki_counter_anvil", "wpn_iwakudaki_ground_slam", "wpn_iwakudaki_hit_blunt",
            "wpn_kagetsu_hit_heavy", "wpn_kagetsu_hit_light", "wpn_kagetsu_iai_counter",
            "wpn_katana_crescent_cast", "wpn_mizuchi_counter_riposte", "wpn_mizuchi_hit_inner", "wpn_mizuchi_hit_normal", "wpn_mizuchi_hit_tip",
            "wpn_mumei_hit_heavy", "wpn_mumei_hit_light", "wpn_mumei_mikazuki_cast",
            "wpn_onikiri_guard_crush", "wpn_onikiri_hit_heavy", "wpn_onikiri_hit_light",
            "wpn_shizuka_iai_counter", "wpn_shizuka_saya_click",
            "wpn_shizuka_silent_cut_big", "wpn_shizuka_silent_cut_small", "wpn_tachi_hit_heavy",
            "wpn_tsubame_dash_cancel", "wpn_tsubame_hit_heavy", "wpn_tsubame_hit_light", "wpn_tsubame_storm_max",
            "wpn_yamigama_hit_hook", "wpn_yamigama_hit_reap",
        };

        static Dictionary<string, List<AudioClip>> Bank()
        {
            var bank = new Dictionary<string, List<AudioClip>>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/SFX"))
            {
                string k = KageAudio.KeyOf(c.name);
                if (!bank.TryGetValue(k, out var list)) bank[k] = list = new List<AudioClip>();
                list.Add(c);
            }
            return bank;
        }

        [Test]
        public void ClipNamesGroupIntoKeys()
        {
            Assert.AreEqual("move_dash_ground", KageAudio.KeyOf("move_dash_ground_02"));
            Assert.AreEqual("combat_ko", KageAudio.KeyOf("combat_ko"));
            Assert.AreEqual("hud_screen_crack", KageAudio.KeyOf("hud_screen_crack"));
            Assert.AreEqual("art_silent_lattice", KageAudio.KeyOf("art_silent_lattice_03"));
        }

        /// <summary>Every sound the game plays has its clip.</summary>
        [Test]
        public void EveryKeyTheGamePlaysHasAClip()
        {
            var bank = Bank();
            var missing = UsedKeys.Where(k => !bank.ContainsKey(k)).ToList();
            Assert.IsEmpty(missing, "no clip for: " + string.Join(", ", missing));
        }

        /// <summary>The procedural bank ships each gameplay key with the variant names the loader groups together.</summary>
        [Test]
        public void CombatVariantsLoadByKey()
        {
            var bank = Bank();
            foreach (var def in KageEditor.SfxSynth.CombatBank.All().Where(d => d.folder != "UI"))
            {
                Assert.IsTrue(bank.TryGetValue(def.key, out var clips), def.key);
                var expected = Enumerable.Range(1, def.variants)
                    .Select(i => def.variants == 1 ? def.key : $"{def.key}_{i:00}");
                CollectionAssert.AreEquivalent(expected, clips.Select(c => c.name), def.key);
            }
        }

        [TestCase("Defence/def_parry_kage_01", -0.5f)]
        [TestCase("Locomotion/body_bounce_01", -7.5f)]
        public void ImportedClipsPreserveBakedPeaks(string path, float targetDb)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX/" + path);
            Assert.IsNotNull(clip, path);
            var pcm = new float[clip.samples * clip.channels];
            Assert.IsTrue(clip.GetData(pcm, 0), path);
            float peak = pcm.Max(x => Mathf.Abs(x));
            Assert.AreEqual(targetDb, 20 * Mathf.Log10(peak), 0.01f, path);
        }

        /// <summary>Attacks start silent: no weapon or fist has a swing sound in the bank (the hit, clash and guard carry the blow).</summary>
        [Test]
        public void NoWeaponHasASwingSound()
        {
            var swings = Bank().Keys.Where(k => (k.StartsWith("wpn_") && (k.Contains("_swing") || k.EndsWith("_draw_fast") || k.EndsWith("_thrust") || k.EndsWith("_lash_chain")))
                                               || (k.StartsWith("unarmed_") && k.EndsWith("_whoosh"))).ToList();
            Assert.IsEmpty(swings, "swing sounds are back: " + string.Join(", ", swings));
        }

        /// <summary>The menus sound only on a click: there is no hover or focus sound (UiNav.FocusOn plays nothing).</summary>
        [Test]
        public void MenusHaveNoHoverSound()
        {
            var bank = Bank();
            Assert.IsFalse(bank.ContainsKey("ui_nav_hover"), "the hover sound is back");
            Assert.IsTrue(bank.ContainsKey("ui_nav_confirm"), "the click is missing");
        }

        /// <summary>The game's key list above and the combat bake (CombatBank.cs) agree: every combat key the game plays is one the bake writes.</summary>
        [Test]
        public void EveryCombatKeyIsBaked()
        {
            var baked = new HashSet<string>(KageEditor.SfxSynth.CombatBank.All().Select(d => d.key));
            var recorded = new[] { "amb_", "hud_", "ui_" };
            var missing = UsedKeys.Where(k => !recorded.Any(k.StartsWith) || k.StartsWith("hud_screen_") || k == "ui_nav_confirm")
                .Where(k => !baked.Contains(k)).ToList();
            Assert.IsEmpty(missing, "played but not baked: " + string.Join(", ", missing));
        }

        [Test]
        public void ClipsAreShortMonoFiles()
        {
            foreach (var list in Bank().Values)
                foreach (var c in list)
                {
                    Assert.AreEqual(1, c.channels, c.name + " is not mono");
                    float limit = c.name.StartsWith("amb_") ? 10.5f : 2.5f;
                    Assert.LessOrEqual(c.length, limit, c.name + " runs " + c.length + " s");
                    Assert.Greater(c.length, 0.02f, c.name + " is empty");
                }
        }
    }
}
