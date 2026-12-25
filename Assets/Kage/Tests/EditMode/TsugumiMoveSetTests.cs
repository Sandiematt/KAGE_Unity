using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Verifies Tsugumi's new abilities (Backstep Toss, Glass Scissor), phase gating, frame/damage sanity, and AI style usage.</summary>
    public class TsugumiMoveSetTests
    {
        sealed class Input : IInputSource
        {
            public FrameInput next;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => next;
        }

        GameObject _root;
        FightLoop _loop;
        FightContext _ctx;
        Fighter _kage, _tsugumi;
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

        void Fight(float kageX, float tsugumiX, bool useAi = false, int seed = 1631)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Tsugumi moveset fight");
            _events.Clear();
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _player = new Input();
            _script = new Input();
            _ai = useAi ? new AIInputSource { level = 0.8f } : null;
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, _player);
            _tsugumi = b.Spawn(CharacterCatalog.Get(Tsugumi.Id), 1, (IInputSource)_ai ?? _script);
            _loop = b.Loop;
            _ctx = b.Build();
            _ctx.Events.Published += _events.Add;
            _ctx.Begin();
            float face = Mathf.Sign(tsugumiX - kageX);
            _kage.ResetForRound(kageX, face); _kage.BeginFight();
            _tsugumi.ResetForRound(tsugumiX, -face); _tsugumi.BeginFight();
        }

        void Run(int frames, Func<bool> done = null)
        {
            for (int i = 0; i < frames && !(done?.Invoke() ?? false); i++) _loop.StepHeadless();
        }

        void Play(string id)
        {
            _script.next.ability = AIInputSource.SlotOf(_tsugumi, id);
            Assert.Greater(_script.next.ability, 0, id);
            Run(1);
            _script.next = default;
            Assert.IsTrue(Started(id), id);
        }

        bool Started(string id) =>
            _events.Any(e => e.Source == _tsugumi && e.MoveId == id && e.Type == CombatEventType.MoveStarted);

        [Test]
        public void New_abilities_register_with_readable_tells_punish_windows_and_phase_gating()
        {
            var d = CharacterCatalog.Get(Tsugumi.Id);
            var boss = BossCatalog.Get(d.bossId);

            var backstep = AbilityCatalog.Get(TsugumiAbilities.BackstepTossId);
            var scissor = AbilityCatalog.Get(TsugumiAbilities.GlassScissorId);
            Assert.IsNotNull(backstep?.move);
            Assert.IsNotNull(scissor?.move);

            // Phase gating: Backstep Toss only in Delivery, Glass Scissor only in Return to Sender (since SAN-214 she does not step away there).
            CollectionAssert.Contains(boss.phases[0].abilities, TsugumiAbilities.BackstepTossId);
            CollectionAssert.DoesNotContain(boss.phases[1].abilities, TsugumiAbilities.BackstepTossId);
            CollectionAssert.DoesNotContain(boss.phases[0].abilities, TsugumiAbilities.GlassScissorId);
            CollectionAssert.Contains(boss.phases[1].abilities, TsugumiAbilities.GlassScissorId);

            // Frame and damage sanity: readable wind-up (>= 14f) and punish recovery (>= 20f).
            Assert.GreaterOrEqual(backstep.move.projectileFrame, 14, "Backstep Toss has a readable wind-up");
            Assert.GreaterOrEqual(backstep.move.total - backstep.move.projectileFrame, 20, "Backstep Toss has a recovery window");
            Assert.IsNotNull(backstep.move.projectile);
            Assert.AreEqual(HitLevel.Mid, backstep.move.projectile.hit.level);

            Assert.AreEqual(2, scissor.move.hits.Count);
            Assert.GreaterOrEqual(scissor.move.hits[0].from, 14, "Glass Scissor has a readable wind-up");
            Assert.GreaterOrEqual(scissor.move.total - scissor.move.hits[1].to, 20, "Glass Scissor has a punish window");
            Assert.IsTrue(scissor.move.hits[1].heavy && scissor.move.hits[1].knockdown);
            Assert.That(scissor.move.hits[0].dmg + scissor.move.hits[1].dmg, Is.InRange(10, 20));
        }

        [Test]
        public void Backstep_Toss_slides_back_and_throws_a_blockable_mid_kunai()
        {
            Fight(-0.7f, 0.7f);
            float startX = _tsugumi.Pos.x;
            Play(TsugumiAbilities.BackstepTossId);
            Run(75);

            Assert.Greater(_tsugumi.Pos.x, startX + 0.6f, "Tsugumi retreats during Backstep Toss");
            Assert.IsTrue(_events.Any(e => e.Source == _tsugumi && e.Target == _kage
                && e.MoveId == "tsugumi.backstepToss.kunai" && e.Type == CombatEventType.Hit));

            // Standing guard blocks the Mid kunai cleanly.
            Fight(-0.7f, 0.7f);
            _player.next.guard = true;
            Play(TsugumiAbilities.BackstepTossId);
            Run(75);
            Assert.IsTrue(_events.Any(e => e.Source == _tsugumi && e.Target == _kage
                && e.MoveId == "tsugumi.backstepToss.kunai" && e.Type == CombatEventType.Blocked));
        }

        [Test]
        public void Glass_Scissor_connects_both_hits_knocks_down_and_is_blockable()
        {
            Fight(-0.75f, 0.75f);
            _tsugumi.SetEnabledAbilities(new[] { TsugumiAbilities.GlassScissorId });
            Play(TsugumiAbilities.GlassScissorId);
            Run(75);
            var hits = _events.Where(e => e.Source == _tsugumi && e.Target == _kage
                && e.MoveId == TsugumiAbilities.GlassScissorId && e.Type == CombatEventType.Hit).ToArray();
            Assert.AreEqual(2, hits.Length, "both scissor hits connect");

            // Standing guard blocks both hits.
            Fight(-0.75f, 0.75f);
            _tsugumi.SetEnabledAbilities(new[] { TsugumiAbilities.GlassScissorId });
            _player.next.guard = true;
            Play(TsugumiAbilities.GlassScissorId);
            Run(75);
            var blocks = _events.Where(e => e.Source == _tsugumi && e.Target == _kage
                && e.MoveId == TsugumiAbilities.GlassScissorId && e.Type == CombatEventType.Blocked).ToArray();
            Assert.AreEqual(2, blocks.Length, "standing guard blocks both hits");
        }

        [Test]
        public void Style_plays_Backstep_Toss_under_posture_pressure()
        {
            // about every second time she decides, since SAN-214: the first of a few fights in which she does
            for (int seed = 1631; seed < 1639; seed++)
            {
                Fight(-0.6f, 0.6f, useAi: true, seed: seed);
                _tsugumi.AddPosture(_tsugumi.PostureMax * 0.6f, _kage);
                Run(180, () => Started(TsugumiAbilities.BackstepTossId));
                if (Started(TsugumiAbilities.BackstepTossId)) break;
            }
            Assert.IsTrue(Started(TsugumiAbilities.BackstepTossId), "Tsugumi uses Backstep Toss when her posture is pressured");
        }

        [Test]
        public void Style_plays_Glass_Scissor_and_Return_to_Sender_in_Phase_2()
        {
            // Close-mid range in Phase 2 -> Glass Scissor
            Fight(-0.75f, 0.75f, useAi: true);
            _tsugumi.health = _tsugumi.maxHealth * 0.45f;
            Run(90, () => _tsugumi.Phases.Index == 1 && !_tsugumi.Busy);
            _kage.ResetForRound(-0.75f, 1f); _kage.BeginFight();
            _tsugumi.ResetForRound(0.75f, -1f); _tsugumi.BeginFight();
            _tsugumi.health = _tsugumi.maxHealth * 0.45f;
            // the change and the lunge behind it take 187 of her frames before she may choose anything (SAN-214)
            Run(480, () => Started(TsugumiAbilities.GlassScissorId));
            Assert.IsTrue(Started(TsugumiAbilities.GlassScissorId), "Tsugumi uses Glass Scissor in Phase 2");

            // Throwing distance in Phase 2 (with Fan cooling down) -> Return to Sender (lunge) is no longer starved
            Fight(-1.7f, 1.7f, useAi: true, seed: 1632);
            _tsugumi.health = _tsugumi.maxHealth * 0.45f;
            Run(90, () => _tsugumi.Phases.Index == 1 && !_tsugumi.Busy);
            _kage.ResetForRound(-1.7f, 1f); _kage.BeginFight();
            _tsugumi.ResetForRound(1.7f, -1f); _tsugumi.BeginFight();
            _tsugumi.health = _tsugumi.maxHealth * 0.45f;
            _events.Clear();
            Run(360, () => Started("tsugumi.lunge"));
            Assert.IsTrue(Started("tsugumi.lunge"), "Tsugumi uses Return to Sender at throwing distance in Phase 2");
        }
    }
}
