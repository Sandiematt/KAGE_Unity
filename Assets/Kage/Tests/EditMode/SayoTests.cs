using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Checks the data and lets the guard input meet Sayo's actual blade on the fight clock.</summary>
    public class SayoTests
    {
        GameObject root;
        SimulationMode2D previous;
        Fighter kage, sayo;
        FightLoop loop;

        [SetUp]
        public void SetUp() => previous = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (root != null) Object.DestroyImmediate(root);
            Physics2D.simulationMode = previous;
            GameFeel.ManualClock = null;
        }

        void Duel(IInputSource player, IInputSource foe, float separation = 1f, int seed = 164)
        {
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("Quiet Hand");
            var b = new FightBuilder(root.transform, seed, manualClock: true);
            b.AddGround();
            kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player);
            sayo = b.Spawn(CharacterCatalog.Get(Sayo.Id), 1, foe);
            b.Build().Begin();
            kage.ResetForRound(-separation / 2f, 1); kage.BeginFight();
            sayo.ResetForRound(separation / 2f, -1); sayo.BeginFight();
            loop = b.Loop;
            // Ground contact and the player's held input are observed on the next AI poll.
            if (foe is AIInputSource ai)
            {
                ai.passive = true;
                loop.StepHeadless();
                ai.passive = false;
            }
        }

        /// <summary>
        /// A fight in which this rule of hers is the first thing she does, at the moment it fires. Since SAN-214 she takes none of them every time, and chest to chest the
        /// close-range attacks come before all of them (AIInputSource.Pressure.cs). So those are out of reach here, and the rule has twelve seeds to come up in.
        /// </summary>
        AIInputSource FirstAnswer(string rule, float separation, Func<IInputSource> player, Action ready = null)
        {
            var tuning = JsonUtility.FromJson<AiTuning>(JsonUtility.ToJson(Tuning.Get<AiTuning>()));
            tuning.insideReach = 0f;
            Tuning.Override(tuning);
            for (int seed = 164; seed < 176; seed++)
            {
                var ai = new AIInputSource();
                Duel(player(), ai, separation, seed);
                ready?.Invoke();
                for (int i = 0; i < 40 && ai.LastStyleRule != rule && !sayo.IsAttacking; i++) loop.StepHeadless();
                if (ai.LastStyleRule == rule) return ai;
            }
            Assert.Fail($"in none of twelve fights is \"{rule}\" her first answer");
            return null;
        }

        [Test]
        public void Quiet_Hand_resolves_with_the_second_rung_and_her_kodachi()
        {
            var d = CharacterCatalog.Get(Sayo.Id);
            Assert.AreEqual(425, d.jsHealth);
            Assert.AreEqual(1.1f, d.damageMul);
            Assert.AreEqual(0.08f, d.defense);
            Assert.AreEqual(80f / 0.9f, d.postureMax, 0.001f);
            Assert.AreEqual("defensive", d.aiProfile);
            Assert.AreEqual("quiet_kodachi", d.weaponId);
            Assert.AreEqual(WeaponFamilies.Katana, d.family);
            Assert.IsInstanceOf<SayoPartSet>(CharacterCatalog.PartSet(d.partSet));
            var rung = ActTwoSubBossLadder.Sayo;
            Assert.AreEqual(rung.groundSpeed, d.groundSpeedMul);
            Assert.AreEqual(rung.skill, d.aiSkill);
            var boss = BossCatalog.Get(d.bossId);
            Assert.AreEqual("Quiet Hand", boss.phases[0].name);
            Assert.AreEqual(rung.moveRate1, boss.phases[0].moveRateMul);
            Assert.AreEqual(rung.cooldown2, boss.phases[1].cooldownMul);
            // since SAN-214 her two hands share nothing but Half Fang, which the second one makes whole (docs/act2-sprite-moves/sayo.md)
            CollectionAssert.AreEqual(new[] { SayoAbilities.Fang }, boss.phases[0].abilities.Intersect(boss.phases[1].abilities));
            CollectionAssert.AreEquivalent(d.abilities, boss.phases[0].abilities.Union(boss.phases[1].abilities));
            Assert.IsTrue(d.abilities.All(id => AbilityCatalog.Get(id)?.move != null));
        }

        [Test]
        public void Half_health_opens_Second_Hand_and_Counter_Stance()
        {
            Duel(new ScriptedInput(), new ScriptedInput());
            float full = sayo.health;
            sayo.health = full * 0.51f;
            sayo.Phases.Tick();
            Assert.IsFalse(sayo.AbilityEnabled("counterStance"));
            sayo.health = full * 0.5f;
            sayo.Phases.Tick();
            Assert.AreEqual("Second Hand", sayo.Phases.Current.name);
            Assert.IsTrue(sayo.Phases.Current.aggressive);
            Assert.IsTrue(sayo.AbilityEnabled("counterStance"));
        }

        /// <summary>Capture the view supplied by the AI so repeated rolls share its seeded reader and random stream.</summary>
        sealed class CaptureView : FoeStyle
        {
            public StyleView view;
            public override BlowRead ReadBlow(StyleView v, MoveDef blow)
            {
                view = v;
                return BlowRead.Pass;
            }
        }

        [Test]
        public void Familiar_cuts_get_more_parries_and_deflections_queue_a_variable_critical()
        {
            var ai = new AIInputSource();
            Duel(new ScriptedInput(), ai);
            var style = ai.Style;
            Assert.IsInstanceOf<SayoStyle>(style);
            var capture = new CaptureView();
            ai.UseStyle(capture);
            var cut = kage.moves.Select(Btn.S, 0, 0, false, kage);
            kage.StartMove(cut);
            ai.Poll(sayo);
            var v = capture.view;
            Assert.IsNotNull(v);
            int Reads() => Enumerable.Range(0, 512).Count(_ => style.ReadBlow(v, cut) == BlowRead.Parry);
            Assert.That(Reads(), Is.InRange(195, 317), "a new cut, roughly half");
            v.Reader.Observe(null, 1);
            v.Reader.Observe(kage, 2);
            Assert.That(Reads(), Is.InRange(435, 505), "the same cut again, roughly 92 percent");
            int last = -1;
            for (int i = 0; i < 24; i++)
            {
                var steps = style.AfterParry(v).Steps;
                Assert.AreEqual(StyleStep.Kind.Wait, steps[0].kind);
                Assert.AreNotEqual(last, steps[0].frames);
                last = steps[0].frames;
                var answer = AbilityCatalog.Get(steps[1].ability).move;
                Assert.IsTrue(answer.hits.Single().critical);
                Assert.IsFalse(answer.hits.Single().unguardable);
            }
            Assert.Zero(ai.profile.jumpRate, "she has nothing to strike with in the air");
            kage.state = FState.Down;
            CollectionAssert.IsEmpty(style.Rules.Where(r => r.kageAirborne != true && r.Holds(v)).Select(r => r.name), "no rule of hers fires at a Kage who lies on the floor");
        }

        [Test]
        public void The_AI_answers_a_successful_parry_with_Kaeshi()
        {
            Duel(new ScriptedInput(), new ScriptedInput().Add(40, buttons: "G"));
            loop.StepHeadless();
            var hit = new HitWindow { level = HitLevel.Mid, dmg = 4 };
            Assert.AreEqual(HitResult.Parried, sayo.ReceiveHit(new HitInfo {
                attacker = kage, w = hit, dmg = hit.dmg, contact = sayo.Pos + Vector2.up, moveId = "test", window = -1
            }));
            var ai = new AIInputSource();
            ai.Configure(sayo.Character);
            sayo.input = ai;
            for (int i = 0; i < 90 && sayo.move?.id != SayoAbilities.Answer; i++) loop.StepHeadless();
            Assert.AreEqual(SayoAbilities.Answer, sayo.move?.id);
            Assert.IsTrue(sayo.move.hits[0].critical);
        }

        [Test]
        public void Held_guard_inside_clinch_range_draws_the_throw()
        {
            var ai = FirstAnswer("clinch", 0.78f, () => new ScriptedInput().Add(120, buttons: "G"));
            for (int i = 0; i < 40 && kage.state != FState.Thrown; i++) loop.StepHeadless();
            Assert.AreEqual("clinch", ai.LastStyleRule);
            Assert.AreEqual(FState.Thrown, kage.state);
        }

        [Test]
        public void Sayo_steps_out_when_her_own_posture_fails()
        {
            var ai = FirstAnswer("give ground", 1f, () => new ScriptedInput(), () => sayo.AddPosture(0.75f * sayo.PostureMax, kage));
            float start = sayo.Pos.x;
            for (int i = 0; i < 20 && sayo.Pos.x < start + 0.1f; i++) loop.StepHeadless();
            Assert.AreEqual("give ground", ai.LastStyleRule);
            Assert.Greater(sayo.Pos.x, start + 0.09f);
        }

        [Test]
        public void Sayo_presses_with_Pocket_Cuts_when_Kages_posture_fails()
        {
            var ai = FirstAnswer("press the posture", 1f, () => new ScriptedInput(), () => kage.AddPosture(0.75f * kage.PostureMax, sayo));
            for (int i = 0; i < 40 && sayo.move?.id != SayoAbilities.Pocket; i++) loop.StepHeadless();
            Assert.AreEqual("press the posture", ai.LastStyleRule);
            Assert.AreEqual(SayoAbilities.Pocket, sayo.move?.id);
        }

        [Test]
        public void Held_guard_draws_the_overhead_outside_clinch_range()
        {
            var ai = FirstAnswer("overhead", 1f, () => new ScriptedInput().Add(240, buttons: "G"));
            for (int i = 0; i < 40 && sayo.move?.id != SayoAbilities.Overhead; i++) loop.StepHeadless();
            Assert.AreEqual("overhead", ai.LastStyleRule);
            Assert.AreEqual(SayoAbilities.Overhead, sayo.move?.id);
        }

        [Test]
        public void Outside_her_rules_the_shared_AI_takes_the_first_decision()
        {
            // in the pocket she has rules of her own for a quiet Kage now (SAN-214): none of them reaches four metres
            var ai = new AIInputSource();
            Duel(new ScriptedInput(), ai, separation: 4f);
            for (int i = 0; i < 60 && ai.StyleDecisionsAsked == 0; i++) loop.StepHeadless();
            Assert.Greater(ai.StyleDecisionsAsked, 0);
            Assert.AreEqual(0, ai.StyleRulesFired);
        }

        [TestCase("sayoSlowHand", false, CombatEventType.Blocked)]
        [TestCase("sayoSlowHand", true, CombatEventType.Parried)]
        [TestCase("sayo.overhead", false, CombatEventType.Hit)]
        [TestCase("sayo.overhead", true, CombatEventType.Parried)]
        [TestCase("sayo.dashCut", true, CombatEventType.Parried)]
        public void Guard_on_the_tell_or_on_the_blade(string id, bool late, CombatEventType expected)
        {
            var input = new ScriptedInput();
            Duel(input, new ScriptedInput());
            loop.StepHeadless();
            var move = AbilityCatalog.Get(id).move;
            CombatEventType? outcome = null;
            sayo.ctx.Events.Published += e =>
            {
                if (e.Source == sayo && e.Target == kage && e.MoveId == id &&
                    e.Type is CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried)
                    outcome ??= e.Type;
            };
            ((ScriptedInput)sayo.input).Add(1, ability: AIInputSource.SlotOf(sayo, id));
            loop.StepHeadless();
            Assert.AreSame(move, sayo.move);
            if (late)
                for (int i = 0; i < 80 && sayo.moveFrame < move.hits[0].from - 4; i++) loop.StepHeadless();
            input.Add(90, buttons: "G");
            for (int i = 0; i < 90 && outcome == null; i++) loop.StepHeadless();
            Assert.AreEqual(expected, outcome, "first contact of " + id);
            if (id == SayoAbilities.Slow && expected == CombatEventType.Blocked)
            {
                for (int i = 0; i < 40 && sayo.move?.id != SayoAbilities.Overhead; i++) loop.StepHeadless();
                Assert.AreEqual(SayoAbilities.Overhead, sayo.move?.id);
            }
        }
    }
}
