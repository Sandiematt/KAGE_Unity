using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Verifies Sayo's new abilities (Mist Sweep, Quiet Pierce), Half Fang reach fix, idempotent registration, and AI style usage.</summary>
    public class SayoMoveSetTests
    {
        GameObject _root;
        SimulationMode2D _previous;
        Fighter _kage, _sayo;
        FightLoop _loop;
        readonly List<CombatEvent> _events = new();

        [SetUp]
        public void SetUp() => _previous = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (_root != null) Object.DestroyImmediate(_root);
            Physics2D.simulationMode = _previous;
            GameFeel.ManualClock = null;
            _events.Clear();
        }

        void Duel(IInputSource player, IInputSource foe, float separation = 1.0f, int seed = 1641)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Sayo moveset duel");
            _events.Clear();
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player);
            _sayo = b.Spawn(CharacterCatalog.Get(Sayo.Id), 1, foe);
            var ctx = b.Build();
            ctx.Events.Published += _events.Add;
            ctx.Begin();
            _kage.ResetForRound(-separation / 2f, 1f); _kage.BeginFight();
            _sayo.ResetForRound(separation / 2f, -1f); _sayo.BeginFight();
            _loop = b.Loop;
            if (foe is AIInputSource ai)
            {
                ai.passive = true;
                _loop.StepHeadless();
                ai.passive = false;
            }
        }

        void Run(int frames, Func<bool> done = null)
        {
            for (int i = 0; i < frames && !(done?.Invoke() ?? false); i++) _loop.StepHeadless();
        }

        bool Started(string id) =>
            _events.Any(e => e.Source == _sayo && e.MoveId == id && e.Type == CombatEventType.MoveStarted);

        [Test]
        public void New_abilities_register_idempotently_with_phase_gating_and_frame_sanity()
        {
            var before = AbilityCatalog.Get(SayoAbilities.MistSweep)?.move;
            SayoAbilities.Register();
            var after = AbilityCatalog.Get(SayoAbilities.MistSweep)?.move;
            Assert.IsNotNull(before);
            Assert.AreSame(before, after, "SayoAbilities.Register is idempotent");

            var d = CharacterCatalog.Get(Sayo.Id);
            var boss = BossCatalog.Get(d.bossId);

            CollectionAssert.Contains(boss.phases[0].abilities, SayoAbilities.MistSweep);
            CollectionAssert.DoesNotContain(boss.phases[1].abilities, SayoAbilities.MistSweep, "Second Hand has a low blow of its own (SAN-214)");
            CollectionAssert.DoesNotContain(boss.phases[0].abilities, SayoAbilities.QuietPierce);
            CollectionAssert.Contains(boss.phases[1].abilities, SayoAbilities.QuietPierce);

            var sweep = AbilityCatalog.Get(SayoAbilities.MistSweep).move;
            var pierce = AbilityCatalog.Get(SayoAbilities.QuietPierce).move;
            Assert.GreaterOrEqual(sweep.hits[0].from, 14, "Mist Sweep has a readable wind-up");
            Assert.GreaterOrEqual(sweep.total - sweep.hits[0].to, 20, "Mist Sweep has a punish window");
            Assert.AreEqual(HitLevel.Low, sweep.hits[0].level);
            Assert.IsTrue(sweep.hits[0].knockdown);

            Assert.GreaterOrEqual(pierce.hits[0].from, 14, "Quiet Pierce has a readable wind-up");
            Assert.GreaterOrEqual(pierce.total - pierce.hits[0].to, 20, "Quiet Pierce has a punish window");
            Assert.IsTrue(pierce.hits[0].heavy);
            Assert.Greater(pierce.hits[0].postureMul, 1.5f);
        }

        [Test]
        public void Mist_Sweep_hits_standing_guard_and_is_blocked_by_low_guard()
        {
            // Standing guard gets swept.
            Duel(new ScriptedInput().Add(80, buttons: "G"), new ScriptedInput().Add(1, ability: 0), separation: 1.4f);
            ((ScriptedInput)_sayo.input).Add(1, ability: AIInputSource.SlotOf(_sayo, SayoAbilities.MistSweep));
            Run(60);
            Assert.IsTrue(_events.Any(e => e.Source == _sayo && e.Target == _kage
                && e.MoveId == SayoAbilities.MistSweep && e.Type == CombatEventType.Hit), "standing guard does not block low sweep");

            // Low guard blocks Mist Sweep cleanly.
            Duel(new ScriptedInput().Add(80, dy: -1, buttons: "G"), new ScriptedInput(), separation: 1.4f);
            ((ScriptedInput)_sayo.input).Add(1, ability: AIInputSource.SlotOf(_sayo, SayoAbilities.MistSweep));
            Run(60);
            Assert.IsTrue(_events.Any(e => e.Source == _sayo && e.Target == _kage
                && e.MoveId == SayoAbilities.MistSweep && e.Type == CombatEventType.Blocked), "low guard blocks Mist Sweep");
        }

        [Test]
        public void Quiet_Pierce_closes_mid_range_and_deals_heavy_guard_pressure()
        {
            Duel(new ScriptedInput().Add(400, buttons: "G"), new ScriptedInput(), separation: 2.2f);
            _sayo.health = _sayo.maxHealth * 0.45f;
            _sayo.Phases.Tick();
            Assert.AreEqual(1, _sayo.Phases.Index);
            // the draw that opens Second Hand comes first (PhaseDef.enterMove, SAN-214)
            Run(200, () => _sayo.move == SayoAbilities.SecondHandMove);
            Run(200, () => !_sayo.Busy);
            Assert.IsFalse(_sayo.Busy);

            ((ScriptedInput)_sayo.input).Add(1, ability: AIInputSource.SlotOf(_sayo, SayoAbilities.QuietPierce));
            Run(70);
            Assert.IsTrue(_events.Any(e => e.Source == _sayo && e.Target == _kage
                && e.MoveId == SayoAbilities.QuietPierce && e.Type == CombatEventType.Blocked), "Quiet Pierce reaches from 2.2 m");
            Assert.Greater(_kage.PostureFill, 0.25f, "Quiet Pierce applies heavy posture damage on guard");
        }

        [Test]
        public void Half_Fang_lunge_connects_from_mid_range()
        {
            Duel(new ScriptedInput(), new ScriptedInput(), separation: 1.85f);
            _loop.StepHeadless();
            ((ScriptedInput)_sayo.input).Add(1, ability: AIInputSource.SlotOf(_sayo, SayoAbilities.Fang));
            Run(110);
            Assert.IsTrue(Started(SayoAbilities.Fang), "Half Fang started");
            var hits = _events.Where(e => e.Source == _sayo && e.Target == _kage
                && e.MoveId == SayoAbilities.Fang && e.Type == CombatEventType.Hit).ToArray();
            Assert.GreaterOrEqual(hits.Length, 1, "Half Fang connects from 1.85 m");
        }

        [Test]
        public void Style_plays_Mist_Sweep_against_a_guard_outside_overhead_range()
        {
            var ai = new AIInputSource { level = 0.8f };
            Duel(new ScriptedInput().Add(200, buttons: "G"), ai, separation: 1.8f);
            Run(180, () => Started(SayoAbilities.MistSweep));
            Assert.IsTrue(Started(SayoAbilities.MistSweep), "Sayo uses Mist Sweep against a guard at 1.8 m");
        }

        [Test]
        public void Style_plays_Quiet_Pierce_and_Counter_Stance_in_Second_Hand()
        {
            // Quiet Pierce at mid-range in Phase 2
            var ai = new AIInputSource { level = 0.8f };
            Duel(new ScriptedInput(), ai, separation: 2.2f);
            _sayo.health = _sayo.maxHealth * 0.45f;
            _sayo.Phases.Tick();
            // the draw that opens Second Hand comes first, and the pierce is one of several things she may do from there (SAN-214)
            Run(480, () => Started(SayoAbilities.QuietPierce));
            Assert.IsTrue(Started(SayoAbilities.QuietPierce), "Sayo uses Quiet Pierce in Phase 2");

            // Counter Stance against a mashing Kage in Phase 2. It takes four attacks, and she rolls for it on every free frame at one in twenty: a flurry finds the scabbard held
            // out about every other time. The first of a few long flurries in which it does. They go from button to button: one button, or one string over and over, is read as
            // spam and met on guard (AIInputSource.MeetOneButton).
            bool held = false;
            for (int seed = 1642; seed < 1650 && !held; seed++)
            {
                ai = new AIInputSource { level = 0.8f };
                var masher = new ScriptedInput();
                const string flurry = "PKKPSKPPKSPSKKPS";
                for (int i = 0; i < 60; i++) masher.Add(4, buttons: flurry[i % flurry.Length].ToString()).Add(8);
                Duel(masher, ai, separation: 1.5f, seed: seed);
                _sayo.health = _sayo.maxHealth * 0.45f;
                _sayo.Phases.Tick();
                ai.passive = true;
                Run(90, () => ai.Reader.Mash >= 4);
                Assert.GreaterOrEqual(ai.Reader.Mash, 4, "reader observed Kage's flurry");
                ai.passive = false;
                Run(600, () => Started(SayoAbilities.Counter));
                held = Started(SayoAbilities.Counter);
            }
            Assert.IsTrue(held, "Sayo enters Counter Stance against a flurry in Phase 2");
        }
    }
}
