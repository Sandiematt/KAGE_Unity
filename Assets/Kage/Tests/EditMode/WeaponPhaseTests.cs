using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>Which weapons an act takes (docs/act3-design.md "Two phases of weapons"): from Act III on the second phase's alone, every act before it the first's alone.</summary>
    public class WeaponPhaseTests
    {
        static readonly string[] Early = { "prologue.1", "act1.stretch1", "act1.boss", "interlude.spar", "act2.stretch4", "act2.boss", GameRules.PreludeStageId };
        static readonly string[] Late = { "act3.stretch1", "act3.sub3", "act3.boss", "act4.stretch1", "act4.sub1", "act4.boss" };

        static SaveData Save(string first = "kagetsu", string second = "tenkai")
        {
            var s = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            if (first != null) Assert.IsTrue(GameRules.EquipItem(s, GearKind.Weapons, first));
            if (second != null) Assert.IsTrue(GameRules.EquipItem(s, GearKind.Weapons, second));
            return s;
        }

        [Test]
        public void Each_act_puts_its_own_phase_in_his_hands_whichever_he_chose_last([Values(true, false)] bool secondLast)
        {
            var s = Save();
            if (!secondLast) GameRules.EquipItem(s, GearKind.Weapons, "kagetsu");
            foreach (string stage in Early) Assert.AreEqual("kagetsu", GameRules.HeldWeapon(s, stage), stage);
            foreach (string stage in Late) Assert.AreEqual("tenkai", GameRules.HeldWeapon(s, stage), stage);
            Assert.AreEqual(secondLast ? "tenkai" : "kagetsu", GameRules.HeldWeapon(s), "the menus show the last choice");
        }

        /// <summary>A save from when a second-phase weapon could be chosen for Act I or II.</summary>
        [Test]
        public void A_save_that_held_the_second_phase_in_the_earlier_acts_has_the_first_there_again()
        {
            var s = Save();
            s.equipped.phase = (int)WeaponPhase.Second;
            foreach (string stage in Early) Assert.AreEqual("kagetsu", GameRules.HeldWeapon(s, stage), stage);
        }

        [Test]
        public void With_none_of_the_second_phase_he_has_bare_hands_in_Act_III_and_his_old_weapon_before_it()
        {
            var s = GameRules.DefaultSave(false);
            foreach (string stage in Late) Assert.AreEqual(GameRules.BareHands, GameRules.HeldWeapon(s, stage), stage);
            foreach (string stage in Early) Assert.AreEqual(GameRules.StarterWeaponId, GameRules.HeldWeapon(s, stage), stage);
        }

        [Test]
        public void A_weapon_of_the_other_phase_is_refused_for_a_stage_and_changes_nothing()
        {
            var s = Save();
            foreach (string stage in Early) Assert.IsFalse(GameRules.EquipItem(s, GearKind.Weapons, "ryujin", stage), stage);
            foreach (string stage in Late) Assert.IsFalse(GameRules.EquipItem(s, GearKind.Weapons, "shizuka", stage), stage);
            Assert.AreEqual(("kagetsu", "tenkai"), (s.equipped.weapon, s.equipped.weapon2));
            Assert.IsTrue(GameRules.EquipItem(s, GearKind.Weapons, "shizuka", Early[1]));
            Assert.IsTrue(GameRules.EquipItem(s, GearKind.Weapons, "ryujin", Late[0]));
            Assert.AreEqual(("shizuka", "ryujin"), (s.equipped.weapon, s.equipped.weapon2));
        }

        [Test]
        public void The_row_before_a_fight_and_the_Armory_offer_only_the_weapons_of_the_stage()
        {
            var s = Save();
            foreach (string stage in Early.Concat(Late))
            {
                var phase = Late.Contains(stage) ? WeaponPhase.Second : WeaponPhase.First;
                var row = LoadoutScreen.OwnedWeapons(s, stage).Select(w => w.Id).ToArray();
                Assert.AreEqual(9, row.Length, stage);
                Assert.IsTrue(row.All(id => GameRules.PhaseOf(id) == phase), stage);
                var armory = new ArmoryController(s, null, null, null, stage);
                Assert.AreEqual(phase, armory.Phase, stage + ": the Armory opens on it");
                Assert.IsFalse(armory.View.PhaseRestricted, stage);
                armory.SelectPhase(phase == WeaponPhase.First ? WeaponPhase.Second : WeaponPhase.First);
                Assert.IsTrue(armory.View.PhaseRestricted, stage);
                Assert.IsFalse(armory.Equip(), stage);
            }
        }
    }
}
