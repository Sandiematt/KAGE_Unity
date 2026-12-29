using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Play the ledger exchange through the input slots, real chain hit geometry and defence resolution.</summary>
    public class KasaneFightTests
    {
        GameObject root;
        SimulationMode2D sim;
        Fighter kage, kasane;
        FightLoop loop;
        ScriptedInput kageInput, foeInput;
        readonly List<CombatEvent> events = new();

        [SetUp]
        public void SetUp() => sim = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (root != null) Object.DestroyImmediate(root);
            Physics2D.simulationMode = sim;
            GameFeel.ManualClock = null;
            events.Clear();
        }

        void Fight(float distance = 2.15f, AIInputSource ai = null, int seed = 166)
        {
            kageInput = new ScriptedInput();
            foeInput = new ScriptedInput();
            root = new GameObject("Ledger exchange");
            var builder = new FightBuilder(root.transform, seed, manualClock: true);
            builder.AddGround();
            kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageInput);
            kasane = builder.Spawn(CharacterCatalog.Get(Kasane.Id), 1, (IInputSource)ai ?? foeInput);
            var ctx = builder.Build();
            loop = builder.Loop;
            ctx.Events.Published += events.Add;
            ctx.Begin();
            kage.ResetForRound(-distance / 2f, 1f);
            kasane.ResetForRound(distance / 2f, -1f);
            kage.BeginFight();
            kasane.BeginFight();
            loop.StepHeadless();
        }

        void Until(Func<bool> condition, int limit = 180)
        {
            for (int i = 0; i < limit && !condition(); i++) loop.StepHeadless();
            Assert.IsTrue(condition(), "Timed out. Moves: " + string.Join(", ", events
                .Where(e => e.Type == CombatEventType.MoveStarted).Select(e => e.MoveId)));
        }

        bool Saw(CombatEventType type, string move) => events.Any(e => e.Type == type && e.MoveId == move);

        /// <summary>At half health he settles into Balanced Accounts first (<see cref="PhaseDef.enterMove"/>, SAN-214). Nothing pressed before that is over is played.</summary>
        void Settled()
        {
            Until(() => kasane.move == KasaneAbilities.Entry);
            Until(() => !kasane.Busy);
        }

        /// <summary>Contra Entry: a blow from the front that meets the taut chain is turned aside and countersigned.</summary>
        [Test]
        public void ABlowIntoTheTautChain_IsCountersigned()
        {
            Fight(1.1f);
            foeInput.Add(1, ability: AIInputSource.SlotOf(kasane, KasaneAbilities.Contra));
            Until(() => kasane.move?.id == KasaneAbilities.Contra && kasane.moveFrame >= 10);
            kage.StartMove(kage.moves.Select(Btn.S, 0, 0, false, kage));
            Until(() => kasane.move?.id == KasaneAbilities.ContraAnswer, 40);
        }

        void Cast()
        {
            foeInput.Add(1, ability: AIInputSource.SlotOf(kasane, KasaneAbilities.Chain));
            Until(() => kasane.move?.id == KasaneAbilities.Chain);
        }

        [Test]
        public void A_chain_hit_hauls_Kage_into_a_critical_sickle_reap()
        {
            Fight();
            Cast();
            Until(() => Saw(CombatEventType.Hit, KasaneAbilities.Chain));
            float caughtAt = kage.Pos.x;
            Until(() => Saw(CombatEventType.Hit, KasaneAbilities.Reap));
            Assert.Greater(kage.Pos.x - caughtAt, 0.65f, "the caught fighter crossed the floor");
            Assert.IsTrue(events.Single(e => e.Type == CombatEventType.Hit && e.MoveId == KasaneAbilities.Reap).Crit);
        }

        [Test]
        public void Holding_guard_entangles_with_heavy_posture_and_long_blockstun()
        {
            Fight();
            kageInput.Add(120, buttons: "G");
            Cast();
            Until(() => Saw(CombatEventType.Blocked, KasaneAbilities.Chain));
            Assert.AreEqual(FState.Blockstun, kage.state);
            Assert.GreaterOrEqual(kage.Posture, 20f);
            int start = kage.ctx.Clock.Frame;
            Until(() => kage.state != FState.Blockstun);
            Assert.GreaterOrEqual(kage.ctx.Clock.Frame - start, 24);
            Assert.IsFalse(Saw(CombatEventType.MoveStarted, KasaneAbilities.Reap));
        }

        [Test]
        public void Parrying_the_weight_opens_a_counter_punish_and_cancels_the_reap()
        {
            Fight();
            Cast();
            Until(() => kasane.moveFrame >= 26);
            kageInput.Add(5, buttons: "G");
            Until(() => Saw(CombatEventType.Parried, KasaneAbilities.Chain));
            Assert.AreEqual(FState.Hitstun, kasane.state);
            Assert.Greater(kasane.CounterOpenLeft, Tuning.Get<ParryTuning>().subStaggerFrames +
                Tuning.Get<ParryTuning>().counterGraceFrames);
            Assert.AreEqual(0f, kage.Posture);
            kageInput.Add(9, fwd: 1, dash: true).Add(1, fwd: 1, buttons: "S");
            Until(() => kage.CounterHitsLanded > 0);
            Assert.IsFalse(Saw(CombatEventType.MoveStarted, KasaneAbilities.Reap));
        }

        [Test]
        public void A_throw_in_reach_whiffs_on_the_warden()
        {
            Fight(0.68f);
            var grab = kage.moves.throwGrab;
            Assert.Less(Mathf.Abs(kage.Pos.x - kasane.Pos.x), grab.grabRange);
            Assert.IsTrue(kasane.CanBeThrown, "standing in a throwable state");
            kage.StartMove(grab);
            Until(() => kage.move == grab.whiff);
            Assert.AreNotEqual(FState.Thrown, kasane.state);
            Assert.AreEqual(kasane.maxHealth, kasane.health);
        }

        [Test]
        public void A_missed_weight_leaves_Kage_in_place_and_never_starts_the_reap()
        {
            Fight(5f);
            float start = kage.Pos.x;
            Cast();
            Until(() => kasane.state != FState.Attack);
            Assert.AreEqual(start, kage.Pos.x, 0.01f);
            Assert.IsFalse(Saw(CombatEventType.MoveStarted, KasaneAbilities.Reap));
        }

        [Test]
        public void Half_health_opens_Balanced_Accounts_and_enables_Ledger_Step()
        {
            var ai = new AIInputSource { passive = true };
            Fight(2f, ai);
            int slot = AIInputSource.SlotOf(kasane, KasaneAbilities.Step);
            kasane.health = kasane.maxHealth * 0.51f;
            loop.StepHeadless();
            Assert.IsFalse(kasane.AbilityReady(slot));
            Assert.IsFalse(ai.aggressive);
            kasane.health = kasane.maxHealth * 0.5f;
            loop.StepHeadless();
            Assert.AreEqual("Balanced Accounts", kasane.Phases.Current.name);
            Assert.IsTrue(kasane.AbilityReady(slot));
            Assert.IsTrue(ai.aggressive);
            Assert.Zero(ai.profile.jumpRate, "he has nothing to strike with in the air, in this phase either");
            kasane.input = foeInput;
            Settled();
            foeInput.Add(1, ability: slot);
            Until(() => Saw(CombatEventType.Hit, KasaneAbilities.Step));
            Assert.Less(kasane.Pos.x, kage.Pos.x, "the step crossed Kage before the cut");
            Assert.Greater(kasane.facing, 0f, "the sickle turned back towards him");
        }

        [Test]
        public void Kasane_brings_the_overhead_hook_down_on_a_held_guard()
        {
            var ai = new AIInputSource { passive = true };
            Fight(1.15f, ai);
            kageInput.Add(180, buttons: "G");
            Until(() => kage.IsGuarding);
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Hook));
            Assert.AreEqual("Hook the held guard", ai.LastStyleRule);
            Assert.AreEqual(HitLevel.Overhead, kasane.move.hits[0].level);
        }

        [Test]
        public void A_flurry_at_weight_range_draws_the_short_cast()
        {
            var ai = new AIInputSource { passive = true };
            Fight(6f, ai);
            for (int i = 0; i < 8; i++) kageInput.Add(1, buttons: "P").Add(25);
            Until(() => ai.Reader.Mash >= ActTwoReader.NormalPlay, 240);
            kasane.Warp(new Vector2(kage.Pos.x + 2.2f, kasane.Pos.y), kage.Pos.x);
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Flick));
            // since SAN-214 he throws the same cast at a jab that has missed as well: whichever of the two comes up first
            CollectionAssert.Contains(new[] { "Throw into the flurry", "Cast into the miss" }, ai.LastStyleRule);
        }

        [Test]
        public void Inside_the_chain_he_steps_back()
        {
            var ai = new AIInputSource { passive = true };
            Fight(0.76f, ai);
            // he has two attacks for a Kage who stands against him now, and mostly takes one of those (SAN-214). This is what he does while neither is ready
            kasane.SetEnabledAbilities(KasaneAbilities.LedgerKit.Where(id => !AbilityCatalog.Get(id).inside));
            float start = kasane.Pos.x;
            ai.passive = false;
            Until(() => ai.LastStyleRule == "Give ground");
            Until(() => kasane.Pos.x > start + 0.25f);
        }

        [TestCase(false, false, BlowRead.Guard)]
        [TestCase(true, false, BlowRead.Parry)]
        [TestCase(true, true, BlowRead.Guard)]
        public void Original_reader_The_timed_read_parries_a_repeated_cut_but_guards_the_weight(bool repeat, bool weight, BlowRead expected)
        {
            BossDifficultyTests.UseOriginalReader();
            // At six metres the reader sees each start, but keeps its answer armed until the blow is in reach.
            // Seed 170's first style roll lies between the fresh-cut and familiar-cut parry chances.
            var ai = new AIInputSource { passive = true };
            Fight(6f, ai, seed: 170);
            if (weight)
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;     // Object.Destroy complains in edit mode as the old blade goes
                kage.EquipWeapon("yamigama");
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            }
            var blow = kage.moves.Select(Btn.S, weight ? 1 : 0, 0, false, kage);
            if (repeat)
            {
                kage.StartMove(blow);
                Until(() => ai.Reader.TimesSeen(blow.id) == 1);
                Until(() => !kage.InAttackMove);
                loop.StepHeadless();
            }
            ai.passive = false;
            kage.StartMove(blow);
            loop.StepHeadless();
            Assert.AreEqual(repeat ? 2 : 1, ai.Reader.TimesSeen(blow.id));
            int lead = ActTwoReader.LeadFrames(expected);
            Assert.AreEqual(BlowRead.Pass, ai.Reader.TakeDue(lead + 1));
            Assert.AreEqual(expected, ai.Reader.TakeDue(lead));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Failing_posture_selects_retreat_or_the_full_cast(bool ownGuard)
        {
            var ai = new AIInputSource { passive = true };
            Fight(2f, ai);
            var pressed = ownGuard ? kasane : kage;
            pressed.AddPosture(pressed.PostureMax * 0.7f, ownGuard ? kage : kasane);
            ai.passive = false;
            if (ownGuard)
            {
                float start = kasane.Pos.x;
                Until(() => ai.LastStyleRule == "Rest the chain arm");
                Until(() => kasane.Pos.x > start + 0.25f);
            }
            else
            {
                Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Chain));
                Assert.AreEqual("Catch the failing guard", ai.LastStyleRule);
            }
        }

        [Test]
        public void Outside_his_rules_the_shared_AI_takes_the_first_decision()
        {
            var ai = new AIInputSource { passive = true };
            Fight(6.4f, ai);
            ai.passive = false;
            Until(() => ai.StyleDecisionsAsked > 0);
            Assert.Zero(ai.StyleRulesFired);
            Until(() => kasane.state != FState.Idle || kasane.GuardHeld);
            Assert.Zero(ai.StyleRulesFired);
        }

        [Test]
        public void Ledger_Sweep_beats_standing_guard_and_is_blocked_by_low_guard()
        {
            Fight(1.9f);
            kageInput.Add(90, buttons: "G");
            foeInput.Add(1, ability: AIInputSource.SlotOf(kasane, KasaneAbilities.Sweep));
            Until(() => Saw(CombatEventType.Hit, KasaneAbilities.Sweep));
            Assert.Less(kage.health, kage.maxHealth);

            TearDown();
            Fight(1.9f);
            kageInput.Add(90, dy: -1, buttons: "G");
            foeInput.Add(1, ability: AIInputSource.SlotOf(kasane, KasaneAbilities.Sweep));
            Until(() => Saw(CombatEventType.Blocked, KasaneAbilities.Sweep));
        }

        [Test]
        public void Audit_Slam_opens_in_Balanced_Accounts_and_lands_armoured_overhead_with_shock()
        {
            Fight(1.85f);
            int slot = AIInputSource.SlotOf(kasane, KasaneAbilities.Slam);
            Assert.IsFalse(kasane.AbilityReady(slot), "locked in Phase 1");
            kasane.health = kasane.maxHealth * 0.49f;
            loop.StepHeadless();
            Assert.IsTrue(kasane.AbilityReady(slot), "enabled in Phase 2");
            Settled();
            foeInput.Add(1, ability: slot);
            Until(() => Saw(CombatEventType.Hit, KasaneAbilities.Slam) || Saw(CombatEventType.Hit, KasaneAbilities.SlamShock));
            Assert.Less(kage.health, kage.maxHealth);
        }

        [Test]
        public void KasaneStyle_plays_Ledger_Sweep_Audit_Slam_and_Phase_2_corner_Ledger_Step()
        {
            // Standing guard at sweep range -> Ledger Sweep ("Sweep the standing guard").
            var ai = new AIInputSource { passive = true };
            Fight(1.9f, ai, seed: 401);
            kageInput.Add(180, buttons: "G");
            Until(() => kage.IsGuarding);
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Sweep), 240);
            Assert.AreEqual("Sweep the standing guard", ai.LastStyleRule);

            // Phase 2 cornered Kage -> Audit Slam ("Settle the corner").
            TearDown();
            ai = new AIInputSource { passive = true };
            Fight(1.8f, ai, seed: 402);
            kage.Warp(new Vector2(kage.StageLeft, kage.Pos.y), kasane.Pos.x);
            kasane.Warp(new Vector2(kage.Pos.x + 1.7f, kasane.Pos.y), kage.Pos.x);
            kasane.health = kasane.maxHealth * 0.49f;
            loop.StepHeadless();
            Settled();
            Assert.IsTrue(AIInputSource.WallBehind(kage, kasane), "Kage is backed against the left wall");
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Slam), 240);
            Assert.AreEqual("Settle the corner", ai.LastStyleRule);

            // Phase 2 cornered Kasane -> Ledger Step ("Step out of the corner").
            TearDown();
            ai = new AIInputSource { passive = true };
            Fight(1.8f, ai, seed: 403);
            kasane.Warp(new Vector2(kasane.StageRight, kasane.Pos.y), kage.Pos.x);
            kage.Warp(new Vector2(kasane.Pos.x - 1.6f, kage.Pos.y), kasane.Pos.x);
            kasane.health = kasane.maxHealth * 0.49f;
            loop.StepHeadless();
            Settled();
            Assert.IsTrue(AIInputSource.WallBehind(kasane, kage), "Kasane is backed against the right wall");
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, KasaneAbilities.Step), 240);
            Assert.AreEqual("Step out of the corner", ai.LastStyleRule);
        }
    }
}
