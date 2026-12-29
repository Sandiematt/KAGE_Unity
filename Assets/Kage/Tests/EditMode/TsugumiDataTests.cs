using System.Linq;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>Tsugumi's catalog data and the ability slots available in each phase (SAN-163).</summary>
    public class TsugumiDataTests
    {
        [Test]
        public void Tsugumi_has_the_courier_stats_weapon_and_agile_profile()
        {
            var d = CharacterCatalog.Get("tsugumi");
            Assert.IsNotNull(d);
            Assert.AreEqual("Tsugumi", d.displayName);
            Assert.AreEqual("the Memory Courier", d.title);
            Assert.AreEqual(380, d.jsHealth);
            Assert.AreEqual(380f * d.healthMul * 100f / 232f, d.MaxHealth(), 1e-3, "through the shared health scale");
            Assert.AreEqual(1.06f, d.damageMul, 1e-6);
            Assert.AreEqual(0.05f, d.defense, 1e-6);
            Assert.AreEqual(1.14f, d.speedMul, 1e-6);
            Assert.AreEqual(80f / 1.2f, d.postureMax, 1e-4, "the sub-boss posture bar fills at her JS poise rate");
            Assert.AreEqual("courier_kunai", d.weaponId);
            Assert.AreEqual(WeaponFamilies.Twin, d.family);
            Assert.AreEqual(d.family, WeaponFamilies.FamilyIdOf(d.weaponId));
            Assert.AreEqual("agile", d.aiProfile);
            Assert.AreEqual(d.id, d.partSet);
            Assert.IsNotNull(CharacterCatalog.PartSet(d.partSet));
            Assert.AreEqual(d.id, d.bossId);
        }

        [Test]
        public void The_boss_data_keeps_the_JS_phases_and_every_ability_and_cue_resolves()
        {
            var d = CharacterCatalog.Get("tsugumi");
            var boss = BossCatalog.Get(d.bossId);
            Assert.AreEqual(2, boss.Count);
            Assert.AreEqual("Delivery", boss.phases[0].name);
            Assert.AreEqual(1f, boss.phases[0].at);
            Assert.IsFalse(boss.phases[0].berserk);
            // since SAN-214 the phases share nothing but the answer to a jump (docs/act2-sprite-moves/tsugumi.md)
            CollectionAssert.AreEquivalent(new[] { "courierStep", "tsugumiFan", "tsugumi.dashCut", "tsugumi.risingKnife", "tsugumi.backstepToss", "tsugumi.undelivered",
                "tsugumi.coldCall", "tsugumi.knockTwice", "tsugumi.signedFor", "tsugumi.doorShut",          // the three behind Cold Call: the owner, 2026-12-29
                "tsugumi.returned" }, boss.phases[0].abilities);
            Assert.AreEqual("Return to Sender", boss.phases[1].name);
            Assert.AreEqual(0.5f, boss.phases[1].at);
            Assert.IsTrue(boss.phases[1].berserk);
            CollectionAssert.AreEquivalent(new[] { "lunge", "tsugumi.glassScissor", "tsugumi.risingKnife", "tsugumi.returnPost", "tsugumi.overflight", "tsugumi.express",
                "tsugumi.postageDue", "tsugumi.smallPrint", "tsugumi.homeAddress", "tsugumi.falseAddress", "tsugumi.wingbeat", "tsugumi.deadLetters" }, boss.phases[1].abilities);
            CollectionAssert.AreEqual(new[] { "courierStep", "lunge", "tsugumiFan", "tsugumi.dashCut", "tsugumi.risingKnife", "tsugumi.backstepToss", "tsugumi.returned", "tsugumi.glassScissor",
                "tsugumi.undelivered", "tsugumi.coldCall", "tsugumi.returnPost", "tsugumi.overflight", "tsugumi.express", "tsugumi.falseAddress", "tsugumi.wingbeat", "tsugumi.deadLetters",
                "tsugumi.knockTwice", "tsugumi.signedFor", "tsugumi.doorShut", "tsugumi.postageDue", "tsugumi.smallPrint", "tsugumi.homeAddress" }, d.abilities);
            CollectionAssert.AreEquivalent(d.abilities, boss.phases[0].abilities.Union(boss.phases[1].abilities));
            Assert.AreSame(TsugumiAbilities.Unsealed, boss.phases[1].enterMove, "she shows the change first");
            Assert.AreSame(AbilityCatalog.Get("lunge").move, boss.phases[1].enterMove.then, "and the lunge the phase is named for follows it");
            foreach (string state in new[] { "Jump", "Roll", "BackStep" })
                Assert.IsTrue(SpriteRoster.Get(Tsugumi.Id).Clips.ContainsKey(state + "@" + boss.phases[1].stance), $"she is drawn in her second stance in {state} too");

            foreach (var id in d.abilities)
            {
                var move = AbilityCatalog.Get(id)?.move;
                Assert.IsNotNull(move, id);
                Assert.IsNotEmpty(move.cues);
                foreach (var cue in move.cues) Assert.IsTrue(EffectCues.IsRegistered(cue.cue), cue.cue);
                // accents are heard (MoveDef.Accent, SAN-214) and leave the shared warning of a blow in place; a cue that took its place would not
                Assert.IsFalse(move.HasAuthoredTell, id);
            }
            var fan = AbilityCatalog.Get("tsugumiFan").move;
            Assert.IsNotNull(fan.projectile);
            Assert.AreEqual(2, fan.extraThrows.Count);
            Assert.IsTrue(EffectCues.IsRegistered(fan.projectile.flightCue));
            Assert.IsTrue(EffectCues.IsRegistered(fan.projectile.hitCue));
        }

        /// <summary>Rung one of the Act II ladder, applied the way the Act I sub-bosses apply theirs (SubBossLadderTests).</summary>
        [Test]
        public void She_carries_rung_one_of_the_Act_II_ladder()
        {
            var t = ActTwoSubBossLadder.Tsugumi;
            var d = CharacterCatalog.Get(Tsugumi.Id);
            Assert.AreEqual(t.groundSpeed, d.groundSpeedMul, 1e-6, "walk/run");
            Assert.AreEqual(t.runInBeyond, d.runInBeyond, 1e-6, "run-in");
            Assert.AreEqual(t.skill, d.aiSkill, 1e-6, "AI skill");

            var p = BossCatalog.Get(Tsugumi.Id).phases;
            Assert.AreEqual(t.moveRate1, p[0].moveRateMul, 1e-6);
            Assert.AreEqual(t.damage1, p[0].damageMul, 1e-6);
            Assert.AreEqual(t.cooldown1, p[0].cooldownMul, 1e-6);
            Assert.AreEqual(t.moveRate2, p[1].moveRateMul, 1e-6);
            Assert.AreEqual(t.damage2, p[1].damageMul, 1e-6);
            Assert.AreEqual(t.cooldown2, p[1].cooldownMul, 1e-6);
            Assert.AreEqual(t.phase2Speed, p[1].speedMul, 1e-6);

            var fan = AbilityCatalog.Get(TsugumiAbilities.FanId);
            CollectionAssert.AreEqual(new[] { TsugumiAbilities.DashCutId, TsugumiAbilities.StepId }, fan.chain, "the fan is followed in");
            foreach (var next in fan.chain) CollectionAssert.Contains(d.abilities, next);
            Assert.AreEqual(t.chain1, fan.chainChance(null), 1e-6, "Phase 1 chance");
            Assert.AreEqual(t.beat1, fan.chainBeat(null), "Phase 1 beat");
        }
    }
}
