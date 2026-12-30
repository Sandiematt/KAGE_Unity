using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Act I sub-boss ladder (<see cref="SubBossTier"/>, docs/act1-subbosses-vfx.md §5): sub-boss I is the gentlest and IV the hardest on every
    /// knob; they walk and run faster than before; their abilities string together on their rank's chance and beat; and each
    /// takes a combat look of its own (<see cref="CombatLook"/>).
    /// </summary>
    public class SubBossLadderTests
    {
        static readonly string[] ActOrder = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id };

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        /// <summary>Holds toward the opponent: a plain walk (or, held long enough, a run).</summary>
        sealed class HoldForward : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new() { dx = self.opponent != null && self.opponent.Pos.x < self.Pos.x ? -1 : 1 };
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            foreach (var id in ActOrder) CharacterCatalog.Get(id);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, Fighter kage, Fighter boss) Spawn(string bossId, IInputSource bossInput, float kageX, float bossX, IInputSource kageInput = null)
        {
            var root = new GameObject("Ladder_" + bossId);
            _roots.Add(root);
            var b = new FightBuilder(root.transform, 7071, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageInput ?? new StandStill());
            var boss = b.Spawn(CharacterCatalog.Get(bossId), 1, bossInput);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(kageX, 1f); kage.BeginFight();
            boss.ResetForRound(bossX, -1f); boss.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, boss);
        }

        // ------------------------------------------------------------------------------------------------ the ladder

        [TestCase(Tsugumi.Id, 1.26f)]
        [TestCase(Sayo.Id, 1.29f)]
        [TestCase(Kasane.Id, 1.36f)]
        [TestCase(Akari.Id, 1.40f)]
        public void Act_II_bosses_spawn_with_hurt_circles_at_their_body_scale(string id, float scale)
        {
            var (_, kage, boss) = Spawn(id, new StandStill(), -3f, 3f);
            Assert.That(boss.transform.lossyScale.y / kage.transform.lossyScale.y, Is.EqualTo(scale).Within(.0001f));
            var boxes = boss.GetComponentsInChildren<Hurtbox>();
            Assert.That(boxes.Length, Is.EqualTo(boss.def.hurt.Count).And.Positive);
            foreach (var box in boxes)
                Assert.That(box.Radius, Is.EqualTo(boss.def.hurt[box.Index].radius * scale).Within(.0001f), box.name);
        }

        [Test]
        public void The_ladder_is_the_four_sub_bosses_in_Act_I_order()
        {
            CollectionAssert.AreEqual(ActOrder, SubBossTier.Ladder.Select(t => t.id).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, SubBossTier.Ladder.Select(t => t.rank).ToArray());
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(ActOrder[i], Rules.GameRules.Stage("act1.sub" + (i + 1)).Enemy, "act1.sub" + (i + 1));
        }

        [Test]
        public void Every_rung_is_harder_than_the_one_before()
        {
            var t = SubBossTier.Ladder;
            var defs = ActOrder.Select(CharacterCatalog.Get).ToArray();
            for (int i = 1; i < 4; i++)
            {
                string who = t[i].id + " over " + t[i - 1].id;
                Assert.Greater(t[i].skill, t[i - 1].skill, who + ": AI skill");
                Assert.Greater(defs[i].damageMul * t[i].damage1, defs[i - 1].damageMul * t[i - 1].damage1, who + ": damage (JS dmg x tier)");
                Assert.Greater(defs[i].MaxHealth(), defs[i - 1].MaxHealth(), who + ": health");
                Assert.Less(t[i].cooldown1, t[i - 1].cooldown1, who + ": cooldowns");
                Assert.Greater(t[i].moveRate1, t[i - 1].moveRate1, who + ": attack speed");
                Assert.Greater(t[i].chain1, t[i - 1].chain1, who + ": strings more often");
                Assert.Less(t[i].beat1, t[i - 1].beat1, who + ": less time between links");
                Assert.Less(t[i].runInBeyond, t[i - 1].runInBeyond, who + ": runs the gap down sooner");
                Assert.GreaterOrEqual(defs[i].speedMul * defs[i].groundSpeedMul, defs[i - 1].speedMul * defs[i - 1].groundSpeedMul - 1e-4f, who + ": footwork");
            }
            foreach (var tier in t)
            {
                Assert.Greater(tier.chain2, tier.chain1, tier.id + ": Phase 2 strings more");
                Assert.Less(tier.cooldown2, tier.cooldown1, tier.id + ": Phase 2 recovers sooner");
                Assert.Greater(tier.damage2, tier.damage1, tier.id + ": Phase 2 hits harder");
            }
        }

        [Test]
        public void Each_sub_boss_carries_its_rung_into_the_fight()
        {
            foreach (var tier in SubBossTier.Ladder)
            {
                var ai = new AIInputSource();
                var (_, _, boss) = Spawn(tier.id, ai, -3f, 3f);
                Assert.AreEqual(tier.groundSpeed, boss.GroundMul, 1e-6, tier.id + " walk/run");
                Assert.AreEqual(tier.skill, ai.skill, 1e-6, tier.id + " AI skill");
                Assert.AreEqual(tier.runInBeyond, ai.runInBeyond, 1e-6, tier.id + " run-in");
                Assert.AreEqual(Mathf.Clamp01(ai.level + tier.skill), ai.Level, 1e-6);
                Assert.AreEqual(tier.cooldown1, boss.AbilityCooldownMul, 1e-6, tier.id + " Phase 1 cooldowns");
                Assert.AreEqual(boss.Character.moveRate * tier.moveRate1, boss.MoveRate, 1e-5, tier.id + " Phase 1 attack speed");
                var p = BossCatalog.Get(tier.id).phases;
                Assert.AreEqual(tier.damage2, p[1].damageMul, 1e-6);
                Assert.AreEqual(tier.phase2Speed, p[1].speedMul, 1e-6);
            }
        }

        [TestCase("kuroe")]
        [TestCase("garan")]
        [TestCase("hisame")]
        [TestCase("shiden")]
        public void A_sub_boss_walks_faster_than_Kage(string id)
        {
            // 22 frames of forward: up to walking speed, still under the run threshold (25 frames), so both only walk
            var (loopK, kage, _) = Spawn(id, new StandStill(), -5f, 5f, new HoldForward());
            for (int i = 0; i < 22; i++) loopK.StepHeadless();
            Assert.AreEqual(FState.Walk, kage.state);
            float kageWalk = Mathf.Abs(kage.LogicVelocity.x);

            var (loopB, _, boss) = Spawn(id, new HoldForward(), -5f, 5f);
            for (int i = 0; i < 22; i++) loopB.StepHeadless();
            Assert.AreEqual(FState.Walk, boss.state, id + " walks");
            float bossWalk = Mathf.Abs(boss.LogicVelocity.x);
            Assert.Greater(bossWalk, kageWalk * 1.05f,
                $"{id} walks faster than Kage: {bossWalk:0.00} vs {kageWalk:0.00} m/s (boss SpeedMul {boss.SpeedMul:0.00} x GroundMul {boss.GroundMul:0.00})");
        }

        [Test]
        public void A_far_off_sub_boss_runs_the_gap_down_instead_of_shuffling_in()
        {
            var ai = new AIInputSource();
            var (loop, kage, boss) = Spawn(Kuroe.Id, ai, -5f, 4f);
            float d0 = Mathf.Abs(boss.Pos.x - kage.Pos.x);
            bool ran = false;
            for (int i = 0; i < 100; i++)
            {
                loop.StepHeadless();
                kage.health = kage.maxHealth;
                ran |= boss.state == FState.Run;
            }
            Assert.IsTrue(ran, "broke into a run from " + d0.ToString("0.0") + " m");
            Assert.Less(Mathf.Abs(boss.Pos.x - kage.Pos.x), d0 - 3f, "closed most of the gap in 100 frames");
        }

        // ------------------------------------------------------------------------------------------------ attack patterns

        [Test]
        public void Each_kit_strings_its_abilities_on_its_rungs_chance_and_beat()
        {
            var kits = new (SubBossTier tier, string[] ids)[]
            {
                (SubBossTier.Kuroe, new[] { KuroeAbilities.SumiBaraiId, KuroeAbilities.BokusekiWaveId, KuroeAbilities.SumiNidanId, KuroeAbilities.ThunderRedactionId }),
                (SubBossTier.Garan, new[] { GaranAbilities.GedanComboId, GaranAbilities.TsuppariId, GaranAbilities.ShikoStompId, GaranAbilities.StormFistId, GaranAbilities.BrokenPalmId }),
                (SubBossTier.Hisame, new[] { HisameAbilities.RainGustId, HisameAbilities.LightningCutId, HisameAbilities.KasumiMaiId, HisameAbilities.SmokeBombId, HisameAbilities.InazumaStepId }),
                (SubBossTier.Shiden, new[] { ShidenAbilities.MakiOtoshiId, ShidenAbilities.SojutsuSweepId, ShidenAbilities.VanguardBreakId, ShidenAbilities.RaijinLanceId, ShidenAbilities.ChargeId }),
            };
            foreach (var (tier, ids) in kits)
            {
                var own = CharacterCatalog.Get(tier.id).abilities;
                foreach (var id in ids)
                {
                    var a = AbilityCatalog.Get(id);
                    Assert.IsNotNull(a, id);
                    Assert.IsNotEmpty(a.chain, id + " strings into a follow-up");
                    foreach (var next in a.chain) CollectionAssert.Contains(own, next, id + " -> " + next + " is " + tier.id + "'s own");
                    Assert.AreEqual(tier.chain1, a.chainChance(null), 1e-6, id + " Phase 1 chance");
                    Assert.AreEqual(tier.beat1, a.chainBeat(null), id + " Phase 1 beat");
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ the looks

        [Test]
        public void Each_sub_boss_takes_its_own_look_and_Kage_the_generic_one()
        {
            foreach (var id in ActOrder)
            {
                var (_, kage, boss) = Spawn(id, new StandStill(), -2f, 2f);
                Assert.AreEqual(id, boss.Look.GetType().Name.Replace("Look", "").ToLowerInvariant(), "its own look");
                Assert.IsNull(kage.Look, "Kage keeps the generic trails and bursts");
            }
        }
    }
}
