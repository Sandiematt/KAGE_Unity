using System.Linq;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// The Interlude and Act II rows of the generated JS tables (SAN-154, ADR-0010): the seven foes with the stats they have AFTER their
    /// style file's override, their weapons, the reduced Akari moves (AKARI_VARIANTS), the spar settings (SPAR) and the new fighting styles'
    /// poise. Expected numbers are what a load-sim read of the JS game reports (10-data.js ENEMIES, WEAPONS, AKARI_VARIANTS, SPAR, and the
    /// hp / dmg overrides at the end of 41-styles/{tsugumi,sayo,utsushi,kasane}.js), not numbers derived from the tables.
    /// </summary>
    public class Act2ExportTests
    {
        const double Eps = 1e-9;

        // ---------------------------------------------------------------- foes

        [Test]
        public void Exports_the_seven_Interlude_and_Act_II_foes_and_not_Akari()
        {
            foreach (var id in new[] { "young_rem", "tsugumi", "sayo", "utsushi", "kasane", "hollow_ward", "hollow_mimic" })
                Assert.IsNotNull(JsTables.Enemy(id), id);
            Assert.IsNull(JsTables.Enemy("akari"), "Akari is not built in this pass (SAN-153)");
        }

        [Test]
        public void The_sub_bosses_carry_their_stats_after_the_style_file_override()
        {
            AssertStats("tsugumi", 380, 1.06, 1.14, 0.05);       // 10-data.js says 340 / 0.95
            AssertStats("sayo", 425, 1.1, 1, 0.08);              // 380 / 1
            AssertStats("utsushi", 400, 1.3, 1.1, 0.05);         // 350 / 0.95
            AssertStats("kasane", 470, 1.03, 1, 0.12);           // 460 / 1.05
        }

        static void AssertStats(string id, int hp, double dmg, double speed, double def)
        {
            var e = JsTables.Enemy(id);
            Assert.AreEqual("sub", e.Type, id);
            Assert.AreEqual(hp, e.Hp, id + " hp");
            Assert.AreEqual(dmg, e.Dmg, Eps, id + " dmg");
            Assert.AreEqual(speed, e.Speed, Eps, id + " speed");
            Assert.AreEqual(def, e.Def, Eps, id + " def");
        }

        [Test]
        public void The_sub_bosses_have_their_weapons_archetypes_and_builds()
        {
            AssertKit("tsugumi", "courier_kunai", "agile", 0.94, false);
            AssertKit("sayo", "quiet_kodachi", "defensive", 1.0, false);
            AssertKit("utsushi", "echo_crescents", "agile", 1.02, false);
            AssertKit("kasane", "ledger_kusari", "boss", 1.1, true);
            Assert.AreEqual("hollow", JsTables.Enemy("utsushi").Family, "Utsushi dissolves like a Hollow");
        }

        static void AssertKit(string id, string weapon, string ai, double scale, bool noGrab)
        {
            var e = JsTables.Enemy(id);
            Assert.AreEqual(weapon, e.Weapon, id);
            Assert.AreEqual(ai, e.Ai, id);
            Assert.AreEqual(scale, e.Build.Scale, Eps, id + " scale");
            Assert.AreEqual(noGrab, e.NoGrab, id + " noGrab");
        }

        [Test]
        public void Each_sub_boss_has_two_phases_the_second_at_half_health_with_its_JS_abilities()
        {
            AssertPhases("tsugumi", new[] { "Delivery", "Return to Sender" }, new[] { "courierStep" }, new[] { "courierStep", "lunge" }, berserk: true);
            AssertPhases("sayo", new[] { "Quiet Hand", "Second Hand" }, new[] { "halfFang" }, new[] { "halfFang", "counterStance" }, aggressive: true);
            AssertPhases("utsushi", new[] { "Borrowed Face", "Borrowed Blade" }, new[] { "stolenBlink" }, new[] { "stolenBlink", "stolenFang" }, berserk: true);
            AssertPhases("kasane", new[] { "The Ledger", "Balanced Accounts" }, new[] { "ledgerFang" }, new[] { "ledgerFang", "ledgerStep" }, aggressive: true);
        }

        static void AssertPhases(string id, string[] names, string[] first, string[] second, bool aggressive = false, bool berserk = false)
        {
            var p = JsTables.Enemy(id).Phases;
            Assert.AreEqual(2, p.Length, id);
            Assert.AreEqual(names[0], p[0].Name, id);
            Assert.AreEqual(names[1], p[1].Name, id);
            Assert.AreEqual(1.0, p[0].At, Eps, id);
            Assert.AreEqual(0.5, p[1].At, Eps, id);
            CollectionAssert.AreEqual(first, p[0].Abilities, id);
            CollectionAssert.AreEqual(second, p[1].Abilities, id);
            Assert.AreEqual(aggressive, p[1].Aggressive, id + " aggressive");
            Assert.AreEqual(berserk, p[1].Berserk, id + " berserk");
        }

        [Test]
        public void Young_Rem_is_a_small_sub_foe_with_a_bokken_and_no_phases()
        {
            var e = JsTables.Enemy("young_rem");
            Assert.AreEqual("Rem", e.Name);
            Assert.AreEqual("Young Rem", e.Title);
            Assert.AreEqual("sub", e.Type);
            Assert.AreEqual(300, e.Hp);
            Assert.AreEqual(0.9, e.Dmg, Eps);
            Assert.AreEqual(1.12, e.Speed, Eps);
            Assert.AreEqual("bokken", e.Weapon);
            Assert.AreEqual("agile", e.Ai);
            Assert.AreEqual(0.84, e.Build.Scale, Eps);
            Assert.AreEqual(0, e.Phases.Length, "the spar has no boss bar");
        }

        [Test]
        public void The_new_Hollows_carry_their_JS_stats()
        {
            var ward = JsTables.Enemy("hollow_ward");
            Assert.AreEqual("regular", ward.Type);
            Assert.AreEqual("hollow", ward.Family);
            Assert.AreEqual("defensive", ward.Unit);
            Assert.AreEqual("defensive", ward.Ai);
            Assert.AreEqual("temple_staff", ward.Weapon);
            Assert.AreEqual(210, ward.Hp);
            Assert.AreEqual(0.08, ward.Def, Eps);
            Assert.AreEqual(0.95, ward.Dmg, Eps);

            var mimic = JsTables.Enemy("hollow_mimic");
            Assert.AreEqual("regular", mimic.Type);
            Assert.AreEqual("hollow", mimic.Family);
            Assert.AreEqual("ranged", mimic.Unit);
            Assert.AreEqual("ranged", mimic.Ai);
            Assert.AreEqual("hollow_crescents", mimic.Weapon);
            Assert.AreEqual(140, mimic.Hp);
            Assert.AreEqual(0.02, mimic.Def, Eps);
            Assert.AreEqual(0.85, mimic.Dmg, Eps);
        }

        // ---------------------------------------------------------------- weapons

        [Test]
        public void The_five_Act_II_weapons_are_enemy_weapons_in_their_JS_families()
        {
            AssertWeapon("courier_kunai", "tsubame", 44);
            AssertWeapon("quiet_kodachi", "kagetsu", 66);
            AssertWeapon("echo_crescents", "tsubame", 70);
            AssertWeapon("ledger_kusari", "yamigama", 66);
            AssertWeapon("bokken", "kagetsu", 80);
            CollectionAssert.AreEqual(new[] { 30, 64, 58 }, JsTables.Weapon("bokken").Stats);
        }

        static void AssertWeapon(string id, string basis, int len)
        {
            var w = JsTables.Weapon(id);
            Assert.IsNotNull(w, id);
            Assert.IsTrue(w.Enemy, id + " is enemy-only");
            Assert.AreEqual(basis, w.Base, id);
            Assert.AreEqual(len, w.Len, id);
        }

        // ---------------------------------------------------------------- reduced Akari moves

        [Test]
        public void The_six_reduced_Akari_moves_are_boss_abilities_with_the_variants_numbers()
        {
            AssertVariant("courierStep", "smokeStep", "COURIER STEP", 6.5, 140, 600, 0.5, 0.5);
            AssertVariant("halfFang", "twinFang", "HALF FANG", 4, 0, 260, 0.6, 0.58);
            AssertVariant("stolenBlink", "blink", "STOLEN BLINK", 5.5, 120, 700, 0.5, 0.46);
            AssertVariant("stolenFang", "twinFang", "STOLEN FANG", 4.6, 0, 260, 0.55, 0.52);
            AssertVariant("ledgerFang", "twinFang", "LEDGER FANG", 3.8, 0, 280, 0.6, 0.5);
            AssertVariant("ledgerStep", "smokeStep", "LEDGER STEP", 6, 140, 640, 0.5, 0.44);
        }

        static void AssertVariant(string id, string basis, string label, double cd, double near, double far, double chance, double windup)
        {
            var a = JsTables.BossAbility(id);
            Assert.IsNotNull(a, id);
            Assert.AreEqual(basis, a.Base, id);
            Assert.AreEqual(label, a.Label, id);
            Assert.AreEqual(cd, a.Cd, Eps, id + " cd");
            Assert.AreEqual(near, a.Range[0], Eps, id + " range near");
            Assert.AreEqual(far, a.Range[1], Eps, id + " range far");
            Assert.AreEqual(chance, a.Chance, Eps, id + " chance");
            Assert.AreEqual(windup, a.Windup, Eps, id + " windup");
        }

        [Test]
        public void The_variants_carry_their_damage_dash_step_and_smoke()
        {
            Assert.AreEqual(7, JsTables.BossAbility("courierStep").Dmg, Eps);
            Assert.AreEqual(120, JsTables.BossAbility("courierStep").Dist, Eps);
            Assert.AreEqual(0.4, JsTables.BossAbility("courierStep").SmokeLife, Eps);
            Assert.AreEqual(38, JsTables.BossAbility("courierStep").SmokeRadius, Eps);

            CollectionAssert.AreEqual(new double[] { 5, 8 }, JsTables.BossAbility("halfFang").DmgRange);
            Assert.AreEqual(400, JsTables.BossAbility("halfFang").Dash, Eps);
            CollectionAssert.AreEqual(new double[] { 5, 9 }, JsTables.BossAbility("stolenFang").DmgRange);
            Assert.AreEqual(440, JsTables.BossAbility("stolenFang").Dash, Eps);
            CollectionAssert.AreEqual(new double[] { 6, 10 }, JsTables.BossAbility("ledgerFang").DmgRange);
            Assert.AreEqual(460, JsTables.BossAbility("ledgerFang").Dash, Eps);

            Assert.AreEqual(170, JsTables.BossAbility("stolenBlink").Dist, Eps);
            Assert.AreEqual(8, JsTables.BossAbility("ledgerStep").Dmg, Eps);
            Assert.AreEqual(140, JsTables.BossAbility("ledgerStep").Dist, Eps);
            Assert.AreEqual(0.45, JsTables.BossAbility("ledgerStep").SmokeLife, Eps);
            Assert.AreEqual(42, JsTables.BossAbility("ledgerStep").SmokeRadius, Eps);
        }

        [Test]
        public void Lunge_and_Counter_Stance_are_exported_for_the_phase_two_lists()
        {
            Assert.IsNotNull(JsTables.BossAbility("lunge"));
            Assert.IsNotNull(JsTables.BossAbility("counterStance"));
        }

        // ---------------------------------------------------------------- spar

        [Test]
        public void The_spar_settings_are_the_45_second_clock_the_30_percent_interrupt_and_young_Kage()
        {
            var s = JsTables.Spar;
            Assert.AreEqual(45, s.Timer, Eps);
            Assert.AreEqual(0.3, s.InterruptAt, Eps);
            Assert.AreEqual(260, s.Kage.Hp);
            Assert.AreEqual("bokken", s.Kage.Weapon);
            Assert.AreEqual("headband", s.Kage.Helmet);
            Assert.AreEqual("training", s.Kage.Armor);
            Assert.AreEqual(0.86, s.Kage.Build.Scale, Eps);
            Assert.AreEqual(8.8, s.Kage.Build.W, Eps);
            Assert.AreEqual(0.9, s.Kage.Build.Legs, Eps);
            Assert.AreEqual(1.12, s.Kage.Build.Head, Eps);
        }

        // ---------------------------------------------------------------- style poise

        [Test]
        public void The_new_fighting_styles_carry_their_poise()
        {
            Assert.AreEqual(1.2, JsTables.FightStyle("tsugumi").Poise, Eps);
            Assert.AreEqual(0.9, JsTables.FightStyle("sayo").Poise, Eps);
            Assert.AreEqual(1.0, JsTables.FightStyle("utsushi").Poise, Eps);
            Assert.AreEqual(0.9, JsTables.FightStyle("kasane").Poise, Eps);
            Assert.AreEqual(1.5, JsTables.FightStyle("young_rem").Poise, Eps);
        }

        // ---------------------------------------------------------------- readers (later tickets build characters from these)

        [Test]
        public void The_new_foes_resolve_through_CharacterDef_and_BossDef_FromJs()
        {
            var t = CharacterDef.FromJs("tsugumi");
            Assert.AreEqual(380f, t.jsHealth);
            Assert.AreEqual(1.06f, t.damageMul, 1e-6);
            CollectionAssert.AreEqual(new[] { "courierStep", "lunge" }, t.abilities);
            Assert.AreEqual("tsugumi", t.bossId);
            Assert.AreEqual(2, BossDef.FromJs("kasane").Count);
            Assert.IsNull(BossDef.FromJs("hollow_ward"), "a road foe has no phases");
            Assert.AreEqual(210f, CharacterDef.FromJs("hollow_ward").jsHealth);
        }

        [Test]
        public void Act_I_and_Prologue_rows_are_still_there_alongside_the_new_ones()
        {
            Assert.AreEqual(640, JsTables.Enemy("raikon").Hp);
            Assert.AreEqual(400, JsTables.Enemy("shiden").Hp);
            Assert.AreEqual(14 + 7, JsTables.Enemies.Length, "the thirteen Act I foes, the Husk and the seven new ones");
            Assert.IsTrue(JsTables.Enemies.Select(e => e.Id).Distinct().Count() == JsTables.Enemies.Length, "no duplicate rows");
        }
    }
}
