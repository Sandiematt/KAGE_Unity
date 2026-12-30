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
        // Original masters and Python foley are banked by Unity independently of Arena's CombatBank.
        static readonly string[] FoleyArts =
        {
            "art_cutin_freeze", "art_earth_rise", "art_earth_smash", "art_earth_wave",
            "hud_screen_crack", "hud_screen_shatter", "art_requiem_dark", "art_requiem_finisher",
            "art_shizuka_hush", "art_shizuka_line", "art_shizuka_cut", "art_shizuka_flick",
            "art_shizuka_slide", "art_shizuka_click", "art_shizuka_release",
            "art_onikiri_furnace", "art_onikiri_jolt", "art_onikiri_leap", "art_onikiri_molten",
            "art_onikiri_plunge", "art_onikiri_split", "art_onikiri_slag", "art_onikiri_columns",
            "art_onikiri_wrench", "art_onikiri_burst", "art_onikiri_crust",
            "art_mizuchi_surge", "art_mizuchi_wind", "art_mizuchi_roar", "art_mizuchi_bite",
            "art_mizuchi_coil", "art_mizuchi_climb", "art_mizuchi_dive", "art_mizuchi_crash",
            "art_mizuchi_drain",
            "art_requiem_rise", "art_requiem_bind", "art_requiem_taut", "art_requiem_ash",
            "art_requiem_gather", "art_requiem_leap", "art_requiem_scythes", "art_requiem_eclipse",
            "art_earth_thud", "art_earth_strain", "art_earth_slab", "art_earth_leap",
            "art_earth_plunge", "art_earth_wrench", "art_earth_whirl", "art_earth_columns",
            "art_earth_depth",
            "art_kagetsu_guard", "art_kagetsu_draw", "art_kagetsu_stroke", "art_kagetsu_slide",
            "art_kagetsu_click", "art_kagetsu_breath", "art_kagetsu_lunge", "art_kagetsu_moon",
            "art_tsubame_arc", "art_tsubame_ground", "art_tsubame_strike", "art_tsubame_static",
            "art_tsubame_cross",
            "art_nichirin_plant", "art_nichirin_spokes", "art_nichirin_rip", "art_nichirin_launch",
            "art_nichirin_braid", "art_nichirin_pass", "art_nichirin_turn", "art_nichirin_zenith",
            "art_nichirin_vault", "art_nichirin_breath", "art_nichirin_dive", "art_nichirin_hub",
            "art_nichirin_slam", "art_nichirin_pillar", "art_nichirin_sunset", "art_nichirin_eclipse",
        };

        /// <summary>Every key the code plays (Fighter.Sfx.cs, the call sites, FightSfx, HudModel, GameFlow, UiNav, ThunderFx).</summary>
        static readonly string[] UsedKeys = new[]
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
        }.Concat(FoleyArts).ToArray();

        static Dictionary<string, List<AudioClip>> Bank()
        {
            var bank = new Dictionary<string, List<AudioClip>>();
            foreach (var c in KageAudio.Clips())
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
        public void AkariCuesHaveContiguousTakesAndSeparateContactKeys()
        {
            var bank = Bank();
            foreach (var key in AkariRings.Sounds.Values.Append(AkariRings.TailKey).Distinct())
            {
                Assert.IsTrue(bank.ContainsKey(key), key);
                int count = bank[key].Count;
                CollectionAssert.AreEquivalent(Enumerable.Range(1, count).Select(i => count == 1 ? key : $"{key}_{i:00}"),
                    bank[key].Select(clip => clip.name), key);
                foreach (var clip in bank[key]) Assert.AreEqual(48000, clip.frequency, clip.name);
            }
            foreach (var tone in new[] { RingTone.Gold, RingTone.Crimson, RingTone.Pink, RingTone.Purple })
            {
                string Key(RingCue cue) => AkariRings.Sounds[AkariRings.Cue(cue, tone)];
                Assert.AreNotEqual(Key(RingCue.Hit), Key(RingCue.Strike));
                Assert.AreNotEqual(Key(RingCue.Guard), Key(RingCue.Snap));
                Assert.GreaterOrEqual(bank[Key(RingCue.Hit)].Count, 2);
            }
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
            var missing = UsedKeys.Except(FoleyArts).Where(k => !recorded.Any(k.StartsWith) || k == "ui_nav_confirm")
                .Where(k => !baked.Contains(k)).ToList();
            Assert.IsEmpty(missing, "played but not baked: " + string.Join(", ", missing));
        }

        [TestCase("boss_raikon_", "thunder_strike cage overload cloud_gather ground_wave slam_fissure")]
        [TestCase("boss_raikon_", "saya draw needle slam_stone plant ignite ascension boot_static kick_arc drag pillar gale_low gale_cross residue decoy_pop zenith_rise meteor")]
        [TestCase("boss_tsugumi_", "vial quill wings shatter dive recall")]
        [TestCase("boss_sayo_", "tell_click tell_tap draw home line fall")]
        [TestCase("boss_utsushi_", "blink_out blink_in mirror echo mask strings fracture")]
        [TestCase("boss_kasane_", "cast wheel lock slack haul stamp sickle")]
        [TestCase("off_", "whiff_punish punished")]
        [TestCase("ui_", "nav_confirm toast_normal toast_alert armory_equip_weapon armory_equip_armor armory_buy armory_upgrade")]
        public void FoleyKeysResolve(string prefix, string names)
        {
            var bank = Bank();
            foreach (string name in names.Split(' '))
                Assert.IsTrue(bank.ContainsKey(prefix + name), prefix + name);
        }

        [Test]
        public void RaikonFoleyLoadsAsContiguousMonoVariants()
        {
            // Includes the foley-only keys that aren't part of the Arena baker's CombatBank.
            foreach (var pair in Bank().Where(p => p.Key.StartsWith("boss_raikon_")))
            {
                var key = pair.Key;
                int count = key is "boss_raikon_draw" or "boss_raikon_needle" or "boss_raikon_slam_stone" or "boss_raikon_pillar"
                    ? 2 : pair.Value.Count;
                var names = Enumerable.Range(1, count).Select(i => count == 1 ? key : $"{key}_{i:00}");
                CollectionAssert.AreEquivalent(names, pair.Value.Select(clip => clip.name), key);
                foreach (var clip in pair.Value)
                {
                    Assert.AreEqual(48000, clip.frequency, clip.name);
                    Assert.AreEqual(1, clip.channels, clip.name);
                }
            }
        }

        [TestCase("overload_pull", 46, 48)]
        [TestCase("meteor", 3, 4)]
        [TestCase("drag", 17, 22)]
        [TestCase("plant", 10, 16)]
        public void RaikonLeadInsClearTheNextBeat(string key, int minFrames, int maxFrames)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX/Boss/boss_raikon_" + key);
            Assert.IsNotNull(clip, key);
            Assert.That(clip.length * 60, Is.InRange((float)minFrames, (float)maxFrames), key);
        }

        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeId, TsugumiAbilities.LungeCutCue)]
        [TestCase(Utsushi.Id, UtsushiAbilities.Fang, UtsushiAbilities.ReleaseCue)]
        [TestCase(Kasane.Id, KasaneAbilities.Chain, KasaneAbilities.Chain + KasaneAbilities.Release)]
        public void ReleaseAccentsPreserveBlowWarnings(string boss, string ability, string release)
        {
            CharacterCatalog.Get(boss);
            var move = AbilityCatalog.Get(ability).move;
            Assert.IsTrue(move.cues.Any(c => c.cue == release && c.sound), release);
            Assert.IsFalse(move.HasAuthoredTell, "An accent suppressed the per-blow warning");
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
