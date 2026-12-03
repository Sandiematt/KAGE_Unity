using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>The ledger warden's exported character, phase gates and fourth Act II rung.</summary>
    public class KasaneDataTests
    {
        [Test]
        public void The_warden_resolves_with_his_JS_stats_chain_and_fourth_rung()
        {
            RaikonAscendant.RegisterCues(); // EditMode does not run the shared eye cue's before-scene initializer.
            var d = CharacterCatalog.Get("kasane");
            Assert.AreEqual(470, d.jsHealth);
            Assert.AreEqual(470 * 1.55 * 100 / 232, d.MaxHealth(), 0.001);
            Assert.AreEqual(1.03f, d.damageMul);
            Assert.AreEqual(0.12f, d.defense);
            Assert.AreEqual(80f / 0.9f, d.postureMax, 0.001f);
            Assert.AreEqual(CharacterFlags.NoGrab, d.flags);
            Assert.AreEqual("boss", d.aiProfile);
            Assert.AreEqual("ledger_kusari", d.weaponId);
            Assert.AreEqual(WeaponFamilies.Chain, d.family);
            Assert.AreEqual("kasane", d.partSet);
            var rung = ActTwoSubBossLadder.Kasane;
            Assert.AreEqual(rung.groundSpeed, d.groundSpeedMul);
            Assert.AreEqual(rung.skill, d.aiSkill);
            Assert.AreEqual(rung.runInBeyond, d.runInBeyond);
            var boss = BossCatalog.Get(d.bossId);
            CollectionAssert.AreEqual(new[] { "The Ledger", "Balanced Accounts" }, boss.phases.Select(p => p.name));
            Assert.AreEqual(1f, boss.phases[0].at);
            Assert.AreEqual(0.5f, boss.phases[1].at);
            Assert.IsFalse(boss.phases[0].aggressive);
            Assert.IsTrue(boss.phases[1].aggressive);
            Assert.AreEqual(rung.damage1, boss.phases[0].damageMul);
            Assert.AreEqual(rung.moveRate2, boss.phases[1].moveRateMul);
            Assert.AreEqual(rung.cooldown2, boss.phases[1].cooldownMul);
            CollectionAssert.AreEquivalent(new[] { "ledgerFang", "kasaneChain", "kasane.weightFlick", "kasane.overheadHook" }, boss.phases[0].abilities);
            CollectionAssert.AreEquivalent(boss.phases[0].abilities.Append("ledgerStep"), boss.phases[1].abilities);
            CollectionAssert.AreEquivalent(boss.phases[1].abilities, d.abilities);
            var cast = AbilityCatalog.Get(KasaneAbilities.Chain).move;
            Assert.IsTrue(cast.contactRequiresHit);
            Assert.IsTrue(cast.onContact.hits.Single().critical);
            Assert.IsTrue(cast.cues.Any(c => c.cue == RaikonAscendant.EyeCue && !c.sound));
            foreach (var id in d.abilities)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a?.move, id);
                Assert.AreEqual(rung.chain1, a.chainChance(null), id);
                Assert.AreEqual(rung.beat1, a.chainBeat(null), id);
                foreach (var cue in a.move.cues) Assert.IsTrue(EffectCues.IsRegistered(cue.cue), cue.cue);
            }
        }

        [Test]
        public void The_reduced_fangs_and_step_keep_the_exported_windows_damage_and_reach()
        {
            CharacterCatalog.Get("kasane");
            foreach (var id in new[] { "ledgerFang", "ledgerStep" })
            {
                var js = JsTables.BossAbility(id);
                var a = AbilityCatalog.Get(id);
                Assert.AreEqual(js.Cd * 60, a.cooldownFrames, 0.001);
                Assert.AreEqual(js.Range[1] / 115, a.range.y, 0.001);
                Assert.AreEqual(js.Chance, a.chance, 0.001);
            }
            var fang = AbilityCatalog.Get("ledgerFang").move;
            Assert.AreEqual(30, fang.hits[0].from);
            CollectionAssert.AreEqual(new[] { 5, 8 }, fang.hits.Select(h => h.dmg));
            var step = AbilityCatalog.Get("ledgerStep").move;
            Assert.AreEqual(26, step.vaultFrom);
            Assert.AreEqual(140f / 115, step.vaultPast, 0.001);
            Assert.AreEqual(6, step.hits.Single().dmg);
        }
    }
}
