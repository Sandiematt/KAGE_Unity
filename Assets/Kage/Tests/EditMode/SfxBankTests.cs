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
            "art_requiem_chains", "art_requiem_clone_cut",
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
            "def_parry_foe", "def_parry_kage", "def_parry_perfect", "def_perfect_dodge", "def_sword_break",
            "hud_combo_milestone", "hud_fight_start", "hud_low_hp_pulse", "hud_pause_close", "hud_pause_open",
            "hud_stage_clear", "hud_stage_fail", "hud_title_card", "hud_wave_clear", "hud_wave_start",
            "move_air_jump", "move_backstep", "move_dash_air", "move_dash_ground", "move_heavy_step", "move_jump", "move_land_heavy",
            "move_land_light", "move_shadow_slide", "move_skid",
            "off_counter_hit", "off_crit_accent", "off_whiff_punish", "proj_kunai_throw", "throw_grab", "throw_nograb", "throw_slam",
            "ui_ink_wipe", "ui_nav_back", "ui_nav_confirm", "ui_toast_alert", "ui_toast_normal",
            "unarmed_hilt_hit", "unarmed_kick_heavy", "unarmed_kick_hit", "unarmed_punch_heavy",
            "unarmed_punch_hit",
            "wpn_iwakudaki_counter_anvil", "wpn_iwakudaki_ground_slam", "wpn_iwakudaki_hit_blunt",
            "wpn_kagetsu_hit_heavy", "wpn_kagetsu_hit_light", "wpn_kagetsu_iai_counter",
            "wpn_katana_crescent_cast", "wpn_mizuchi_counter_riposte", "wpn_mizuchi_hit_inner", "wpn_mizuchi_hit_normal", "wpn_mizuchi_hit_tip",
            "wpn_mumei_hit_heavy", "wpn_mumei_hit_light",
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
            Assert.AreEqual("hud_title_card", KageAudio.KeyOf("hud_title_card"));
            Assert.AreEqual("art_requiem_clone_cut", KageAudio.KeyOf("art_requiem_clone_cut_03"));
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

        [Test]
        public void CombatFoleyHasVariations()
        {
            var bank = Bank();
            foreach (string family in new[] { "blade", "twin", "maul", "cleaver", "spear", "chain", "draw", "wood", "fist" })
                foreach (string weight in new[] { "light", "heavy" })
                    Assert.GreaterOrEqual(bank[$"swing_{family}_{weight}"].Count, 2);
            foreach (string key in new[] { "tell_light", "tell_heavy", "tell_danger", "def_armour_hit",
                "def_chip", "body_stagger", "move_run_step", "move_walk_step", "ultimate_stomp",
                "boss_garan_charge_rush", "boss_garan_clinch_slam", "boss_raikon_blade_static", "boss_hisame_smoke_lob",
                "wpn_nichirin_hit_light", "wpn_nichirin_hit_heavy", "wpn_tachi_hit_light",
                "wpn_shizuka_hit_light", "wpn_shizuka_hit_heavy", "off_combo_edge" })
                Assert.GreaterOrEqual(bank[key].Count, 2, key);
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
            var missing = UsedKeys.Where(k => !recorded.Any(k.StartsWith) || k == "ui_nav_confirm")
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
