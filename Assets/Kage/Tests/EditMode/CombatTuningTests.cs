using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class CombatTuningTests
    {
        GameObject root;
        SimulationMode2D simulation;
        FightLoop loop;
        Fighter hero, foe;
        ScriptedInput keys;

        [SetUp]
        public void SetUp()
        {
            simulation = Physics2D.simulationMode;
            root = new GameObject("Combat tuning");
            var builder = new FightBuilder(root.transform, 747, manualClock: true);
            builder.AddGround();
            keys = new ScriptedInput();
            hero = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, keys);
            foe = builder.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            builder.Build().Begin();
            loop = builder.Loop;
            hero.ResetForRound(-2f, 1f);
            foe.ResetForRound(2f, -1f);
            hero.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = simulation;
            Tuning.ClearOverrides();
        }

        HitInfo Blow() => new()
        {
            attacker = foe, dmg = 10, kb = Vector2.left * 4,
            w = new HitWindow { level = HitLevel.Mid, dmg = 10, stun = 20, otg = true }
        };

        [Test]
        public void Both_sides_gain_their_own_rage_amount_on_contact()
        {
            Tuning.Override(new CombatTuning { rageDealtBase = 1, rageDealtPerDamage = 0.2f, rageTakenBase = 2, rageTakenPerDamage = 0.5f });
            hero.meter = foe.meter = 0;
            var hit = Blow();
            var result = hero.ReceiveHit(hit);
            Assert.AreEqual(HitResult.Hit, result);
            foe.ResolveExternal(hero, hit, result);
            Assert.AreEqual(7f * hero.RageMul, hero.meter, 0.001f);
            Assert.AreEqual(3f * foe.RageMul, foe.meter, 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Ground_hit_cap_and_both_wake_thresholds_are_independent(bool quick)
        {
            Tuning.Override(new CombatTuning { otgCap = 1, wakeFrames = 5, quickWakeFrames = 2 });
            hero.state = FState.Down;
            hero.stateFrame = 0;
            var hit = Blow();
            Assert.IsTrue(hero.HittableBy(hit.w));
            hero.ReceiveHit(hit);
            Assert.IsFalse(hero.HittableBy(hit.w));
            for (int i = 0; i < (quick ? 2 : 5); i++)
            {
                if (quick) keys.Add(1, buttons: "P");
                loop.StepHeadless();
                Assert.AreEqual(FState.Down, hero.state);
            }
            if (quick) keys.Add(1, buttons: "P");
            loop.StepHeadless();
            Assert.AreEqual(FState.Attack, hero.state);
        }

        [Test]
        public void Block_push_and_rage_can_be_disabled_without_removing_guard()
        {
            Tuning.Override(new GuardTuning { blockPushScale = 0, blockPushBase = 0, blockRagePerDamage = 0 });
            keys.Add(12, buttons: "G");
            for (int i = 0; i < 12; i++) loop.StepHeadless();
            hero.meter = 0;
            Assert.AreEqual(HitResult.Blocked, hero.ReceiveHit(Blow()));
            Assert.AreEqual(0f, hero.rb.linearVelocity.x, 0.001f);
            Assert.AreEqual(0f, hero.meter);
        }

        [TestCase(FState.Hitstun, 3f)]
        [TestCase(FState.Blockstun, 6f)]
        [TestCase(FState.Down, 12f)]
        public void Each_reaction_has_its_own_braking_rate(FState state, float rate)
        {
            Tuning.Override(new CombatTuning { hitstunDecel = 3f, blockstunDecel = 6f, downDecel = 12f });
            hero.state = state;
            hero.rb.linearVelocity = Vector2.left * 2f;
            hero.PollInput();
            hero.Tick();
            Assert.AreEqual(-2f + rate * Time.fixedDeltaTime, hero.rb.linearVelocity.x, 0.0001f);
        }

        [Test]
        public void A_dash_uses_the_configured_speed_and_duration()
        {
            Tuning.Override(new LocomotionTuning { dashSpeed = 5f, dashFrames = 6 });
            keys.Add(1, fwd: 1, dash: true);
            hero.PollInput();
            hero.Tick();
            Assert.AreEqual(FState.Dash, hero.state);
            Assert.AreEqual(5f * hero.SpeedMul * (hero.Style?.moveMul ?? 1f) * (hero.Style?.dashMul ?? 1f), hero.rb.linearVelocity.x, 0.001f);
            for (int i = 0; i < 5; i++) loop.StepHeadless();
            Assert.AreEqual(FState.Dash, hero.state);
            loop.StepHeadless();
            Assert.AreEqual(FState.Idle, hero.state);
        }

        [Test]
        public void Ability_retry_and_string_slack_follow_AI_tuning()
        {
            Tuning.Override(new AiTuning { reactiveRetryFrames = 31, chainRangeSlack = 0.25f });
            Assert.AreEqual(31, AIInputSource.ReactiveRetryFrames);
            Assert.AreEqual(0.25f, AIInputSource.ChainRangeSlack);
        }

        [Test]
        public void Reader_uses_tuned_history_and_leads()
        {
            Tuning.Override(new AiTuning { mashWindowFrames = 3, mashing = 1, normalPlay = 1, guardLead = 2, dodgeLead = 3 });
            var reader = new ActTwoReader();
            hero.StartMove(((KatanaMoves)hero.moves).jab);
            reader.Observe(hero, 0);
            Assert.IsTrue(reader.IsMashing);
            Assert.AreEqual(1, ActTwoReader.NormalPlay);
            Assert.AreEqual(2, ActTwoReader.LeadFrames(BlowRead.Guard));
            Assert.AreEqual(3, ActTwoReader.LeadFrames(BlowRead.Dodge));
            reader.Observe(hero, 3);
            Assert.AreEqual(0, reader.Mash);
        }
    }
}
