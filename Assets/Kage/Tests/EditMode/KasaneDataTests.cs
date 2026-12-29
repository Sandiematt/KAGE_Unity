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
            var d = CharacterCatalog.Get("kasane");
            Assert.AreEqual(470, d.jsHealth);
            Assert.AreEqual(470 * 2.60 * 100 / 232, d.MaxHealth(), 0.001);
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
            // since SAN-214 neither phase has an attack of the other's (docs/act2-sprite-moves/kasane.md)
            CollectionAssert.AreEquivalent(new[] { "ledgerFang", "kasaneChain", "kasane.weightFlick", "kasane.overheadHook", "kasane.ledgerSweep", "kasane.finalNotice",
                "kasane.contraEntry", "kasane.countersign", "kasane.dottedLine", "kasane.woundFist", "kasane.overdue", "kasane.stampedTwice" }, boss.phases[0].abilities);
            CollectionAssert.AreEquivalent(new[] { "ledgerStep", "kasane.auditSlam", "kasane.garnish", "kasane.doubleEntry", "kasane.lateFee", "kasane.foreclosure",
                "kasane.collateral", "kasane.deadWeight", "kasane.hauledIn", "kasane.trippedUp", "kasane.compoundInterest", "kasane.closedAccount" }, boss.phases[1].abilities);
            CollectionAssert.AreEquivalent(boss.phases[0].abilities.Concat(boss.phases[1].abilities), d.abilities);
            var cast = AbilityCatalog.Get(KasaneAbilities.Chain).move;
            Assert.IsTrue(cast.contactRequiresHit);
            Assert.IsTrue(cast.onContact.hits.Single().critical);
            foreach (var id in d.abilities)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a?.move, id);
                // Raikon's red eye says "no guard stops this": it is on no blow of his that a guard stops
                foreach (var m in new[] { a.move, a.move.onContact, a.move.counterAnswer })
                    if (m != null && m.hits.Any(w => !w.unguardable && w.level != HitLevel.Unblockable))
                        Assert.IsFalse(m.cues.Any(c => c.cue == RaikonAscendant.EyeCue), m.id + " can be guarded");
                if (a.pushAway) continue;       // his shove leads into nothing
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

        [Test]
        public void Ledger_Sweep_and_Audit_Slam_have_readable_tells_and_punish_windows()
        {
            CharacterCatalog.Get(Kasane.Id);
            var sweep = AbilityCatalog.Get(KasaneAbilities.Sweep).move;
            Assert.AreEqual(HitLevel.Low, sweep.hits.Single().level);
            Assert.GreaterOrEqual(sweep.hits[0].from, 16, "readable low tell");
            Assert.GreaterOrEqual(sweep.total - sweep.hits[0].to, 18, "punishable recovery");
            Assert.IsTrue(sweep.hits[0].chainWhip);

            var slam = AbilityCatalog.Get(KasaneAbilities.Slam).move;
            Assert.AreEqual(HitLevel.Overhead, slam.hits.Single().level);
            Assert.GreaterOrEqual(slam.hits[0].from, 28, "telegraphed heavy overhead");
            Assert.GreaterOrEqual(slam.total - slam.hits[0].to, 20, "punishable recovery");
            Assert.Greater(slam.armorTo, slam.armorFrom, "armoured wind-up");
            // the shock is laid beside the blow and not as the move's own hazard, which would end the windup on its first frame
            Assert.IsNull(slam.hazard);
            var shock = slam.extraHazards.Single();
            Assert.GreaterOrEqual(shock.frame + shock.def.telegraphFrames, slam.hits[0].from, "the deck breaks no sooner than the weight is down");
            Assert.IsTrue(shock.def.withMove && shock.def.endsWithMove, "on the clock of the move, and not at all when he is knocked out of it");
            Assert.IsTrue(EffectCues.IsRegistered(shock.def.telegraphCue), shock.def.telegraphCue);
            Assert.IsTrue(EffectCues.IsRegistered(shock.def.strikeCue), shock.def.strikeCue);
        }
    }
}
