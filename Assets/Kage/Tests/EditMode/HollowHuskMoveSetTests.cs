using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// HollowHusk's signature ability (<see cref="HollowHusk.SlamId"/>) and HollowTutorial gentleness:
    /// registration, frame/damage/tell/punish-window checks, hit reach, and AI usage in headless fights.
    /// </summary>
    public class HollowHuskMoveSetTests
    {
        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        [Test]
        public void HollowHusk_slam_registers_with_armour_tell_and_punish_window()
        {
            var d = CharacterCatalog.Get(HollowHusk.Id);
            Assert.IsNotNull(d);
            CollectionAssert.Contains(d.abilities, HollowHusk.SlamId);

            var ab = AbilityCatalog.Get(HollowHusk.SlamId);
            Assert.IsNotNull(ab);
            Assert.IsNotNull(ab.move);
            Assert.AreEqual("husk.slam", ab.move.id);
            Assert.AreEqual(1, ab.move.hits.Count);
            var w = ab.move.hits[0];
            Assert.AreEqual(HitLevel.Overhead, w.level);
            Assert.AreEqual(11, w.dmg);
            Assert.IsTrue(w.heavy && w.knockdown && w.otg);
            Assert.GreaterOrEqual(w.from, 24, "clear overhead wind-up tell");
            Assert.GreaterOrEqual(ab.move.total - w.to, 24, "wide punish window when dodged");
            Assert.GreaterOrEqual(ab.move.armorTo, w.from, "armoured wind-up");
            Assert.IsTrue(ab.move.fx.Any(f => f.kind == FxKind.Glint && f.from < w.from), "glint tell during wind-up");
        }

        [Test]
        public void HollowHusk_slam_connects_at_close_range()
        {
            _root = new GameObject("HuskSlamReach");
            var b = new FightBuilder(_root.transform, 401, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput().Add(90));
            var husk = b.Spawn(CharacterCatalog.Get(HollowHusk.Id), 1, new ScriptedInput().Add(2, ability: 1).Add(80));
            var ctx = b.Build();
            var log = new CombatEventLog(ctx.Events);
            ctx.Begin();
            kage.ResetForRound(-0.6f, 1f); kage.BeginFight();
            husk.ResetForRound(0.6f, -1f); husk.BeginFight();

            for (int i = 0; i < 85; i++) b.Loop.StepHeadless();
            bool started = log.All.Any(e => e.Type == CombatEventType.MoveStarted && e.Source == husk && e.MoveId == "husk.slam");
            bool hit = log.All.Any(e => e.Type == CombatEventType.Hit && e.Source == husk && e.Target == kage);
            log.Dispose();
            Assert.IsTrue(started);
            Assert.IsTrue(hit, "Hollow Slam connects at 1.2 m");
        }

        [Test]
        public void HollowHusk_AI_plays_hollow_slam_in_a_fight()
        {
            int uses = 0;
            foreach (int seed in new[] { 402, 403, 404 })
            {
                if (_root != null) Object.DestroyImmediate(_root);
                _root = new GameObject("HuskSlamAi");
                var b = new FightBuilder(_root.transform, seed, manualClock: true);
                b.AddGround();
                var kageIn = new ScriptedInput();
                for (int i = 0; i < 40; i++) kageIn.Add(20, fwd: 1).Add(25, buttons: "G").Add(15);
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
                var husk = b.Spawn(CharacterCatalog.Get(HollowHusk.Id), 1, new AIInputSource { level = 0.6f, chapter = "act2" });
                var ctx = b.Build();
                var log = new CombatEventLog(ctx.Events);
                ctx.Begin();
                kage.ResetForRound(-0.6f, 1f); kage.BeginFight();
                husk.ResetForRound(0.6f, -1f); husk.BeginFight();

                for (int i = 0; i < 900; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    husk.health = husk.maxHealth;
                }
                uses += log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.Source == husk && e.MoveId == "husk.slam");
                log.Dispose();
            }
            Assert.Greater(uses, 0, "HollowHusk AI played husk.slam during the fight");
        }

        [Test]
        public void HollowTutorial_stays_gentle_with_no_abilities()
        {
            var d = CharacterCatalog.Get(HollowTutorial.Id);
            Assert.IsNotNull(d);
            Assert.IsEmpty(d.abilities, "the tutorial Hollow stays simple and gentle");
            Assert.Less(d.moveRate, 0.9f);
            Assert.Less(d.attackRate, 0.5f);
        }
    }
}
