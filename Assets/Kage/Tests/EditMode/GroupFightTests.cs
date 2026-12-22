using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class GroupFightTests
    {
        GameObject root;
        FightLoop loop;
        FightBuilder builder;
        SimulationMode2D simulation;
        Fighter hero, front, rear;
        ScriptedInput heroKeys, frontKeys, rearKeys;
        readonly List<CombatEvent> events = new();
        EngagementManager Group => loop.Context.Engagement;

        [SetUp]
        public void SetUp()
        {
            simulation = Physics2D.simulationMode;
            events.Clear();
            root = new GameObject("Group fight");
            builder = new FightBuilder(root.transform, 438, manualClock: true);
            builder.AddGround();
            heroKeys = new ScriptedInput();
            frontKeys = new ScriptedInput();
            rearKeys = new ScriptedInput();
            hero = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, 0f, 1f, heroKeys);
            var footman = CharacterCatalog.Get("order_footman");
            front = builder.Spawn(footman, 1, 0.75f, -1f, frontKeys);
            rear = builder.Spawn(footman, 1, -0.9f, 1f, rearKeys);
            var context = builder.Build();
            context.Events.Published += events.Add;
            context.Begin();
            loop = builder.Loop;
            foreach (var fighter in context.Fighters) fighter.BeginFight();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Physics2D.simulationMode = simulation;
            GameFeel.ManualClock = null;
            Tuning.ClearOverrides();
        }

        void Step(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                int limit = 300;
                while (!loop.StepHeadless()) Assert.Positive(--limit);
            }
        }

        void RearBrain()
        {
            rear.input = new AIInputSource { profile = new AiProfile() };
        }

        void StrikeWaitingFoe()
        {
            Assert.IsFalse(Group.IsEngaged(rear));
            var hit = new HitInfo { attacker = hero, w = new HitWindow { stun = 8, level = HitLevel.Mid }, dmg = 1 };
            Assert.AreEqual(HitResult.Hit, rear.ReceiveHit(hit));
        }

        [Test]
        public void Only_one_foe_can_commit_and_a_denied_press_never_leaks()
        {
            frontKeys.Add(1, buttons: "S");
            rearKeys.Add(1, buttons: "P");
            Step();
            Assert.IsTrue(front.InAttackMove);
            Assert.IsFalse(rear.CommittedToAttack);
            Step(60);
            Assert.IsFalse(events.Exists(entry => entry.Source == rear && entry.Type == CombatEventType.MoveStarted));
        }

        [Test]
        public void The_gap_restarts_on_contact_and_ignores_hitstop()
        {
            const int gap = 30;
            Tuning.Override(new EngagementTuning { attackGapFrames = gap });
            frontKeys.Add(1, buttons: "P");
            for (int tick = 0; tick < 20 && !events.Exists(entry => entry.Type == CombatEventType.Hit); tick++) Step();
            Assert.IsTrue(events.Exists(entry => entry.Source == front && entry.Type == CombatEventType.Hit));
            loop.Context.Clock.Hitstop(gap);
            Step(gap - 2);
            rearKeys.Add(1, buttons: "P").Add(1, buttons: "P");
            Step();
            Assert.IsFalse(rear.CommittedToAttack);
            Step();
            Assert.IsTrue(rear.InAttackMove);
        }

        [Test]
        public void A_short_gap_cannot_split_the_windows_of_one_move()
        {
            Tuning.Override(new EngagementTuning { attackGapFrames = 1 });
            Step();
            // Borrow Kage's two-window attack for this coordination check.
            front.StartMove(((KatanaMoves)hero.moves).crownWheel);
            Step(21);
            Assert.IsTrue(front.InAttackMove);
            rearKeys.Add(1, buttons: "P");
            Step();
            Assert.IsFalse(rear.CommittedToAttack);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Legacy_or_disabled_coordination_keeps_the_old_simultaneous_presses(bool legacy)
        {
            Tuning.Override(new EngagementTuning { groupCoordination = legacy });
            if (legacy) hero.input = new AIInputSource { profile = AiProfiles.Get(AiProfiles.LegacyId), passive = true };
            frontKeys.Add(1, buttons: "P");
            rearKeys.Add(1, buttons: "P");
            Step();
            Assert.IsTrue(front.InAttackMove && rear.InAttackMove);
        }

        [Test]
        public void A_waiting_foe_covers_a_low_blow_without_taking_a_slot()
        {
            Tuning.Override(new EngagementTuning { maxAttackers = 1 });
            RearBrain();
            Step();
            hero.SetFacing(-1f);
            hero.StartMove(((KatanaMoves)hero.moves).sweep);
            Step();
            Assert.IsTrue(rear.IsGuarding && rear.LowGuard);
            Step(16);
            Assert.IsTrue(events.Exists(entry => entry.Target == rear && entry.Type == CombatEventType.Blocked));
            Assert.IsFalse(Group.IsEngaged(rear));
        }

        [Test]
        public void A_hit_promotes_the_waiter_and_it_answers_after_stun()
        {
            Tuning.Override(new EngagementTuning { maxAttackers = 1 });
            RearBrain();
            Step();
            StrikeWaitingFoe();
            Step();
            CollectionAssert.AreEqual(new[] { rear }, Group.Engaged);
            Assert.IsFalse(rear.CommittedToAttack);
            Step(40);
            Assert.IsTrue(events.Exists(entry => entry.Source == rear && entry.Type == CombatEventType.MoveStarted));
        }

        [Test]
        public void A_third_foe_can_replace_the_idle_partner_but_not_the_attacker()
        {
            var third = builder.Spawn(CharacterCatalog.Get("order_footman"), 1, -2.5f, 1f, new AIInputSource());
            third.BeginFight();
            frontKeys.Add(1, buttons: "S");
            Step();
            Assert.IsFalse(Group.IsEngaged(third));
            var hit = new HitInfo { attacker = hero, w = new HitWindow { stun = 8, level = HitLevel.Unblockable }, dmg = 1 };
            Assert.AreEqual(HitResult.Hit, third.ReceiveHit(hit));
            Step();
            CollectionAssert.AreEquivalent(new[] { front, third }, Group.Engaged);
            Assert.IsFalse(Group.MayAttack(third));
        }

        [Test]
        public void A_round_reset_forgets_the_previous_token()
        {
            frontKeys.Add(1, buttons: "S");
            Step();
            Assert.IsFalse(Group.MayAttack(rear));
            hero.ResetForRound(0f, 1f);
            front.ResetForRound(0.75f, -1f);
            rear.ResetForRound(-0.9f, 1f);
            foreach (var fighter in loop.Context.Fighters) fighter.BeginFight();
            rearKeys.Add(1, buttons: "P");
            Step();
            Assert.IsTrue(rear.InAttackMove);
        }

        [Test]
        public void Retaliation_waits_for_a_committed_foe_to_finish()
        {
            Tuning.Override(new EngagementTuning { maxAttackers = 1 });
            frontKeys.Add(1, buttons: "S");
            Step();
            StrikeWaitingFoe();
            Step();
            CollectionAssert.AreEqual(new[] { front }, Group.Engaged);
            Step(60);
            CollectionAssert.AreEqual(new[] { rear }, Group.Engaged);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void The_pincer_answers_a_block_not_a_clean_hit(bool guard)
        {
            RearBrain();
            if (guard) heroKeys.Add(100, buttons: "G");
            Step(14);
            frontKeys.Add(1, buttons: "P");
            Step(60);
            var result = guard ? CombatEventType.Blocked : CombatEventType.Hit;
            int contact = events.FindIndex(entry => entry.Source == front && entry.Target == hero && entry.Type == result);
            Assert.GreaterOrEqual(contact, 0, "opener must connect");
            int answer = events.FindIndex(entry => entry.Source == rear && entry.Type == CombatEventType.MoveStarted);
            if (guard) Assert.Greater(answer, contact);
            else Assert.AreEqual(-1, answer);
        }

        [Test]
        public void Losing_the_flank_cancels_a_pending_pincer()
        {
            RearBrain();
            heroKeys.Add(100, buttons: "G");
            Step(14);
            frontKeys.Add(1, buttons: "P");
            for (int tick = 0; tick < 25 && !events.Exists(entry => entry.Type == CombatEventType.Blocked); tick++) Step();
            Assert.IsTrue(events.Exists(entry => entry.Source == front && entry.Type == CombatEventType.Blocked));
            rear.rb.position = new Vector2(1.6f, 0f);
            Step(45);
            Assert.IsFalse(events.Exists(entry => entry.Source == rear && entry.Type == CombatEventType.MoveStarted));
        }
    }
}
