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
            CollectionAssert.AreEquivalent(new[] { "courierStep", "tsugumiFan", "tsugumi.dashCut", "tsugumi.risingKnife" },
                boss.phases[0].abilities);
            Assert.AreEqual("Return to Sender", boss.phases[1].name);
            Assert.AreEqual(0.5f, boss.phases[1].at);
            Assert.IsTrue(boss.phases[1].berserk);
            CollectionAssert.AreEqual(new[] { "courierStep", "lunge", "tsugumiFan", "tsugumi.dashCut", "tsugumi.risingKnife" },
                d.abilities);
            CollectionAssert.AreEquivalent(d.abilities, boss.phases[1].abilities);
            Assert.AreSame(AbilityCatalog.Get("lunge").move, boss.phases[1].enterMove);

            foreach (var id in d.abilities)
            {
                var move = AbilityCatalog.Get(id)?.move;
                Assert.IsNotNull(move, id);
                Assert.IsNotEmpty(move.cues);
                foreach (var cue in move.cues)
                {
                    Assert.IsTrue(EffectCues.IsRegistered(cue.cue), cue.cue);
                    Assert.IsFalse(cue.sound, cue.cue);
                }
            }
            var fan = AbilityCatalog.Get("tsugumiFan").move;
            Assert.IsNotNull(fan.projectile);
            Assert.AreEqual(2, fan.extraThrows.Count);
            Assert.IsTrue(EffectCues.IsRegistered(fan.projectile.flightCue));
            Assert.IsTrue(EffectCues.IsRegistered(fan.projectile.hitCue));
        }
    }
}
