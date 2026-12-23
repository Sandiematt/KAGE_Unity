using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Act I's first two sub-bosses use the same profiled AI and phase-slot path.</summary>
    public class KuroeGaranMoveSetTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        Fighter _boss, _kage;
        FightLoop _loop;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Spawn(string id, float distance, IInputSource input = null)
        {
            _root = new GameObject("KuroeGaranSlots");
            var b = new FightBuilder(_root.transform, 7071, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _boss = b.Spawn(CharacterCatalog.Get(id), 1, input ?? new ScriptedInput());
            b.Build().Begin();
            _kage.ResetForRound(-distance / 2, 1f);
            _boss.ResetForRound(distance / 2, -1f);
            _kage.BeginFight();
            _boss.BeginFight();
            _loop = b.Loop;
            _loop.StepHeadless();
        }

        void SecondPhase()
        {
            _boss.health = _boss.maxHealth * 0.45f;
            _boss.Phases.JumpTo(1);
        }

        [TestCase(Kuroe.Id, KuroeAbilities.MarginStrokeId, false, 2.1f, 22, 26, 58, 5, HitLevel.Mid)]
        [TestCase(Kuroe.Id, KuroeAbilities.InkUndertowId, true, 3.9f, 36, 63, 86, 4, HitLevel.Mid)]
        [TestCase(Kuroe.Id, KuroeAbilities.InkUndertowId, true, 1.7f, 36, 63, 86, 4, HitLevel.Mid)]
        [TestCase(Garan.Id, GaranAbilities.GateLiftId, false, 1.4f, 21, 27, 58, 7, HitLevel.Mid)]
        [TestCase(Garan.Id, GaranAbilities.IronReapId, false, 1.25f, 26, 31, 64, 8, HitLevel.Low)]
        [TestCase(Garan.Id, GaranAbilities.FallingGateId, true, 2.6f, 46, 50, 96, 11, HitLevel.Overhead)]
        public void Phase_slot_warns_hits_and_recovers(string id, string ability, bool late, float distance,
            int first, int last, int total, int damage, HitLevel level)
        {
            Spawn(id, distance);
            var slot = _boss.Character.abilities.IndexOf(ability) + 1;
            Assert.Greater(slot, 0);
            Assert.AreEqual(!late, _boss.AbilityReady(slot));
            if (late) SecondPhase();
            Assert.IsTrue(_boss.AbilityReady(slot));
            var a = AbilityCatalog.Get(ability);
            Assert.That(distance, Is.InRange(a.range.x, a.range.y));
            Assert.IsNotEmpty(a.chain);
            Assert.Greater(a.chance, 0f);
            Assert.Greater(a.cooldownFrames, total);
            var m = a.move;
            Assert.AreEqual(total, m.total);
            Assert.GreaterOrEqual(total - last, 20);
            Assert.IsTrue(m.cues.Any(c => c.frame <= first - 12 && EffectCues.IsRegistered(c.cue)));
            if (ability == KuroeAbilities.InkUndertowId)
            {
                var inner = m.extraHazards.Single();
                Assert.AreSame(KuroeAbilities.InkSparkLine, m.hazard);
                Assert.AreSame(m.hazard, inner.def);
                Assert.AreEqual(first, m.hazardFrame + m.hazard.telegraphFrames);
                Assert.AreEqual(last, inner.frame + inner.def.telegraphFrames + inner.def.strikeFrames - 1);
                Assert.Greater(m.hazardAhead, inner.ahead);
            }
            else
            {
                Assert.AreEqual(first, m.hits.Single().from);
                Assert.AreEqual(last, m.hits.Single().to);
            }
            var hit = m.hazard != null ? m.hazard.hit : m.hits.Single();
            Assert.AreEqual(damage, hit.dmg);
            Assert.AreEqual(level, hit.level);
            Assert.IsFalse(m.Armoured(last + 1));
            float health = _kage.health;
            _boss.input = new ScriptedInput().Add(1, ability: slot);
            for (int i = 0; i < 150; i++) _loop.StepHeadless();
            Assert.IsTrue(_boss.AbilitySeen(ability));
            Assert.IsFalse(_boss.AbilityReady(slot), "still cooling down");
            Assert.Less(_kage.health, health);
            Assert.IsFalse(_boss.IsAttacking);
        }

        [TestCase(Kuroe.Id, KuroeAbilities.MarginStrokeId, 0, 1.9f)]
        [TestCase(Kuroe.Id, KuroeAbilities.InkUndertowId, 1, 3.8f)]
        [TestCase(Garan.Id, GaranAbilities.GateLiftId, 0, 1.2f)]
        [TestCase(Garan.Id, GaranAbilities.IronReapId, 0, 1.2f)]
        [TestCase(Garan.Id, GaranAbilities.FallingGateId, 1, 2.6f)]
        [TestCase(Garan.Id, GaranAbilities.TempestId, 1, 1.2f)]
        public void Profile_plays_the_move_with_the_full_kit(string id, string ability, int phase, float distance)
        {
            Spawn(id, distance, new AIInputSource { level = 0.8f });
            if (phase == 1) SecondPhase();
            for (int frame = 0; frame < 5400 && !_boss.AbilitySeen(ability); frame++)
            {
                _loop.StepHeadless();
                _kage.health = _kage.maxHealth;
            }
            Assert.AreEqual(phase, _boss.Phases.Index);
            Assert.IsTrue(_boss.AbilitySeen(ability), ability);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Clinch_takes_a_held_guard_but_leaves_time_to_retreat(bool retreat)
        {
            Spawn(Garan.Id, 1.07f);
            var slot = _boss.Character.abilities.IndexOf(GaranAbilities.ClinchId) + 1;
            _boss.input = new ScriptedInput().Add(1, ability: slot);
            _kage.input = retreat
                ? new ScriptedInput().Add(6, buttons: "G").Add(45, fwd: -1)
                : new ScriptedInput().Add(60, buttons: "G");
            bool caught = false, missed = false;
            for (int i = 0; i < 60; i++)
            {
                _loop.StepHeadless();
                caught |= _kage.state == FState.Thrown;
                missed |= _boss.move?.id == "garan.clinchWhiff";
            }
            Assert.AreEqual(!retreat, caught);
            Assert.AreEqual(retreat, missed);
        }

        [Test]
        public void Clinch_rejects_a_guarding_NoGrab_target()
        {
            Spawn(Garan.Id, 0.9f);
            _kage.input = new ScriptedInput().Add(60, buttons: "G");
            for (int i = 0; i < 5; i++) _loop.StepHeadless();
            var clinch = AbilityCatalog.Get(GaranAbilities.ClinchId);
            Assert.IsTrue(_kage.IsGuarding);
            Assert.IsTrue(clinch.when(_boss, _kage));
            _kage.Flags |= CharacterFlags.NoGrab;
            Assert.IsFalse(clinch.when(_boss, _kage));
        }
    }
}
