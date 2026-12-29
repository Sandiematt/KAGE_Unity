using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Tsugumi's answers, phase change and style through the deterministic fight loop (SAN-163).</summary>
    public class TsugumiFightTests
    {
        const string Fan = "tsugumiFan", CourierStep = "courierStep", DashCut = "tsugumi.dashCut";
        const string RisingKnife = "tsugumi.risingKnife", Lunge = "lunge", LungeMove = "tsugumi.lunge";
        const string High = "tsugumi.fan.high", Mid = "tsugumi.fan.mid", Low = "tsugumi.fan.low";

        sealed class Input : IInputSource
        {
            public FrameInput next;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => next;
        }

        GameObject _root;
        FightLoop _loop;
        FightContext _ctx;
        Fighter _kage, _courier;
        Input _player, _script;
        AIInputSource _ai;
        SimulationMode2D _savedSimulation;
        readonly List<CombatEvent> _events = new();

        [SetUp]
        public void SetUp() => _savedSimulation = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _savedSimulation;
            _events.Clear();
        }

        void Fight(float kageX, float courierX, bool useAi = false, bool useStyle = true)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Tsugumi fight");
            _events.Clear();
            var b = new FightBuilder(_root.transform, 163, manualClock: true);
            b.AddGround();
            _player = new Input();
            _script = new Input();
            _ai = useAi ? new AIInputSource { level = 0.6f } : null;
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, _player);
            _courier = b.Spawn(CharacterCatalog.Get("tsugumi"), 1, (IInputSource)_ai ?? _script);
            if (useAi && !useStyle) _ai.UseStyle(null);
            _loop = b.Loop;
            _ctx = b.Build();
            _ctx.Events.Published += _events.Add;
            _ctx.Begin();
            float face = Mathf.Sign(courierX - kageX);
            _kage.ResetForRound(kageX, face); _kage.BeginFight();
            _courier.ResetForRound(courierX, -face); _courier.BeginFight();
        }

        void Run(int frames, Func<bool> done = null)
        {
            for (int i = 0; i < frames && !(done?.Invoke() ?? false); i++) _loop.StepHeadless();
        }

        void Play(string id)
        {
            _script.next.ability = AIInputSource.SlotOf(_courier, id);
            Assert.Greater(_script.next.ability, 0, id);
            Run(1);
            _script.next = default;
            Assert.IsTrue(Started(id), id);
        }

        bool Resolved(string id, CombatEventType type) =>
            _events.Any(e => e.Source == _courier && e.Target == _kage && e.MoveId == id && e.Type == type);

        bool Started(string id) =>
            _events.Any(e => e.Source == _courier && e.MoveId == id && e.Type == CombatEventType.MoveStarted);

        [Test]
        public void Standing_guard_blocks_the_high_and_middle_kunai_and_the_low_hits_it()
        {
            Fight(-1.5f, 1.5f);
            _player.next.guard = true;
            Play(Fan);
            Run(120);

            var contacts = _events.Where(e => e.Source == _courier && e.Target == _kage
                && e.Type is CombatEventType.Blocked or CombatEventType.Hit).ToArray();
            CollectionAssert.AreEqual(new[] { High, Mid, Low }, contacts.Select(e => e.MoveId));
            CollectionAssert.AreEqual(new[] { HitLevel.High, HitLevel.Mid, HitLevel.Low }, contacts.Select(e => e.Level));
            CollectionAssert.AreEqual(new[] { CombatEventType.Blocked, CombatEventType.Blocked, CombatEventType.Hit },
                contacts.Select(e => e.Type));
        }

        [Test]
        public void Jumping_after_the_middle_kunai_clears_the_low_one()
        {
            Fight(-1.5f, 1.5f);
            _player.next.guard = true;
            Play(Fan);
            Run(90, () => Resolved(Mid, CombatEventType.Blocked));
            Assert.IsTrue(Resolved(Mid, CombatEventType.Blocked));
            _player.next = new FrameInput { dy = 1 };
            Run(18, () => !_kage.Grounded);
            Assert.IsFalse(_kage.Grounded);
            Run(25, () => _ctx.Projectiles.Any(p => p.Def.id == Low));
            Assert.IsTrue(_ctx.Projectiles.Any(p => p.Def.id == Low));
            Run(120);

            Assert.IsFalse(Resolved(Low, CombatEventType.Hit));
            Assert.AreEqual(_kage.maxHealth, _kage.health);
        }

        /// <summary>
        /// A dash forward into the first knife perfect-dodges it and carries Kage through the fan while her world is slowed: he cuts her
        /// out of it before the middle knife leaves her hand. A dodge is spent on one hit (ADR-0004), so standing in front of her
        /// afterwards would still take the middle and low knives point-blank.
        /// </summary>
        [Test]
        public void A_well_timed_forward_dash_perfect_dodges_the_fan()
        {
            Fight(-1.15f, 1.15f);
            Play(Fan);
            bool HighIsNear() => _ctx.Projectiles.Any(p => p.Def.id == High && p.Position.x - _kage.Pos.x < 0.9f);
            Run(65, HighIsNear);
            Assert.IsTrue(HighIsNear(), "the first knife is about to reach Kage");
            _player.next = new FrameInput { dx = 1, dash = true };
            Run(1);
            _player.next.dash = false;
            Run(20, () => Resolved(High, CombatEventType.PerfectDodged));
            Assert.IsTrue(Resolved(High, CombatEventType.PerfectDodged));
            Assert.Less(_ctx.Clock.ScaleFor(_courier), 1f);

            // through the fan: Forward + Weapon (Shadow Step) out of the dash while she is slowed
            var thrown = new HashSet<string>();
            void Watch(int frames, Func<bool> done = null)
            {
                for (int i = 0; i < frames && !(done?.Invoke() ?? false); i++)
                {
                    _loop.StepHeadless();
                    foreach (var p in _ctx.Projectiles) thrown.Add(p.Def.id);
                }
            }
            _player.next = new FrameInput { dx = 1, s = true };
            Watch(1);
            _player.next = default;
            Watch(40, () => _events.Any(e => e.Source == _kage && e.Target == _courier && e.Type == CombatEventType.Hit));
            Assert.IsTrue(_events.Any(e => e.Source == _kage && e.Target == _courier && e.Type == CombatEventType.Hit), "Kage cuts her out of the fan");
            Watch(150);
            CollectionAssert.DoesNotContain(thrown, Mid, "the middle knife never leaves her hand");
            CollectionAssert.DoesNotContain(thrown, Low, "nor the low one");
            Assert.AreEqual(_kage.maxHealth, _kage.health);
        }

        [Test]
        public void Courier_Step_catches_a_retreating_Kage_and_crosses_him()
        {
            Fight(-1.2f, 1.2f);
            _player.next.dx = -1;
            Run(12);
            float before = _kage.Pos.x;
            Play(CourierStep);
            _player.next.dash = true;
            Run(1);
            Assert.AreEqual(FState.Dash, _kage.state);
            _player.next.dash = false;
            Run(80, () => _courier.Pos.x < _kage.Pos.x);

            Assert.Less(_kage.Pos.x, before - 0.2f);
            Assert.IsTrue(Resolved(CourierStep, CombatEventType.Hit));
            Assert.Less(_courier.Pos.x, _kage.Pos.x);
        }

        [Test]
        public void The_dash_cut_can_be_parried()
        {
            Fight(-0.95f, 0.95f);
            Play(DashCut);
            Run(38, () => _courier.moveFrame >= 19);
            _player.next.guard = true;
            Run(45);
            Assert.IsTrue(Resolved(DashCut, CombatEventType.Parried));
            Assert.AreEqual(_kage.maxHealth, _kage.health);
        }

        [Test]
        public void At_half_health_Return_to_Sender_opens_with_the_lunge_and_berserk_cooldowns()
        {
            Fight(-1.5f, 1.5f);
            Assert.IsFalse(_courier.AbilityReady(AIInputSource.SlotOf(_courier, Lunge)));
            _courier.health = _courier.maxHealth * 0.501f;
            Run(2);
            Assert.AreEqual(0, _courier.Phases.Index);
            _courier.health = _courier.maxHealth * 0.5f;
            Run(2);
            Assert.AreEqual(1, _courier.Phases.Index);
            Assert.IsTrue(_events.Any(e => e.Type == CombatEventType.BossPhaseChanged
                && e.Target == _courier && e.Index == 1 && e.Name == "Return to Sender"));
            Assert.IsTrue(_courier.AbilityReady(AIInputSource.SlotOf(_courier, Lunge)));
            Assert.IsTrue(Started(TsugumiAbilities.Unsealed.id), "the phase opens with the change on the next fighter frame (SAN-214)");
            Run(200, () => Started(LungeMove));
            Assert.IsTrue(Started(LungeMove), "and goes straight on into the lunge");
            // berserk's 0.7 on top of her rung's Phase 2 cooldowns (ActTwoSubBossLadder.Tsugumi)
            float mul = PhaseController.BerserkCooldownMul * ActTwoSubBossLadder.Tsugumi.cooldown2;
            Assert.AreEqual(mul, _courier.AbilityCooldownMul, 1e-6);
            Run(100, () => !_courier.Busy);
            // the fan is Delivery's alone now: Glass Scissor is measured in its place
            const string scissor = TsugumiAbilities.GlassScissorId;
            Play(scissor);
            int elapsed = _ctx.Clock.Frame - _events.Last(e => e.Type == CombatEventType.MoveStarted && e.MoveId == scissor).Frame;
            Assert.AreEqual(Mathf.RoundToInt(AbilityCatalog.Get(scissor).cooldownFrames * mul), _courier.AbilityCooldownLeft(scissor) + elapsed,
                "Glass Scissor's cooldown is cut by berserk and the rung");
        }

        [Test]
        public void Original_reader_She_answers_a_jump_as_soon_as_she_sees_it()
        {
            BossDifficultyTests.UseOriginalReader();
            Fight(-0.6f, 0.6f, useAi: true);
            _player.next.dy = 1;
            _ai.passive = true;     // or she might decide on something else before he has left the ground
            Run(1);
            _ai.passive = false;
            Run(3);
            Assert.IsFalse(_kage.Grounded);
            Assert.IsTrue(Started(RisingKnife));
            Run(40);
            Assert.IsTrue(_events.Any(e => e.Type == CombatEventType.Hit && e.MoveId == RisingKnife && e.Crit));
        }

        /// <summary>The same as the Sender, from further off too: the knee that follows him up.</summary>
        [TestCase(.7f)]
        [TestCase(1.05f)]
        public void As_the_Sender_she_answers_a_jump_with_the_homing_knee(float half)
        {
            BossDifficultyTests.UseOriginalReader();
            Fight(-half, half, useAi: true);
            _ai.passive = true;
            _courier.health = _courier.maxHealth * .5f;
            Run(400, () => Started("tsugumi.unsealed") && !_courier.Busy);      // she opens the phase with it, a frame after it has begun
            Assert.AreEqual(1, _courier.Phases.Index);
            _kage.ResetForRound(-half, 1f); _kage.BeginFight();
            _courier.Warp(new Vector2(half, _courier.Pos.y), _kage.Pos.x);
            _player.next.dy = 1;
            Run(2);
            _player.next = default;
            _ai.passive = false;
            var seen = new List<string>();
            Run(30, () =>
            {
                seen.Add($"Kage {_kage.state} {_kage.Pos.y:0.0} m up, {Mathf.Abs(_kage.Pos.x - _courier.Pos.x):0.0} m off; she {_courier.state} {_ai.Doing}, in stance {_courier.Phases.InStance}, ready {_courier.AbilityReady(AIInputSource.SlotOf(_courier, RisingKnife))}");
                return Started("tsugumi.risingKnife.sender");
            });
            Assert.IsTrue(Started("tsugumi.risingKnife.sender"), string.Join("\n", seen));
        }

        [Test]
        public void She_answers_a_dash_on_sight()
        {
            Fight(-1.75f, 1.75f, useAi: true);
            _courier.SetEnabledAbilities(new[] { DashCut });
            _player.next = new FrameInput { dx = 1, dash = true };
            Run(1);
            Assert.AreEqual(FState.Dash, _kage.state);
            _player.next.dash = false;
            Run(2);
            Assert.IsTrue(Started(DashCut));
        }

        [Test]
        public void She_opens_a_held_guard_from_below()
        {
            // she has no throw since SAN-214: a guard is opened by height, and a standing one at the feet
            Fight(-0.36f, 0.36f, useAi: true);
            _player.next.guard = true;
            bool Opened() => _events.Any(e => e.Source == _courier && e.Target == _kage && e.Type == CombatEventType.Hit && e.Level == HitLevel.Low);
            Run(480, Opened);       // she notices a guard after a fifth of a second on average, not at once
            Assert.IsTrue(Opened());
        }

        [Test]
        public void She_uses_Courier_Step_when_cornered()
        {
            Fight(6.25f, 7.58f, useAi: true);
            Run(12, () => Started(CourierStep));
            Assert.IsTrue(Started(CourierStep));
        }

        [Test]
        public void She_plays_the_full_knife_string_when_Kages_posture_is_failing()
        {
            Fight(-0.48f, 0.48f, useAi: true);
            _kage.AddPosture(_kage.PostureMax * 0.85f, _courier);
            // her own three heights in place of the twin family's fang string (SAN-214)
            var hers = (TsugumiMoves)_courier.moves;
            Run(240, () => Started(hers.waxSeal.id));
            Assert.IsTrue(Started(hers.slit.id));
            Assert.IsTrue(Started(hers.doorstep.id));
            Assert.IsTrue(Started(hers.waxSeal.id));
        }

        [Test]
        public void Original_reader_She_steps_aside_on_the_beat_then_parries_the_seen_cut()
        {
            BossDifficultyTests.UseOriginalReader();
            Fight(-0.45f, 0.45f, useAi: true);
            _ai.passive = true;     // she begins nothing before the cut
            Run(1);     // Kage is grounded from his first tick on: a cut started before it reads as a jump attack
            _ai.passive = false;
            var cut = _kage.moves.Select(Btn.S, 0, 0, false, _kage);
            _kage.StartMove(cut);
            Run(22, () => _courier.move == _courier.moves.backflip);
            Assert.AreSame(_courier.moves.backflip, _courier.move);
            Assert.That(cut.hits[0].from - _kage.moveFrame, Is.InRange(-1, ActTwoReader.DodgeLead));
            Run(70, () => !_courier.Busy);
            Assert.AreEqual(_courier.maxHealth, _courier.health);

            // Keep the read, then put Kage back within reach and send the same cut again.
            _kage.ResetForRound(-0.45f, 1f); _kage.BeginFight();
            _courier.ResetForRound(0.45f, -1f); _courier.BeginFight();
            _kage.StartMove(cut);
            Run(45, () => _courier.ParriesMade > 0);
            Assert.AreEqual(1, _courier.ParriesMade);
        }

        [Test]
        public void At_long_range_the_shared_AI_walks_in_when_no_style_rule_fires()
        {
            string[] Trace(bool style)
            {
                Fight(-6f, 6f, useAi: true, useStyle: style);
                var frames = new List<string>();
                for (int i = 0; i < 60; i++)
                {
                    Run(1);
                    frames.Add($"{_courier.Pos.x:R}, {_courier.state}, {_courier.move?.id}");
                }
                if (style) Assert.Greater(_ai.StyleDecisionsAsked, 0);
                Assert.AreEqual(0, _ai.StyleRulesFired);
                Assert.Less(_courier.Pos.x, 5.5f);
                return frames.ToArray();
            }

            CollectionAssert.AreEqual(Trace(false), Trace(true));
        }
    }
}
