using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Signature abilities for the Order elites and specialists (OrderIronclad, OrderShieldbearer, OrderChainthrower)
    /// and FootmanBoss range sanity: registration, frame/damage/tell/punish-window checks, hit reach, and AI usage
    /// in headless fights.
    /// </summary>
    public class OrderEliteMoveSetTests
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

        sealed class Duel
        {
            public FightLoop loop;
            public Fighter kage, foe;
            public CombatEventLog log;
        }

        Duel Fight(string foeId, IInputSource kageIn, IInputSource foeIn, int seed, float kageX, float foeX)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("OrderEliteMoves");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, foeIn);
            var ctx = b.Build();
            var log = new CombatEventLog(ctx.Events);
            ctx.Begin();
            float toFoe = Mathf.Sign(foeX - kageX);
            kage.ResetForRound(kageX, toFoe); kage.BeginFight();
            foe.ResetForRound(foeX, -toFoe); foe.BeginFight();
            return new Duel { loop = b.Loop, kage = kage, foe = foe, log = log };
        }

        // ---------------------------------------------------------------- registration & frame sanity

        [TestCase(OrderIronclad.Id, OrderIronclad.SunderId, "ironclad.sunder", HitLevel.Overhead, 11, 28, 20)]
        [TestCase(OrderShieldbearer.Id, OrderShieldbearer.BashId, "shieldbearer.bash", HitLevel.Mid, 6, 18, 20)]
        [TestCase(OrderChainthrower.Id, OrderChainthrower.SnareId, "chainthrower.snare", HitLevel.Low, 8, 22, 20)]
        public void Elite_signature_ability_registers_with_tell_and_punish_window(
            string charId, string abilityId, string moveId, HitLevel expectedLevel, int expectedDmg, int minStartup, int minRecovery)
        {
            var d = CharacterCatalog.Get(charId);
            Assert.IsNotNull(d);
            CollectionAssert.Contains(d.abilities, abilityId, charId + " lists its signature ability");

            var ab = AbilityCatalog.Get(abilityId);
            Assert.IsNotNull(ab, abilityId + " is registered in AbilityCatalog");
            Assert.IsNotNull(ab.move);
            Assert.AreEqual(moveId, ab.move.id);
            Assert.Greater(ab.cooldownFrames, 0);
            Assert.Greater(ab.range.y, ab.range.x);
            Assert.Greater(ab.chance, 0f);

            Assert.AreEqual(1, ab.move.hits.Count);
            var w = ab.move.hits[0];
            Assert.AreEqual(expectedLevel, w.level);
            Assert.AreEqual(expectedDmg, w.dmg);
            Assert.GreaterOrEqual(w.from, minStartup, "readable wind-up tell");
            Assert.GreaterOrEqual(ab.move.total - w.to, minRecovery, "fair punish window on whiff/block");
            Assert.IsTrue(ab.move.fx.Any(f => f.kind == FxKind.Glint && f.from < w.from), "glint tell during wind-up");
        }

        [Test]
        public void Sunder_has_armour_bash_has_only_the_shield_and_snare_cast_pulls_inward()
        {
            var sunder = AbilityCatalog.Get(OrderIronclad.SunderId).move;
            Assert.GreaterOrEqual(sunder.armorTo, sunder.hits[0].from, "Sunder holds armour into the chop");
            Assert.Greater(sunder.hits[0].postureMul, 1.5f);

            var bash = AbilityCatalog.Get(OrderShieldbearer.BashId).move;
            Assert.AreEqual(-1, bash.armorFrom, "The bash must leave his back open");
            Assert.IsTrue(CharacterCatalog.Get(OrderShieldbearer.Id).flags.HasFlag(CharacterFlags.FrontalArmour));
            Assert.Greater(bash.hits[0].kb.x, 3.5f, "Shield Bash shoves Kage back to spear spacing");

            var snare = AbilityCatalog.Get(OrderChainthrower.SnareId).move;
            Assert.IsTrue(snare.hits[0].chainWhip, "Snare Cast uses the chain whip");
            Assert.Less(snare.hits[0].kb.x, -2f, "Snare Cast drags Kage inward");
        }

        [Test]
        public void FootmanBoss_rush_range_fits_shadowStep_reach()
        {
            CharacterCatalog.Get(FootmanBoss.Id);
            var rush = AbilityCatalog.Get(FootmanBoss.RushId);
            Assert.IsNotNull(rush);
            Assert.LessOrEqual(rush.range.y, 3.1f, "captain.rush stays within shadowStep's ~3.1 m reach");
        }

        // ---------------------------------------------------------------- hit reach verification

        [TestCase(OrderIronclad.Id, "ironclad.sunder", 1.5f)]
        [TestCase(OrderShieldbearer.Id, "shieldbearer.bash", 1.0f)]
        [TestCase(OrderChainthrower.Id, "chainthrower.snare", 2.2f)]
        public void Signature_ability_connects_at_its_intended_spacing(string charId, string moveId, float spacing)
        {
            var foeIn = new ScriptedInput().Add(2, ability: 1).Add(80);
            var d = Fight(charId, new ScriptedInput().Add(90), foeIn, seed: 201, kageX: -spacing * 0.5f, foeX: spacing * 0.5f);
            for (int i = 0; i < 85; i++) d.loop.StepHeadless();

            bool started = d.log.All.Any(e => e.Type == CombatEventType.MoveStarted && e.Source == d.foe && e.MoveId == moveId);
            bool hit = d.log.All.Any(e => e.Type == CombatEventType.Hit && e.Source == d.foe && e.Target == d.kage);
            d.log.Dispose();
            Assert.IsTrue(started, charId + " started " + moveId);
            Assert.IsTrue(hit, moveId + " connected at " + spacing + " m");
        }

        // ---------------------------------------------------------------- AI usage in a fight

        [TestCase(OrderIronclad.Id, "ironclad.sunder", 1.2f)]
        [TestCase(OrderShieldbearer.Id, "shieldbearer.bash", 0.9f)]
        [TestCase(OrderChainthrower.Id, "chainthrower.snare", 2.3f)]
        public void Profiled_AI_uses_the_signature_ability_in_a_fight(string charId, string moveId, float startSpacing)
        {
            int uses = 0;
            foreach (int seed in new[] { 301, 302, 303 })
            {
                var kageIn = new ScriptedInput();
                for (int i = 0; i < 40; i++) kageIn.Add(25, fwd: 1).Add(20, buttons: "G").Add(15);
                var d = Fight(charId, kageIn, new AIInputSource { level = 0.6f }, seed, kageX: -startSpacing * 0.5f, foeX: startSpacing * 0.5f);
                for (int i = 0; i < 900; i++)
                {
                    d.loop.StepHeadless();
                    d.kage.health = d.kage.maxHealth;
                    d.foe.health = d.foe.maxHealth;
                }
                uses += d.log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.Source == d.foe && e.MoveId == moveId);
                d.log.Dispose();
            }
            Assert.Greater(uses, 0, charId + " AI played " + moveId + " during the fight");
        }
    }
}
