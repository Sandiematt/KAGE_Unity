using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Exercise the courier and lieutenant through real phase slots and the shared profiled AI.</summary>
    public class HisameShidenMoveSetTests
    {
        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        (FightLoop loop, Fighter kage, Fighter boss) Fight(string id, float distance, IInputSource input)
        {
            _root = new GameObject(id + "MoveSet");
            var b = new FightBuilder(_root.transform, 5150, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var boss = b.Spawn(CharacterCatalog.Get(id), 1, input);
            b.Build().Begin();
            kage.ResetForRound(-distance / 2, 1f);
            boss.ResetForRound(distance / 2, -1f);
            kage.BeginFight();
            boss.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, boss);
        }

        [TestCase(Hisame.Id, HisameAbilities.RainLiftId, 0, 1.1f, 6, HitLevel.Mid)]
        [TestCase(Hisame.Id, HisameAbilities.ThunderFoldId, 1, 1.1f, 10, HitLevel.Overhead)]
        [TestCase(Shiden.Id, ShidenAbilities.GateSplitterId, 0, 1.6f, 9, HitLevel.Overhead)]
        [TestCase(Shiden.Id, ShidenAbilities.ForkedBoltId, 1, 1.7f, 11, HitLevel.Low)]
        public void Phase_slot_warns_connects_and_recovers(string id, string ability, int phase, float distance, int damage, HitLevel finish)
        {
            var (loop, kage, boss) = Fight(id, distance, new ScriptedInput());
            var a = AbilityCatalog.Get(ability);
            Assert.NotNull(a);
            Assert.Greater(a.cooldownFrames, 0);
            Assert.Greater(a.chance, 0f);
            Assert.That(distance, Is.InRange(a.range.x, a.range.y));
            var m = a.move;
            Assert.AreEqual(ability, m.id);
            Assert.AreEqual(damage, m.hits.Sum(w => w.dmg));
            Assert.AreEqual(finish, m.hits.Last().level);
            Assert.GreaterOrEqual(m.total - m.hits.Last().to - 1, 20);
            int previous = -1;
            foreach (var w in m.hits)
            {
                Assert.That(w.from, Is.GreaterThanOrEqualTo(16));
                Assert.That(w.to - w.from, Is.InRange(3, 7));
                Assert.IsTrue(m.cues.Any(c => c.frame > previous && c.frame <= w.from - 7 && EffectCues.IsRegistered(c.cue)));
                previous = w.to;
            }

            int slot = boss.Character.abilities.IndexOf(ability) + 1;
            Assert.Greater(slot, 0);
            Assert.AreEqual(phase == 0, boss.AbilityReady(slot));
            if (phase == 1) boss.Phases.JumpTo(1);
            Assert.IsTrue(boss.AbilityReady(slot));
            boss.input = new ScriptedInput().Add(1, ability: slot);
            loop.StepHeadless();
            loop.StepHeadless();
            Assert.AreEqual(ability, boss.move?.id);
            float health = kage.health;
            var contacts = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 130; i++)
            {
                loop.StepHeadless();
                if (kage.health < health) contacts.Add(boss.moveFrame);
                health = kage.health;
            }
            Assert.AreEqual(m.hits.Count, contacts.Count, "contact frames: " + string.Join(", ", contacts));
            Assert.IsFalse(boss.IsAttacking);
            Assert.IsFalse(boss.AbilityReady(slot), "still cooling down");
        }

        [TestCase(Hisame.Id, 0, HisameAbilities.RainLiftId)]
        [TestCase(Hisame.Id, 1, HisameAbilities.ThunderFoldId)]
        [TestCase(Shiden.Id, 0, ShidenAbilities.GateSplitterId)]
        [TestCase(Shiden.Id, 1, ShidenAbilities.ForkedBoltId)]
        public void Profile_plays_the_move_in_its_opening_phase(string id, int phase, string ability)
        {
            var (loop, kage, boss) = Fight(id, 1.2f, new AIInputSource { level = 0.8f });
            if (phase == 1)
            {
                boss.health = boss.maxHealth * 0.4f;
                boss.Phases.JumpTo(1);
            }
            for (int f = 0; f < 60 * 120; f++)
            {
                loop.StepHeadless();
                kage.health = kage.maxHealth;
                if (boss.IsAttacking && boss.move?.id == ability)
                {
                    Assert.AreEqual(phase, boss.Phases.Index);
                    return;
                }
            }
            Assert.Fail(id + " never started " + ability);
        }

        [TestCase(1, true)]
        [TestCase(-1, false)]
        public void Brace_only_reads_an_incoming_dash(int direction, bool rushing)
        {
            var (loop, kage, boss) = Fight(Shiden.Id, 3f, new ScriptedInput());
            kage.input = new ScriptedInput().Add(1, direction, dash: true);
            for (int i = 0; i < 3; i++) loop.StepHeadless();
            Assert.AreEqual(FState.Dash, kage.state);
            Assert.AreEqual(rushing, ShidenAbilities.Rushing(boss, kage));
        }

        [Test]
        public void Inazuma_fans_reach_the_outer_edge_before_the_delayed_slash()
        {
            var (loop, kage, boss) = Fight(Hisame.Id, 2.2f, new ScriptedInput());
            Assert.AreEqual(2.2f, AbilityCatalog.Get(HisameAbilities.InazumaStepId).range.y);
            boss.Phases.JumpTo(1);
            int slot = boss.Character.abilities.IndexOf(HisameAbilities.InazumaStepId) + 1;
            boss.input = new ScriptedInput().Add(1, ability: slot);
            for (int i = 0; i < 60 && kage.health == kage.maxHealth; i++) loop.StepHeadless();
            Assert.Less(kage.health, kage.maxHealth);
            Assert.AreEqual(HisameAbilities.InazumaStepId, boss.move?.id);
            Assert.Less(boss.moveFrame, 47, "the fans hit before the mark detonated");
        }
    }
}
