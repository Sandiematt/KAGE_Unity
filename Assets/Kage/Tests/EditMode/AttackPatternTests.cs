using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class AttackPatternTests
    {
        GameObject root;
        SimulationMode2D simulation;
        FightLoop loop;
        Fighter hero, foe;
        AIInputSource ai;
        ScriptedInput keys;
        readonly List<CombatEvent> events = new();

        [SetUp]
        public void SetUp() => simulation = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = simulation;
            Tuning.ClearOverrides();
        }

        void Fight(string weapon = "kagetsu", float distance = 0.68f, bool rage = false)
        {
            if (root != null) Object.DestroyImmediate(root);
            events.Clear();
            root = new GameObject("Pattern fight");
            var builder = new FightBuilder(root.transform, 327, manualClock: true);
            builder.AddGround();
            keys = new ScriptedInput();
            ai = new AIInputSource { passive = true };
            var enemy = CharacterCatalog.Get("order_footman").Clone();
            enemy.weaponId = weapon;
            enemy.attackRate = 1f;
            if (rage) enemy.flags |= CharacterFlags.CanRageArt;
            hero = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, keys);
            foe = builder.Spawn(enemy, 1, ai);
            var context = builder.Build();
            context.Events.Published += events.Add;
            context.Begin();
            loop = builder.Loop;
            hero.ResetForRound(-distance, 1f);
            foe.ResetForRound(0f, -1f);
            hero.BeginFight();
            foe.BeginFight();
            Step();
            ai.passive = false;
        }

        void Step(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                int limit = 300;
                while (!loop.StepHeadless()) Assert.Greater(--limit, 0);
            }
        }

        [Test]
        public void Hammer_foes_have_the_hammer_buttons_without_player_perks()
        {
            Fight("iwakudaki");
            Assert.That(foe.moves, Is.TypeOf<HammerMoves>());
            Assert.That(foe.Style, Is.Null);
        }

        [TestCase(Btn.P, -1, -1, HitLevel.Low, false)]
        [TestCase(Btn.P, 0, 1, HitLevel.Overhead, false)]
        [TestCase(Btn.S, 0, 1, HitLevel.Mid, true)]
        public void Fists_have_three_grounded_techniques(Btn button, int direction, int vertical, HitLevel level, bool launch)
        {
            Fight("fists");
            var move = foe.moves.Select(button, direction, vertical, false, foe);
            Assert.That(move.id, Does.StartWith("fists."));
            Assert.That(move.hits[0].level, Is.EqualTo(level));
            Assert.That(move.hits[0].launch, Is.EqualTo(launch));
            if (level == HitLevel.Overhead) Assert.GreaterOrEqual(move.hits[0].from, 14);
            foe.StartMove(move);
            Step(move.total);
            Assert.That(events.Exists(entry => entry.Source == foe && entry.Type == CombatEventType.Hit), Is.True);
        }

        [Test]
        public void A_guard_break_overrides_zero_aggression()
        {
            Fight();
            ai.SetProfile(new AiProfile());
            hero.AddPosture(hero.PostureMax, foe);
            Step(4);
            Assert.IsTrue(foe.IsAttacking);
        }

        [Test]
        public void A_ready_foe_spends_full_rage()
        {
            Fight(rage: true);
            foe.meter = 100f;
            Assert.IsTrue(foe.RageArtReady);
            Step(3);
            Assert.AreEqual(FState.Ultimate, foe.state);
        }

        [Test]
        public void A_held_stance_drops_when_own_posture_is_failing()
        {
            Tuning.Override(new AiTuning { holdGuardChance = 1f, strafeChance = 0f, spacingChance = 0f });
            Fight();
            ai.SetProfile(new AiProfile { guardRate = 1f });
            Step(3);
            Assert.IsTrue(foe.GuardHeld);
            foe.AddPosture(foe.PostureMax * 0.95f, hero);
            Step(2);
            Assert.IsFalse(foe.GuardHeld);
        }

        int JumpPress(float distance)
        {
            Fight(distance: distance);
            ai.SetProfile(new AiProfile { jumpRate = 1f });
            for (int frame = 0; frame < 45; frame++)
            {
                Step();
                if (foe.IsAttacking && foe.move.airborne) return frame;
            }
            Assert.Fail("No jump-in");
            return -1;
        }

        [Test]
        public void The_far_jump_in_presses_later() => Assert.Less(JumpPress(1.6f), JumpPress(3.1f));

        [Test]
        public void A_guarded_jab_can_chain_without_a_clean_hit()
        {
            var tuning = new AiTuning { rateCap = 1f };
            tuning.trap.weight = tuning.high.weight = tuning.low.weight = tuning.grab.weight = 0f;
            Tuning.Override(tuning);
            Fight();
            ai.SetProfile(new AiProfile { aggression = 1f, reactMinFrames = 20, reactMaxFrames = 20 });
            keys.Add(300, buttons: "G");
            ai.passive = true;
            Step(15);
            ai.passive = false;
            for (int frame = 0; frame < 220; frame++)
            {
                Step();
                if (foe.move != ((KatanaMoves)foe.moves).cross) continue;
                var block = events.Find(entry => entry.Type == CombatEventType.Blocked);
                Assert.AreEqual("jab", block.MoveId);
                Assert.GreaterOrEqual(foe.ctx.Clock.Frame - block.Frame, 10);
                Assert.AreEqual(1, ai.BlockContinuations);
                return;
            }
            Assert.Fail("No cross after a guarded jab");
        }

        [Test]
        public void Disabling_the_layer_restores_the_old_move_sets_and_table()
        {
            Tuning.Override(new AiTuning { attackPatterns = false });
            Fight("iwakudaki");
            Assert.That(foe.moves, Is.TypeOf<CleaverMoves>());
            Fight("fists");
            Assert.AreSame(((FistsMoves)foe.moves).haymaker, foe.moves.Select(Btn.S, 0, 1, false, foe));
            ai.SetProfile(new AiProfile { aggression = 1f });
            Step(120);
            Assert.IsTrue(events.Exists(entry => entry.Source == foe && entry.Type == CombatEventType.MoveStarted));
            Assert.Zero(ai.PatternsStarted);
        }

        [Test]
        public void The_frame_trap_catches_a_reply_after_blockstun()
        {
            var tuning = new AiTuning { rateCap = 1f };
            tuning.pressure.weight = tuning.high.weight = tuning.low.weight = tuning.grab.weight = 0f;
            Tuning.Override(tuning);
            Fight(distance: 0.6f);
            ai.SetProfile(new AiProfile { aggression = 1f });
            ai.passive = true;
            keys.Add(90, buttons: "G");
            Step(15);
            ai.passive = false;
            for (int tick = 0; tick < 25 && hero.state != FState.Blockstun; tick++) Step();
            Assert.AreEqual(FState.Blockstun, hero.state);
            for (int tick = 0; tick < 25 && hero.state == FState.Blockstun; tick++) Step();
            Assert.IsFalse(hero.Busy);
            hero.StartMove(((KatanaMoves)hero.moves).tameCut);
            Step(14);
            Assert.AreEqual(1, foe.CounterHitsLanded, string.Join("\n", events.ConvertAll(entry => entry.ToLine())));
        }

        [Test]
        public void Rising_anvil_answers_a_jump_without_a_style()
        {
            Fight("iwakudaki");
            ai.passive = true;
            keys.Add(1, dy: 1);
            Step(5);
            ai.passive = false;
            Step(2);
            Assert.AreEqual("anti-air", ai.LastPattern);
            Assert.AreSame(((HammerMoves)foe.moves).risingAnvil, foe.move);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Wake_pressure_waits_for_the_vulnerable_end_of_either_rise(bool front)
        {
            Fight();
            hero.StartMove(front ? hero.moves.getUpFront : hero.moves.getUp);
            int total = hero.move.total;
            Step(total + 3);
            Assert.AreEqual("wake", ai.LastPattern);
            var hit = events.Find(entry => entry.Type == CombatEventType.Hit && entry.Source == foe);
            Assert.That(hit.Frame, Is.InRange(total, total + 3));
        }

        [Test]
        public void A_cooldown_cannot_be_bypassed_by_the_old_attack_table()
        {
            var tuning = new AiTuning { rateCap = 1f };
            tuning.pressure.cooldown = 150;
            tuning.high.weight = tuning.low.weight = tuning.grab.weight = 0f;
            tuning.trap.minLevel = 0.9f;
            Tuning.Override(tuning);
            Fight();
            ai.SetProfile(new AiProfile { aggression = 1f });
            Step(90);
            Assert.AreEqual(1, ai.PatternsStarted);
            Assert.AreEqual(1, events.FindAll(entry => entry.Source == foe && entry.Type == CombatEventType.MoveStarted).Count);
        }

        [Test]
        public void A_stagger_discards_the_pending_reset()
        {
            var tuning = new AiTuning { rateCap = 1f };
            tuning.pressure.weight = tuning.high.weight = tuning.trap.weight = tuning.grab.weight = 0f;
            Tuning.Override(tuning);
            Fight();
            ai.SetProfile(new AiProfile { aggression = 1f });
            Step(5);
            Assert.AreEqual("low", ai.LastPattern);
            foe.Stagger(5);
            ai.profile.aggression = 0f;
            Step(60);
            Assert.AreEqual(1, events.FindAll(entry => entry.Source == foe && entry.Type == CombatEventType.MoveStarted).Count);
        }

        [TestCase("kagetsu")]
        [TestCase("raiko_no_tachi")]
        [TestCase("tsubame")]
        [TestCase("mizuchi")]
        [TestCase("nichirin")]
        [TestCase("yamigama")]
        [TestCase("onikiri")]
        [TestCase("iwakudaki")]
        [TestCase("fists")]
        public void One_minute_of_guard_jump_and_pressure(string weapon)
        {
            Tuning.Override(new AiTuning { rateCap = 1f });
            Fight(weapon, 0.9f);
            hero.healthFloor = foe.healthFloor = 1f;
            ai.SetProfile(new AiProfile { guardRate = 1f });
            ai.attackRate = 0f;
            var wheel = ((KatanaMoves)hero.moves).crownWheel;
            hero.StartMove(wheel);
            Step(45);
            Assert.IsTrue(events.Exists(entry => entry.MoveId == wheel.id && entry.Type == CombatEventType.Blocked && entry.Window == 1));
            ai.attackRate = 1f;
            ai.SetProfile(AiProfiles.Get("regular"));
            for (int cycle = 0; cycle < 24; cycle++)
                keys.Add(75, buttons: "G").Add(55, dy: -1, buttons: "G").Add(1, dy: 1).Add(28).Add(20, fwd: 1);
            var patterns = new HashSet<string>();
            int seen = 0, juggle = 0, longest = 0;
            for (int frame = 45; frame < 3600; frame++)
            {
                Step();
                if (ai.LastPattern != null) patterns.Add(ai.LastPattern);
                if (hero.state != FState.Launched) juggle = 0;
                while (seen < events.Count)
                {
                    var entry = events[seen++];
                    if (entry.Target == hero && entry.Type == CombatEventType.Hit && hero.state == FState.Launched)
                        longest = Mathf.Max(longest, ++juggle);
                }
            }
            string summary = $"{weapon}: {string.Join(", ", patterns)}; block links {ai.BlockContinuations}; juggle {longest}";
            Debug.Log(summary);
            Assert.GreaterOrEqual(patterns.Count, 5, summary);
            Assert.Positive(ai.BlockContinuations, summary);
            Assert.LessOrEqual(longest, Tuning.Get<FairnessTuning>().juggleCap, summary);
        }
    }
}
