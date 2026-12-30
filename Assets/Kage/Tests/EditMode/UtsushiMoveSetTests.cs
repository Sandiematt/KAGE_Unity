using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Utsushi's data, phases, Mirror Crescent, Borrowed Counter, Stolen Blink reach, and style reads.</summary>
    public class UtsushiMoveSetTests
    {
        GameObject root;
        SimulationMode2D sim;
        Fighter kage, utsushi;
        FightLoop loop;
        ScriptedInput kageInput, foeInput;
        readonly List<CombatEvent> events = new();

        [SetUp]
        public void SetUp() => sim = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (root != null) Object.DestroyImmediate(root);
            Physics2D.simulationMode = sim;
            GameFeel.ManualClock = null;
            events.Clear();
        }

        void Fight(float distance = 1.45f, AIInputSource ai = null, int seed = 165)
        {
            kageInput = new ScriptedInput();
            foeInput = new ScriptedInput();
            root = new GameObject("UtsushiFight");
            var builder = new FightBuilder(root.transform, seed, manualClock: true);
            builder.AddGround();
            kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageInput);
            utsushi = builder.Spawn(CharacterCatalog.Get(Utsushi.Id), 1, (IInputSource)ai ?? foeInput);
            var ctx = builder.Build();
            loop = builder.Loop;
            ctx.Events.Published += events.Add;
            ctx.Begin();
            kage.ResetForRound(-distance / 2f, 1f);
            utsushi.ResetForRound(distance / 2f, -1f);
            kage.BeginFight();
            utsushi.BeginFight();
            loop.StepHeadless();
        }

        /// <summary>Taken Hand gives back what it took: for a blow from above, the elbow from above and the cut.</summary>
        [Test]
        public void ABlowFromAbove_IsGivenBackFromAbove()
        {
            Fight(2.2f, new AIInputSource { level = .8f, passive = true });
            var blow = kage.moves.All.First(m => m != null && m.hits.Count > 0 && !m.airborne && UtsushiMoves.KindOf(m) == Technique.Fall);
            kage.StartMove(blow);
            for (int i = 0; i < 10; i++) loop.StepHeadless();
            Assert.AreEqual(UtsushiAbilities.TakenFall, UtsushiInside.TakenHands[0].variantFor(utsushi)?.id, "after " + blow.id);
        }

        /// <summary>And for a kick, a kick.</summary>
        [Test]
        public void AKick_IsGivenBackWithTheLeg()
        {
            Fight(2.2f, new AIInputSource { level = .8f, passive = true });
            var blow = kage.moves.All.First(m => m != null && m.hits.Count > 0 && !m.airborne && UtsushiMoves.KindOf(m) == Technique.Heel);
            kage.StartMove(blow);
            for (int i = 0; i < 10; i++) loop.StepHeadless();
            Assert.AreEqual(UtsushiAbilities.TakenLeg, UtsushiInside.TakenHands[0].variantFor(utsushi)?.id, "after " + blow.id);
        }

        void Until(Func<bool> condition, int limit = 180)
        {
            for (int i = 0; i < limit && !condition(); i++) loop.StepHeadless();
            Assert.IsTrue(condition(), "Timed out. Moves: " + string.Join(", ", events
                .Where(e => e.Type == CombatEventType.MoveStarted).Select(e => e.MoveId)));
        }

        bool Saw(CombatEventType type, string move) => events.Any(e => e.Type == type && e.MoveId == move);

        /// <summary>At half health its head turns round first (<see cref="PhaseDef.enterMove"/>, SAN-214). Nothing pressed before that is over is played.</summary>
        void Turned()
        {
            Until(() => utsushi.move == UtsushiAbilities.FaceTurnedMove);
            Until(() => !utsushi.Busy);
        }

        [Test]
        public void Utsushi_phases_new_moves_cues_and_chains_validate()
        {
            var d = CharacterCatalog.Get(Utsushi.Id);
            var boss = BossCatalog.Get(d.bossId);
            Assert.DoesNotThrow(() => boss.Validate());
            CollectionAssert.AreEqual(new[] { "Borrowed Face", "Borrowed Blade" }, boss.phases.Select(p => p.name));
            Assert.AreEqual(1f, boss.phases[0].at);
            Assert.AreEqual(0.5f, boss.phases[1].at);
            Assert.IsTrue(boss.phases[1].berserk);

            CollectionAssert.Contains(boss.phases[0].abilities, UtsushiAbilities.Blink);
            CollectionAssert.Contains(boss.phases[0].abilities, UtsushiAbilities.Crescent);
            CollectionAssert.DoesNotContain(boss.phases[0].abilities, UtsushiAbilities.Fang);
            CollectionAssert.DoesNotContain(boss.phases[0].abilities, UtsushiAbilities.Counter);

            CollectionAssert.Contains(boss.phases[1].abilities, UtsushiAbilities.Fang);
            CollectionAssert.Contains(boss.phases[1].abilities, UtsushiAbilities.Counter);
            CollectionAssert.Contains(boss.phases[1].abilities, UtsushiAbilities.Crescent);

            var crescent = AbilityCatalog.Get(UtsushiAbilities.Crescent).move;
            Assert.AreEqual(2, crescent.hits.Count);
            Assert.GreaterOrEqual(crescent.hits[0].from, 16, "readable wind-up");
            Assert.AreEqual(HitLevel.Mid, crescent.hits[0].level);
            Assert.AreEqual(HitLevel.Overhead, crescent.hits[1].level);
            Assert.GreaterOrEqual(crescent.total - crescent.hits[1].to, 18, "punishable recovery");

            var counter = AbilityCatalog.Get(UtsushiAbilities.Counter).move;
            Assert.Greater(counter.counterFrom, 0);
            Assert.Greater(counter.counterTo, counter.counterFrom);
            Assert.IsTrue(counter.counterFrontOnly);
            Assert.IsNotNull(counter.counterAnswer);
            Assert.IsTrue(counter.counterAnswer.hits.Single().critical);
            Assert.GreaterOrEqual(counter.total - counter.counterTo, 18, "open drop when waited out");

            foreach (var id in d.abilities)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a?.move, id);
                foreach (var cue in a.move.cues) Assert.IsTrue(EffectCues.IsRegistered(cue.cue), cue.cue);
                if (a.chain != null)
                    foreach (var next in a.chain) CollectionAssert.Contains(d.abilities, next, $"{id} -> {next}");
            }
        }

        [Test]
        public void Mirror_Crescent_connects_in_range_and_leaves_a_whiff_opening()
        {
            Fight(1.35f);
            int slot = AIInputSource.SlotOf(utsushi, UtsushiAbilities.Crescent);
            Assert.IsTrue(utsushi.AbilityReady(slot));
            foeInput.Add(1, ability: slot);
            Until(() => Saw(CombatEventType.Hit, UtsushiAbilities.Crescent));
            Assert.Less(kage.health, kage.maxHealth);

            // Whiff at long range: finishes cleanly with no contact.
            TearDown();
            Fight(5.0f);
            foeInput.Add(1, ability: AIInputSource.SlotOf(utsushi, UtsushiAbilities.Crescent));
            Until(() => utsushi.move?.id == UtsushiAbilities.Crescent);
            Until(() => !utsushi.IsAttacking);
            Assert.IsFalse(utsushi.MoveConnected);
        }

        [Test]
        public void Borrowed_Counter_opens_in_Phase_2_and_answers_a_front_strike_with_Reflected_Cut()
        {
            Fight(1.1f);
            int slot = AIInputSource.SlotOf(utsushi, UtsushiAbilities.Counter);
            Assert.IsFalse(utsushi.AbilityReady(slot), "locked in Phase 1");
            utsushi.health = utsushi.maxHealth * 0.49f;
            loop.StepHeadless();
            Assert.AreEqual(1, utsushi.Phases.Index);
            Assert.IsTrue(utsushi.AbilityReady(slot), "enabled in Phase 2");

            Turned();
            foeInput.Add(1, ability: slot);
            Until(() => utsushi.move?.id == UtsushiAbilities.Counter);
            for (int i = 0; i < 6; i++) loop.StepHeadless();
            kageInput.Add(1, buttons: "S");
            Until(() => Saw(CombatEventType.Hit, UtsushiAbilities.CounterAnswer));
            Assert.IsTrue(events.Single(e => e.Type == CombatEventType.Hit && e.MoveId == UtsushiAbilities.CounterAnswer).Crit);
        }

        [Test]
        public void Borrowed_Counter_is_open_when_waited_out()
        {
            Fight(1.05f);
            utsushi.health = utsushi.maxHealth * 0.49f;
            loop.StepHeadless();
            Turned();
            foeInput.Add(1, ability: AIInputSource.SlotOf(utsushi, UtsushiAbilities.Counter));
            Until(() => utsushi.move?.id == UtsushiAbilities.Counter);
            Until(() => utsushi.moveFrame > utsushi.move.counterTo);
            kageInput.Add(1, buttons: "S");
            Until(() => utsushi.health < utsushi.maxHealth * 0.49f);
            Assert.IsFalse(Saw(CombatEventType.MoveStarted, UtsushiAbilities.CounterAnswer));
        }

        [Test]
        public void Stolen_Blink_closes_a_long_gap_into_strike_range()
        {
            Fight(4.0f);
            foeInput.Add(1, ability: AIInputSource.SlotOf(utsushi, UtsushiAbilities.Blink));
            Until(() => utsushi.move?.id == UtsushiAbilities.Blink);
            Until(() => Saw(CombatEventType.Hit, UtsushiAbilities.Blink));
            Assert.Less(Mathf.Abs(utsushi.Pos.x - kage.Pos.x), 1.6f);
        }

        [Test]
        public void UtsushiStyle_reads_repeated_strikes_and_plays_both_new_moves()
        {
            // Phase 1: held guard triggers Mirror Crescent ("split the guard").
            var ai = new AIInputSource { passive = true };
            Fight(1.35f, ai, seed: 301);
            kageInput.Add(180, buttons: "G");
            Until(() => kage.IsGuarding);
            ai.passive = false;
            Until(() => Saw(CombatEventType.MoveStarted, UtsushiAbilities.Crescent), 240);
            Assert.AreEqual("split the guard", ai.LastStyleRule);
            Assert.Zero(ai.profile.jumpRate, "it has nothing to strike with in the air");

            // Phase 2: mashing triggers Borrowed Counter ("borrowed counter"), once its head has turned. It has other answers to a flurry nearer than a metre and a half since
            // SAN-214, so it stands just outside of that. It crosses its blades every other time: the first of a few fights in which it does. A flurry of one button or one
            // string would be read as spam, and that is met on guard (AIInputSource.MeetOneButton): this one goes from button to button.
            string first = null;
            for (int seed = 302; seed < 312 && first != "borrowed counter"; seed++)
            {
                TearDown();
                ai = new AIInputSource { passive = true };
                Fight(5.5f, ai, seed: seed);
                utsushi.health = utsushi.maxHealth * 0.49f;
                foreach (char button in "PKKPSKPPKSPSKKPS") kageInput.Add(1, buttons: button.ToString()).Add(20);
                Turned();
                Until(() => ai.Reader.Mash >= 4, 200);
                utsushi.Warp(new Vector2(kage.Pos.x + 1.6f, utsushi.Pos.y), kage.Pos.x);
                ai.passive = false;
                for (int i = 0; i < 60 && ai.LastStyleRule == null; i++) loop.StepHeadless();
                first = ai.LastStyleRule;
            }
            Assert.AreEqual("borrowed counter", first);
            Until(() => Saw(CombatEventType.MoveStarted, UtsushiAbilities.Counter), 30);
        }

        [Test]
        public void Original_reader_UtsushiStyle_parries_or_dodges_a_cut_seen_twice_in_four_starts()
        {
            BossTuningTests.UseOriginalReader();
            var ai = new AIInputSource { passive = true };
            Fight(6f, ai, seed: 305);
            var blow = ((KatanaMoves)kage.moves).cleave;
            for (int r = 0; r < 2; r++)
            {
                kage.StartMove(blow);
                Until(() => ai.Reader.TimesSeen(blow.id) == r + 1);
                Until(() => !kage.InAttackMove);
                loop.StepHeadless();
            }
            ai.passive = false;
            kage.StartMove(blow);
            loop.StepHeadless();
            Assert.IsTrue(ai.Reader.OwnsCurrentAttack, "third start is familiar and armed by ReadBlow");
        }
    }
}
