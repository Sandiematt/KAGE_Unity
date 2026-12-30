using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// How the Act II road Hollows fight (SAN-159), in headless fights on a manual clock (<see cref="FightBuilder"/>, stepped with
    /// <see cref="FightLoop.StepHeadless"/>). Under the same scripted pressure from Kage the Hollow Ward (defensive profile, staff) lets
    /// measurably fewer of his blows through than a Hollow Shade (regular profile, katana), on its road and off it. The Hollow Mimic (ranged profile, kunai)
    /// backs away to its preferred range and throws kunai from there; a Shade facing the same Kage never does either.
    /// </summary>
    public class HollowWardMimicFightTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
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
        }

        sealed class Duel
        {
            public FightLoop loop;
            public Fighter kage, foe;
            public CombatEventLog log;
        }

        Duel Fight(string foeId, IInputSource kageIn, int seed, float kageX = -1.5f, float foeX = 1.5f, string chapter = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("WardMimicFight");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var ai = new AIInputSource { chapter = chapter };
            var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, ai);
            var ctx = b.Build();
            var log = new CombatEventLog(ctx.Events);
            ctx.Begin();
            float toFoe = Mathf.Sign(foeX - kageX);
            kage.ResetForRound(kageX, toFoe); kage.BeginFight();
            foe.ResetForRound(foeX, -toFoe); foe.BeginFight();
            Assert.IsNotNull(ai.profile, foeId + " decides with its AI profile");
            return new Duel { loop = b.Loop, kage = kage, foe = foe, log = log };
        }

        /// <summary>Kage walks in, jabs, waits, kicks and starts again: the same pressure however the foe answers.</summary>
        static ScriptedInput Pressure()
        {
            var s = new ScriptedInput();
            for (int i = 0; i < 80; i++)
                s.Add(14, fwd: 1).Add(2, buttons: "S").Add(40).Add(2, buttons: "S").Add(40).Add(2, fwd: 1, buttons: "K").Add(18);
            return s;
        }

        const int PressureFrames = 1800;

        /// <summary>Kage's blows, and how many of them got through to the foe. Both sides are kept at full health so nobody is knocked out.</summary>
        (int thrown, int landed, int guardFrames) UnderPressure(string foeId, int seed, string chapter)
        {
            var d = Fight(foeId, Pressure(), seed, chapter: chapter);
            int guardFrames = 0;
            for (int i = 0; i < PressureFrames; i++)
            {
                d.loop.StepHeadless();
                d.kage.health = d.kage.maxHealth;
                d.foe.health = d.foe.maxHealth;
                if (d.foe.IsGuarding) guardFrames++;
            }
            int thrown = d.log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.Source == d.kage);
            int landed = d.log.All.Count(e => e.Type == CombatEventType.Hit && e.Target == d.foe);
            d.log.Dispose();
            return (thrown, landed, guardFrames);
        }

        /// <summary>
        /// The door stays shut. Until SAN-214 that was its guard alone; now it is the length of the staff as well, a parry for the cut it knows and a stance
        /// (<see cref="EchoWardStyle"/>), so what is counted is what gets through, whatever stopped the rest.
        /// </summary>
        [TestCase(null)]
        [TestCase(ActTwoRoadStyles.Chapter)]
        public void TheWardLetsMeasurablyLessThroughThanAShadeUnderTheSamePressure(string chapter)
        {
            int wardThrown = 0, wardLanded = 0, shadeThrown = 0, shadeLanded = 0, wardGuard = 0, shadeGuard = 0;
            foreach (int seed in Enumerable.Range(159, 12))         // four fights say little: a share of 120 blows is good to four in a hundred
            {
                var (wt, wl, wg) = UnderPressure("hollow_ward", seed, chapter);
                var (st, sl, sg) = UnderPressure("hollow_shade", seed, chapter);
                wardThrown += wt; wardLanded += wl; shadeThrown += st; shadeLanded += sl; wardGuard += wg; shadeGuard += sg;
            }
            float wardShare = wardLanded / (float)wardThrown, shadeShare = shadeLanded / (float)shadeThrown;
            string report = $"guard held {wardGuard} vs {shadeGuard} frames; {wardLanded} of {wardThrown} blows got through to the ward ({wardShare:P0}), {shadeLanded} of {shadeThrown} to the shade ({shadeShare:P0})";
            Debug.Log("[ward/shade] " + report);
            Assert.Greater(wardThrown, 60, "Kage pressed often enough to measure");
            Assert.Greater(wardLanded, 5, "and the door is no wall: " + report);
            // off its road, on the shared AI, the Shade guards more than it did, and the difference is a fifth
            Assert.Less(wardShare, shadeShare * (chapter == null ? .85f : .75f), report);
            if (chapter == null) Assert.Greater(wardGuard, shadeGuard * 1.5f, "on the shared AI its defensive profile stands on guard for longer: " + report);
        }

        /// <summary>A Kage who keeps jumping in front of it meets the Lintel, the blow it has against one in the air.</summary>
        [Test]
        public void AKageWhoJumps_MeetsTheLintel()
        {
            int met = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var jumps = new ScriptedInput();
                for (int i = 0; i < 30; i++) jumps.Add(2, dy: 1).Add(48);
                var d = Fight("hollow_ward", jumps, 700 + seed, -.6f, .6f, ActTwoRoadStyles.Chapter);
                for (int i = 0; i < 1500; i++)
                {
                    d.loop.StepHeadless();
                    d.kage.health = d.kage.maxHealth;
                }
                met += d.log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.Source == d.foe && e.MoveId == "ward.lintel");
                d.log.Dispose();
            }
            Assert.Greater(met, 0);
        }

        const int RangeFrames = 900;
        /// <summary>
        /// The frames the Mimic has to get to its range. It begins at 1.3 m, where the longest string of its own (<see cref="HollowMimicMoves"/>, SAN-214) takes 92 of them before
        /// it walks off.
        /// </summary>
        const int OpeningFrames = 240;

        (float distance, int kunai, int landed, float closest, float away) Keeping(string foeId, int seed)
        {
            var d = Fight(foeId, new StandStill(), seed, kageX: -1.5f, foeX: -0.2f);
            float closest = 99f;
            int armed = 0, away = 0;
            var trace = new System.Text.StringBuilder();
            for (int i = 0; i < RangeFrames; i++)
            {
                d.loop.StepHeadless();
                d.foe.health = d.foe.maxHealth;
                if (i >= OpeningFrames && d.foe.KunaiCount > 0) { armed++; if (Mathf.Abs(d.foe.Pos.x - d.kage.Pos.x) >= 2.3f) away++; }
                if (i >= OpeningFrames) closest = Mathf.Min(closest, Mathf.Abs(d.foe.Pos.x - d.kage.Pos.x));
                if (i % 45 == 0) trace.Append($" {i}:{Mathf.Abs(d.foe.Pos.x - d.kage.Pos.x):0.0}/{d.foe.state}/{d.kage.state}/{d.foe.KunaiCount}");
            }
            Debug.Log($"[trace {foeId} {seed}]{trace} kageHp={d.kage.health:0.0} events={string.Join(",", d.log.All.Where(e => e.Source == d.foe && e.Type == CombatEventType.MoveStarted).Select(e => e.MoveId).Distinct())}");
            // Kage's quick knife, or the throw of its own: both spend the same five
            int kunai = d.log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.Source == d.foe && e.MoveId is "kunai" or "mimic.knife");
            int landed = d.log.All.Count(e => e.Type == CombatEventType.Hit && e.Source == d.foe && e.Target == d.kage);
            float dist = Mathf.Abs(d.foe.Pos.x - d.kage.Pos.x);
            d.log.Dispose();
            return (dist, kunai, landed, closest, away / Mathf.Max(1f, armed));
        }

        [Test]
        public void TheMimicHoldsItsRangeAndThrowsKunaiWhereAShadeClosesAndNeverDoes()
        {
            int mimicKunai = 0, shadeKunai = 0, landed = 0;
            float mimicFar = 99f, mimicAway = 0f, shadeFar = 0f;
            foreach (int seed in new[] { 159, 160, 161 })
            {
                var m = Keeping("hollow_mimic", seed);
                var s = Keeping("hollow_shade", seed);
                Debug.Log($"[mimic/shade] seed {seed}: mimic stands {m.distance:0.00} m off (closest {m.closest:0.00}), threw {m.kunai} kunai, {m.landed} landed; shade stands {s.distance:0.00} m off, threw {s.kunai}");
                mimicKunai += m.kunai; shadeKunai += s.kunai; landed += m.landed;
                mimicFar = Mathf.Min(mimicFar, m.closest);
                mimicAway += m.away / 3f;
                shadeFar = Mathf.Max(shadeFar, s.closest);
            }
            Assert.Greater(mimicKunai, 0, "the Mimic throws kunai");
            Assert.AreEqual(0, shadeKunai, "a Shade never does");
            Assert.Greater(landed, 0, "a thrown kunai reaches Kage");
            // The owner, 2026-12-29: "Add more close-range combat mechanics". Until then it never stood closer than its range while it had kunai left; now it lives out there and comes in now and then.
            // The fight begins with a metre and a bit between them: there it uses its hands first (Ring and Ankle, No Room) and then goes back to throw.
            Assert.GreaterOrEqual(mimicAway, .4f, "after its opening steps, while it has kunai left, the Mimic keeps its range (the ranged profile's 3.7 m less its back-off) for most of the time");
            Assert.LessOrEqual(mimicFar, 1.5f, "and comes in to fight now and then");
            Assert.Less(shadeFar, 2.3f, "a Shade closes in on the same Kage");
        }

        [Test]
        public void AKunaiThrowSpendsTheMimicsCountAndAFoeWithoutTheKunaiFlagNeverThrowsOne()
        {
            var d = Fight("hollow_mimic", new StandStill(), 159, kageX: -1.5f, foeX: -0.2f);
            Assert.AreEqual(d.foe.KunaiMax, d.foe.KunaiCount, "a full count to start");
            for (int i = 0; i < RangeFrames; i++) { d.loop.StepHeadless(); d.foe.health = d.foe.maxHealth; }
            Assert.Less(d.foe.KunaiCount, d.foe.KunaiMax, "throws spent kunai");
            d.log.Dispose();

            // the Order's Chainthrower has the ranged profile too, but no kunai
            var c = Fight("order_chainthrower", new StandStill(), 159, kageX: -1.5f, foeX: -0.2f);
            for (int i = 0; i < RangeFrames; i++) { c.loop.StepHeadless(); c.foe.health = c.foe.maxHealth; }
            Assert.AreEqual(0, c.log.All.Count(e => e.Type == CombatEventType.MoveStarted && e.MoveId == "kunai"), "no kunai from a foe without the flag");
            c.log.Dispose();
        }

        static void KnockOut(Fighter attacker, Fighter victim)
        {
            victim.health = 1f;
            var w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(0.3f, 0f) };
            victim.ReceiveHit(new HitInfo { attacker = attacker, w = w, dmg = w.dmg, kb = new Vector2(w.kb.x * Mathf.Sign(victim.Pos.x - attacker.Pos.x), w.kb.y), contact = victim.Pos + Vector2.up, moveId = "test", window = -1 });
        }

        [TestCase("hollow_ward")]
        [TestCase("hollow_mimic")]
        public void ABeatenWardOrMimicDissolvesIntoAshWhereAShadeLiesWhole(string id)
        {
            var d = Fight(id, new StandStill(), 159);
            KnockOut(d.kage, d.foe);
            Assert.AreEqual(FState.KO, d.foe.state);
            var ash = d.foe.GetComponent<AshDissolve>();
            Assert.IsNotNull(ash, "the knockout starts the dissolve");
            Assert.AreEqual(0f, ash.Progress, "whole at first");
            ash.Tick(AshDissolve.Delay);
            Assert.AreEqual(0f, ash.Progress, "it lies whole for a beat");
            ash.Tick(AshDissolve.Life * 0.5f);
            Assert.That(ash.Progress, Is.EqualTo(0.5f).Within(0.01f), "half way");
            ash.Tick(AshDissolve.Life);
            Assert.AreEqual(1f, ash.Progress, "gone");
            Assert.IsFalse(ash.enabled, "and done");
            d.log.Dispose();

            var s = Fight("hollow_shade", new StandStill(), 159);
            KnockOut(s.kage, s.foe);
            Assert.AreEqual(FState.KO, s.foe.state);
            Assert.IsNull(s.foe.GetComponent<AshDissolve>(), "a Shade is not given the Act II Hollows' ash");
            s.log.Dispose();
        }
    }
}
