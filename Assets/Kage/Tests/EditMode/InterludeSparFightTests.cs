using System.Collections.Generic;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Interlude spar as fought (SAN-158): young Kage against Young Rem in a <see cref="FightFormat.Spar"/> session, headless on a manual
    /// clock (<see cref="FightBuilder"/>, as <see cref="CombatFlowTests"/>). No clock and no knock-out: the swords go down at about half health,
    /// and hands and legs go on until one brother has no health left. He goes down, the round is interrupted with no winner and the stage is
    /// cleared all the same. Young Kage ignores the save's loadout; Young Rem runs the shared practice form at his faster rate.
    /// </summary>
    public class InterludeSparFightTests
    {
        const float Dt = 1f / 60f;
        const string StageId = "interlude.spar";

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        sealed class Spar
        {
            public FightLoop loop;
            public FightContext ctx;
            public Fighter kage, rem;
            public FightSession session;
            public readonly List<CombatEvent> events = new();
        }

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
            Tuning.ClearOverrides();
        }

        /// <summary>The spar set up and stepped through its intro: both fighters have control.</summary>
        Spar Begin()
        {
            _root = new GameObject("InterludeSpar");
            var b = new FightBuilder(_root.transform, 158, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(YoungKage.Def(), 0, new ScriptedInput());
            var rem = b.Spawn(CharacterCatalog.Get(YoungRem.Id), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            var s = new Spar { loop = b.Loop, ctx = ctx, kage = kage, rem = rem };
            ctx.Events.Published += e => s.events.Add(e);
            s.session = new FightSession(ctx, FightFormat.Spar, kage, new[] { rem }, StageId);
            s.session.RoundStarting += () => { kage.ResetForRound(-1.5f, 1f); rem.ResetForRound(1.5f, -1f); };
            s.session.Restart();
            Step(s, () => s.session.State == FightSession.Stage.Fight, 200);
            Assert.AreEqual(FightSession.Stage.Fight, s.session.State, "the intro is over");
            return s;
        }

        /// <summary>One frame of fight and session, up to <paramref name="max"/> frames until <paramref name="done"/>.</summary>
        static void Step(Spar s, System.Func<bool> done, int max)
        {
            for (int i = 0; i < max && !done(); i++)
            {
                s.loop.StepHeadless();
                s.session.Update(Dt, Dt);
            }
        }

        static HitInfo Blow(Fighter attacker, Fighter victim, int dmg)
        {
            var w = new HitWindow { dmg = dmg, level = HitLevel.Mid, stun = 12, kb = new Vector2(0.3f, 0f) };
            return new HitInfo { attacker = attacker, w = w, dmg = dmg, kb = new Vector2(0.3f * Mathf.Sign(victim.Pos.x - attacker.Pos.x), 0f), contact = victim.Pos + Vector2.up, moveId = "test", window = -1 };
        }

        static int Count(Spar s, CombatEventType t) { int n = 0; foreach (var e in s.events) if (e.Type == t) n++; return n; }

        void AssertInterruptedAndCleared(Spar s)
        {
            Assert.IsTrue(s.session.Interrupted, "the spar was interrupted");
            Step(s, () => s.session.Over, 600);
            Assert.IsTrue(s.session.Over, "the match is over after the round's end");
            Assert.IsNull(s.session.MatchWinner, "an interrupted spar has no winner");
            Assert.AreEqual(1, Count(s, CombatEventType.StageCleared), "the spar clears its stage all the same");
            Assert.AreEqual(0, Count(s, CombatEventType.StageFailed));
            Assert.AreEqual(0, Count(s, CombatEventType.KnockedOut), "nobody is knocked out");
            Assert.AreNotEqual(FState.KO, s.kage.state);
            Assert.AreNotEqual(FState.KO, s.rem.state);
        }

        /// <summary>The beaten one goes off his feet and is still on the deck when the spar is over.</summary>
        static void AssertStaysDown(Spar s, Fighter beaten)
        {
            Assert.AreEqual(0f, beaten.health, 1e-4f);
            Step(s, () => beaten.state == FState.Down, 300);
            Assert.AreEqual(FState.Down, beaten.state, "he is put off his feet, not left standing");
            Step(s, () => false, 240);
            Assert.AreEqual(FState.Down, beaten.state, "and does not get up");
        }

        [Test]
        public void The_spar_is_one_round_with_no_clock_and_no_knock_out()
        {
            Assert.AreEqual(1, FightFormat.Spar.RoundsToWin);
            Assert.IsFalse(FightFormat.Spar.HasClock);
            Assert.IsTrue(FightFormat.Spar.Interrupts);
            Assert.IsFalse(FightFormat.Boss.Interrupts, "every other fight can still be won by a knock-out");
            Assert.IsFalse(FightFormat.Duel.Interrupts);
        }

        [Test]
        public void Rems_last_health_puts_him_down_and_interrupts_the_spar()
        {
            var s = Begin();
            LayDownTheSwords(s);
            Assert.AreEqual(0f, s.rem.healthFloor, "the second half is fought to the last");
            s.rem.ReceiveHit(Blow(s.kage, s.rem, 9999));
            Step(s, () => s.session.State != FightSession.Stage.Fight, 2);
            Assert.AreEqual(FightSession.Stage.RoundOver, s.session.State, "the round ends on the next update");
            AssertStaysDown(s, s.rem);
            AssertInterruptedAndCleared(s);
        }

        [Test]
        public void Young_Kages_last_health_puts_him_down_the_same_way()
        {
            var s = Begin();
            LayDownTheSwords(s);
            s.kage.ReceiveHit(Blow(s.rem, s.kage, 9999));
            Step(s, () => s.session.State != FightSession.Stage.Fight, 2);
            AssertStaysDown(s, s.kage);
            AssertInterruptedAndCleared(s);
        }

        [Test]
        public void Both_brothers_falling_on_one_frame_is_one_call()
        {
            var s = Begin();
            LayDownTheSwords(s);
            s.rem.ReceiveHit(Blow(s.kage, s.rem, 9999));
            s.kage.ReceiveHit(Blow(s.rem, s.kage, 9999));
            Step(s, () => s.session.State != FightSession.Stage.Fight, 2);
            AssertStaysDown(s, s.rem);
            Assert.AreEqual(FState.Down, s.kage.state);
            AssertInterruptedAndCleared(s);
        }

        [Test]
        public void With_a_little_health_left_the_brothers_fight_on_and_no_finisher_takes_over()
        {
            var s = Begin();
            LayDownTheSwords(s);
            s.rem.ReceiveHit(Blow(s.kage, s.rem, Mathf.FloorToInt(s.rem.health) - 2));
            Assert.Less(s.rem.health / s.rem.maxHealth, 0.05f);
            Assert.IsFalse(Finishers.NearlyBeaten(s.rem), "a lesson between brothers");
            Step(s, () => false, 120);
            Assert.AreEqual(FightSession.Stage.Fight, s.session.State, "no call before a bar is empty");
            Assert.IsFalse(s.session.Interrupted);
        }

        [Test]
        public void With_nobody_hurt_nothing_ends_the_spar_and_the_swords_stay_up()
        {
            var s = Begin();
            Step(s, () => s.session.State != FightSession.Stage.Fight, 90 * 60);
            Assert.AreEqual(FightSession.Stage.Fight, s.session.State, "no clock");
            Assert.AreEqual(SparPart.Swords, s.session.Part);
            Assert.AreEqual(0f, s.session.Elapsed);
        }

        [Test]
        public void Both_brothers_have_half_again_their_JS_health()
        {
            double scale = Tuning.Get<HealthTuning>().healthScale;
            Assert.AreEqual(260 * 1.5 * scale, YoungKage.Def().MaxHealth(), 1e-3);
            Assert.AreEqual(300 * 1.5 * scale, CharacterCatalog.Get(YoungRem.Id).MaxHealth(), 1e-3);
        }

        /// <summary>Takes Rem to the middle of the spar and lets both bokken go down (the owner's order of 2026-12-29).</summary>
        static void LayDownTheSwords(Spar s)
        {
            s.rem.ReceiveHit(Blow(s.kage, s.rem, Mathf.CeilToInt(s.rem.maxHealth * (1f - FightSession.SwordsDownAt + .01f))));
            Step(s, () => s.session.Part == SparPart.Hands, 240);
            Assert.AreEqual(SparPart.Hands, s.session.Part, "the second half began");
        }

        [Test]
        public void At_the_middle_both_lose_their_bokken_on_one_frame_and_fight_on_with_hands_and_legs()
        {
            var s = Begin();
            Assert.AreEqual(s.rem.maxHealth * FightSession.SwordsFloor, s.rem.healthFloor, 1e-4f, "no string takes him past the middle before the swords are down");
            s.rem.ReceiveHit(Blow(s.kage, s.rem, 9999));
            Step(s, () => s.kage.HandsOnly || s.rem.HandsOnly, 240);
            Assert.IsTrue(s.kage.HandsOnly && s.rem.HandsOnly, "the same frame, though Rem's moves run faster");
            Assert.AreEqual(SparPart.SwordsDown, s.session.Part);
            Assert.IsFalse(s.session.Interrupted, "nothing ends the bout meanwhile");
            Step(s, () => s.session.Part == SparPart.Hands, 120);
            Assert.IsTrue(s.kage.controlEnabled && s.rem.controlEnabled);
            foreach (var f in new[] { s.kage, s.rem })
            {
                Assert.IsInstanceOf<SparHands>(f.moves);
                foreach (var m in f.moves.All)
                    foreach (var w in m.hits)
                    {
                        Assert.IsFalse(w.sword, m.id);
                        Assert.IsFalse(w.knockdown || w.launch, m.id + ": a lesson between brothers");
                    }
            }
            Assert.AreEqual("kspar.jab", s.kage.moves.Select(Btn.P, 0, 0, false, s.kage).id);
            Assert.AreEqual("rspar.jab", s.rem.moves.Select(Btn.P, 0, 0, false, s.rem).id);
            s.session.Restart();
            Assert.IsFalse(s.kage.HandsOnly || s.rem.HandsOnly, "a new bout starts with the swords again");
            Assert.IsInstanceOf<BokkenMoves>(s.kage.moves);
        }

        [Test]
        public void An_ordinary_fight_has_no_floor()
        {
            _root = new GameObject("Duel");
            var b = new FightBuilder(_root.transform, 158, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            var session = new FightSession(ctx, FightFormat.Boss, kage, new[] { foe }, "act1.1");
            session.Restart();
            Assert.AreEqual(0f, kage.healthFloor);
            Assert.AreEqual(0f, foe.healthFloor);
        }

        [Test]
        public void Young_Kage_ignores_the_saves_loadout_level_and_perks()
        {
            var save = GameRules.DefaultSave(false);
            save.level = 12;
            save.owned.weapons["kagetsu"] = 6;
            save.owned.armors["shiden_yoroi"] = 5;
            save.equipped.weapon = "kagetsu";
            save.equipped.armor = "shiden_yoroi";
            var geared = KageCharacter.Def(save);
            Assert.AreNotEqual(260f, geared.jsHealth, "the geared Kage differs (so the comparison below means something)");

            var young = YoungKage.Def();
            Assert.AreEqual("young_kage", young.id);
            Assert.AreEqual(260f, young.jsHealth, "JS SPAR.kage.hp");
            Assert.AreEqual("bokken", young.weaponId);
            Assert.AreEqual(1, young.weaponLevel);
            Assert.AreEqual(WeaponFamilies.Katana, young.family, "the bokken is a katana-family weapon");
            Assert.AreEqual(0f, young.defense);
            Assert.AreEqual(1f, young.damageMul);
            Assert.AreEqual(1f, young.speedMul);
            Assert.IsTrue(young.perks.IsNone);
            Assert.AreEqual("training", young.armor);
            Assert.AreEqual(0.86f, young.bodyScale, 1e-4f, "a smaller build");
            Assert.AreEqual(young.id, young.partSet, "his own part set: gi and headband");
        }

        [Test]
        public void Young_Rem_cuts_with_Kages_bokken_moves_at_his_faster_rate()
        {
            var s = Begin();
            Assert.AreEqual(WeaponFamilies.Katana, s.rem.Character.family);
            Assert.AreEqual("bokken", s.rem.WeaponId, "he spars with the bokken too");
            Assert.AreEqual(1f / 0.72f, s.rem.MoveRate, 1e-4f, "the JS form's rem tempo, 0.72 of each cut");
            Assert.Greater(s.rem.PlaybackRate, s.kage.PlaybackRate, "his cuts play faster than young Kage's");
            Assert.Less(s.rem.Character.bodyScale, 1f, "a smaller build");
            Assert.AreEqual(YoungRem.Id, s.rem.Character.partSet);
            Assert.IsInstanceOf<BokkenMoves>(s.kage.moves);
            Assert.AreSame(s.kage.moves, s.rem.moves);
            var wrist = s.rem.moves.Select(Btn.P, 0, 0, false, s.rem);
            var shin = s.kage.moves.Select(Btn.S, 0, -1, false, s.kage);
            Assert.IsTrue(wrist.hits[0].sword && wrist.chain[Btn.P].hits[0].sword);
            Assert.AreEqual(HitLevel.Low, shin.hits[0].level);
            Assert.AreEqual(HitLevel.Overhead, shin.chain[Btn.S].hits[0].level);
            Assert.AreEqual(2, s.rem.moves.Select(Btn.X, 0, 0, false, s.rem).hits.Count);
            var katana = s.ctx.MoveSets.Get(WeaponFamilies.Katana);
            Assert.AreEqual("jab", katana.Select(Btn.P, 0, 0, false, s.kage).id, "the normal family stays unchanged");
        }

        Spar Exchange(ScriptedInput kage, ScriptedInput rem)
        {
            var s = Begin();
            s.kage.input = kage;
            s.rem.input = rem;
            s.kage.ResetForRound(-.48f, 1f); s.kage.BeginFight();
            s.rem.ResetForRound(.48f, -1f); s.rem.BeginFight();
            return s;
        }

        [Test]
        public void The_brothers_leave_room_for_the_blades_between_them()
        {
            var s = Exchange(new ScriptedInput().Add(40), new ScriptedInput().Add(40));
            Step(s, () => false, 18);
            Assert.GreaterOrEqual(s.rem.Pos.x - s.kage.Pos.x, .99f, "the spar's live colliders");
            s.kage.rb.position = new Vector2(-.31f, 0f);
            s.rem.rb.position = new Vector2(.31f, 0f);
            FightLoop.Pushbox(s.kage, s.rem);
            Assert.GreaterOrEqual(s.rem.rb.position.x - s.kage.rb.position.x, 1f);
            Assert.AreEqual(0f, s.rem.rb.position.x + s.kage.rb.position.x, .001f);
        }

        [Test]
        public void A_held_guard_can_release_and_deflect_the_second_crossing_cut()
        {
            var s = Exchange(new ScriptedInput().Add(24, buttons:"G").Add(2).Add(16, buttons:"G"),
                new ScriptedInput().Add(14).Add(1, buttons:"X"));
            Step(s, () => Count(s, CombatEventType.Blocked) > 0, 30);
            Assert.AreEqual(1, Count(s, CombatEventType.Blocked));
            Assert.AreEqual(DynamicParryController.Role.Defender, s.kage.ParryController.Mode);
            Assert.AreEqual(0, s.kage.ParriesMade);
            Step(s, () => s.kage.ParriesMade > 0, 30);
            Assert.AreEqual(1, s.kage.ParriesMade);
            Assert.IsTrue(s.kage.LastParrySolution.valid);
            Assert.AreEqual(0, Count(s, CombatEventType.Hit));
            Assert.AreEqual(DynamicParryController.Role.Attacker, s.rem.ParryController.Mode);
        }

        [Test]
        public void Back_and_weapon_turn_a_frontal_cut_into_a_return_without_teleporting()
        {
            var s = Exchange(new ScriptedInput().Add(1, fwd:-1, buttons:"S"), new ScriptedInput().Add(1, buttons:"P"));
            Step(s, () => Count(s, CombatEventType.Countered) > 0, 22);
            Assert.AreEqual(1, Count(s, CombatEventType.Countered));
            Assert.AreEqual("bokkenReturn", s.kage.move?.id);
            Assert.Less(s.kage.Pos.x, s.rem.Pos.x);
            Step(s, () => Count(s, CombatEventType.Hit) > 0, 22);
            Assert.Less(s.rem.health, s.rem.maxHealth);
            Assert.AreEqual(s.kage.maxHealth, s.kage.health);
        }
    }
}
