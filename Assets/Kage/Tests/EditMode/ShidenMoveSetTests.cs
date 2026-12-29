using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Shiden's own moves (SAN-186) beyond what <see cref="FoeMoveSetChecks"/> asks of every foe: a spear that also reaches a Kage inside its point,
    /// a brace that answers a rush, a counter-guard that answers hammering, and two phases that fight differently.
    /// </summary>
    public class ShidenMoveSetTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        FightContext _context;
        Fighter _kage, _him;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            End();
            Physics2D.simulationMode = _mode;
        }

        void End()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
        }

        void Fight(float apart, IInputSource him = null, IInputSource kage = null, int seed = 186, int phase = 0, CharacterDef def = null)
        {
            End();
            _root = new GameObject("Shiden's moves");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kage ?? new ScriptedInput());
            _him = b.Spawn(def ?? CharacterCatalog.Get(Shiden.Id), 1, him ?? new ScriptedInput());
            _context = b.Build();
            _context.Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2, 1f);
            _him.ResetForRound(apart / 2, -1f);
            _kage.BeginFight();
            _him.BeginFight();
            _him.Phases.JumpTo(phase);
            _loop.StepHeadless();
        }

        void Step(int frames, Action each = null)
        {
            for (int i = 0; i < frames; i++) { _loop.StepHeadless(); each?.Invoke(); }
        }

        ShidenMoves Set => (ShidenMoves)_him.moves;
        float Apart => Mathf.Abs(_kage.Pos.x - _him.Pos.x);
        static MoveDef Ability(string id) => AbilityCatalog.Get(id).move;

        // ---------------------------------------------------------------------------------------------- the whole spear
        /// <summary>
        /// Every blow that isn't meant for the air, from touching distance to the edge of his reach: with the point out there, with the shaft, his knee
        /// or his boot inside it. His close-range attacks are begun no further out than CloseQuarters.Far, and CloseQuartersTests holds them, and his answer to a spent string, to that. Kage stands, or he reels from a blow and is bent over, which let a thrust pass over his back.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void EveryGroundedBlow_LandsFromTouchingHimToThePoint(bool reeling)
        {
            Fight(2f);
            var set = Set;
            var blows = new[] { set.centre, set.lunge, set.fang, set.reap, set.fell }.Concat(CharacterCatalog.Get(Shiden.Id).abilities.Where(a => !AbilityCatalog.Get(a).pushAway && !AbilityCatalog.Get(a).inside && !CloseQuarters.Answers.Contains(a)).Select(Ability).Where(m => m.hits.Count > 0))
                .Append(Ability(ShidenAbilities.BraceId).braceAnswer).Append(Ability(ShidenAbilities.VanguardGuardId).counterAnswer).ToList();
            if (!reeling) blows.Add(set.probe);        // a probe at his face goes over a bent back
            var missed = new List<string>();
            foreach (float apart in new[] { .4f, .7f, 1.1f, 1.6f, 2.1f, 2.5f })
                foreach (var move in blows)
                {
                    Fight(apart, phase: 1);
                    float stood = Apart;
                    _him.StartMove(move);
                    int live = move.hits.Min(h => h.from);
                    while (_him.move == move && _him.moveFrame < live - 3)
                    {
                        // held in the middle of a reel until the blow comes
                        if (reeling && _kage.state != FState.Hitstun)
                            _kage.ReceiveHit(new HitInfo
                            {
                                attacker = _him, dmg = 1, kb = Vector2.zero, contact = _kage.Pos + Vector2.up, moveId = "test", window = -1,
                                w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 60, kb = Vector2.zero, hitstop = 0 },
                            });
                        Step(1);
                    }
                    float health = _kage.health;
                    Step(move.total * 2);
                    if (_kage.health >= health) missed.Add($"{move.id} at {stood:0.00} m");
                }
            CollectionAssert.IsEmpty(missed);
        }

        /// <summary>The boot is for a Kage inside the point: it throws him back out, and the lunge that follows finds him there.</summary>
        [Test]
        public void TheBoot_ThrowsAKageInsideThePoint_BackOutOntoIt()
        {
            Fight(.7f);
            float health = _kage.health;
            _him.StartMove(Set.boot);
            Step(30);
            Assert.Less(_kage.health, health, "it lands");
            Assert.Greater(Apart, 1.5f, "he is back where the point is");
            Assert.Less(Set.boot.hits[0].dmg, Set.centre.hits[0].dmg, "it shoves more than it hurts");
        }

        [Test]
        public void HeStandsOutOfKagesReach_AndInsideHisOwn()
        {
            Assert.AreEqual(Shiden.FightRange, CharacterCatalog.Get(Shiden.Id).fightRange);
            var starts = new List<float>();
            var ai = new AIInputSource { level = .9f };
            Fight(5f, ai);
            MoveDef last = null;
            int at = 0;
            Step(3600, () =>
            {
                _kage.health = _kage.maxHealth;
                // apart again every five seconds, or a Kage who only stands there ends up against the wall
                if (++at % 300 == 0) { _kage.ResetForRound(-1.8f, 1f); _him.ResetForRound(1.8f, -1f); _kage.BeginFight(); _him.BeginFight(); }
                var move = _him.IsAttacking ? _him.move : null;
                if (move != null && move != last && move.hits.Count > 0 && _kage.state == FState.Idle) starts.Add(Apart);
                last = move;
            });
            starts.Sort();
            float usual = starts[starts.Count / 2];
            Debug.Log($"[Shiden] starts his blows from {string.Join(" ", starts.Select(x => x.ToString("0.0")))}");
            Assert.That(usual, Is.InRange(1.3f, 2.7f), "where he starts his blows from, against a Kage who stands still, the close-range ones among them");
            Fight(Shiden.FightRange);
            float health = _kage.health;
            _him.StartMove(Set.centre);
            Step(40);
            Assert.Less(_kage.health, health, "his thrust reaches from there");
            Fight(Shiden.FightRange);
            _kage.StartMove(_kage.moves.Select(Btn.S, 0, 0, false, _kage));
            Step(40);
            Assert.AreEqual(_him.maxHealth, _him.health, 1e-3f, "and Kage's cut doesn't");
        }

        // ---------------------------------------------------------------------------------------------- the two stances
        /// <summary>Nothing but a rush sets the brace, and nothing but a rush onto it sets off the thrust.</summary>
        [Test]
        public void TheBrace_AnswersARush_AndNotAKageWhoWaits()
        {
            var brace = AbilityCatalog.Get(ShidenAbilities.BraceId);
            Assert.IsTrue(brace.reactive);
            Fight(3f);
            Assert.IsFalse(brace.when(_him, _kage), "he stands");
            _kage.input = new ScriptedInput().Add(60, fwd: -1);
            Step(20);
            Assert.IsFalse(brace.when(_him, _kage), "he backs away");
            _kage.input = new ScriptedInput().Add(60, fwd: 1);
            Step(14);
            Assert.IsTrue(brace.when(_him, _kage), "he comes");

            int Thrusts(IInputSource kage)
            {
                Fight(3.4f, kage: kage);
                _him.StartMove(brace.move);
                int thrusts = 0;
                MoveDef last = null;
                Step(110, () =>
                {
                    if (_him.move == brace.move.braceAnswer && last != _him.move) thrusts++;
                    last = _him.move;
                });
                return thrusts;
            }
            Assert.AreEqual(0, Thrusts(new ScriptedInput()), "a Kage who waits it out");
            float health = 0f;
            Assert.AreEqual(1, Thrusts(new ScriptedInput().Add(20).Add(80, fwd: 1)), "a Kage who runs onto it");
            health = _kage.maxHealth - _kage.health;
            Assert.Greater(health, 0f, "and the point is there first");
        }

        [Test]
        public void TheCounterGuard_AnswersAKageWhoStrikes_AndNotOneWhoWaits()
        {
            var guard = AbilityCatalog.Get(ShidenAbilities.VanguardGuardId);
            Assert.IsTrue(guard.reactive);
            bool Seen(int presses)
            {
                var press = new ScriptedInput();
                for (int i = 0; i < presses; i++) press.Add(4, buttons: "P").Add(18);
                Fight(1.1f, kage: press.Add(200), phase: 1);
                bool seen = false;
                Step(100, () => seen |= guard.when(_him, _kage));
                return seen;
            }
            Assert.IsFalse(Seen(0), "he only stands there");
            Assert.IsTrue(Seen(4), "blow after blow");

            // the blow it was waiting for is turned aside and answered
            var hammer = new ScriptedInput().Add(14);
            for (int i = 0; i < 12; i++) hammer.Add(2, buttons: "P").Add(8);
            Fight(.75f, kage: hammer, phase: 1);
            _him.StartMove(guard.move);
            float health = _kage.health;
            bool answered = false;
            float his = _him.health;
            // until the answer lands on a Kage who goes on hammering, bent over in front of him
            for (int i = 0; i < 90 && _kage.health >= health; i++)
            {
                Step(1);
                answered |= _him.move == guard.move.counterAnswer;
                his = _him.health;
            }
            Assert.IsTrue(answered, "it turns the blow aside");
            Assert.AreEqual(_him.maxHealth, his, 1e-3f, "it cost him nothing");
            Assert.Less(_kage.health, health);
        }

        /// <summary>In a fight, with his whole kit: a Kage who runs in again and again meets the brace, one who hammers meets the counter-guard.</summary>
        [Test]
        public void HeUsesBothStances_OnAKageWhoRushesAndHammers()
        {
            var seen = new Dictionary<string, int>();
            for (int seed = 0; seed < 6; seed++)
            {
                var rush = new ScriptedInput();
                for (int i = 0; i < 40; i++) rush.Add(50, fwd: 1).Add(8, buttons: "P").Add(12).Add(8, buttons: "P").Add(12).Add(8, buttons: "S").Add(12).Add(60, fwd: -1);
                Fight(3f, new AIInputSource { level = .8f }, rush, seed, phase: 1);
                MoveDef last = null;
                Step(3000, () =>
                {
                    _kage.health = _kage.maxHealth;
                    _him.health = _him.maxHealth * .4f;
                    var move = _him.IsAttacking ? _him.move : null;
                    if (move != null && move != last) seen[move.id] = seen.TryGetValue(move.id, out int n) ? n + 1 : 1;
                    last = move;
                });
            }
            string all = string.Join(", ", seen.OrderByDescending(p => p.Value).Select(p => p.Key + " " + p.Value));
            Debug.Log("[Shiden] against a rush: " + all);
            foreach (string id in new[] { "shiden.brace", "shiden.braceThrust", "shiden.holdTheLine", "shiden.holdTheLinePunish" })
                Assert.IsTrue(seen.TryGetValue(id, out int n) && n >= 2, id + " in " + all);
        }

        // ---------------------------------------------------------------------------------------------- his two phases
        [Test]
        public void TheSecondPhase_GivesNoGround_AndBringsTheStorm()
        {
            var phases = BossCatalog.Get(Shiden.Id).phases;
            CollectionAssert.AreEquivalent(new[] { ShidenAbilities.YieldingPointId }, phases[0].abilities.Except(phases[1].abilities));
            CollectionAssert.AreEquivalent(new[] { ShidenAbilities.VanguardGuardId, ShidenAbilities.RaijinLanceId, ShidenAbilities.StormFurrowId, ShidenAbilities.ForkedBoltId, ShidenAbilities.VaultId,
                CloseQuarters.LastDrill },         // his longest string at arm's length (the owner's order of 2026-12-29)
                phases[1].abilities.Except(phases[0].abilities));
        }

        [Test]
        public void EachPhase_HasStringsOfItsOwn_AndTheSecondsAreLonger()
        {
            // without abilities, so that the strings show
            var him = CharacterCatalog.Get(Shiden.Id).Clone();
            him.abilities.Clear();
            var played = new[] { new HashSet<string>(), new HashSet<string>() };
            var linked = new int[2];
            for (int phase = 0; phase < 2; phase++)
            {
                var ai = new AIInputSource { level = .9f };
                var press = new ScriptedInput();
                for (int i = 0; i < 120; i++) press.Add(30).Add(30, buttons: "G");
                Fight(3f, ai, press, phase: phase, def: him);
                Step(7200, () =>
                {
                    _kage.health = _kage.maxHealth;
                    _him.health = _him.maxHealth;
                    if (ai.LastPattern != null) played[phase].Add(ai.LastPattern);
                });
                linked[phase] = ai.BlockContinuations;
            }
            string all = string.Join(", ", played[0]) + " | " + string.Join(", ", played[1]) + $" | {linked[0]} and {linked[1]} blows after a guarded one";
            Debug.Log("[Shiden] strings: " + all);
            CollectionAssert.IsSubsetOf(new[] { "probe", "centre", "fangs" }, played[0], all);
            CollectionAssert.IsSubsetOf(new[] { "drill", "high and low", "feint" }, played[1], all);
            CollectionAssert.IsEmpty(played[0].Intersect(new[] { "drill", "high and low", "feint" }), all);
            CollectionAssert.IsEmpty(played[1].Intersect(new[] { "probe", "centre", "reap" }), all);
            Assert.Greater(linked[1], linked[0] + 5, "in the second he doesn't stop at a guard: " + all);
        }

        // ---------------------------------------------------------------------------------------------- the lightning
        /// <summary>The wave leaves the point where it goes into the deck, and the shock breaks out round the same spot.</summary>
        [Test]
        public void TheWaveAndTheShock_StartWhereThePointGoesIn()
        {
            foreach (string id in new[] { ShidenAbilities.RaijinLanceId, ShidenAbilities.StormFurrowId })
            {
                Fight(7f, phase: 1);
                var move = Ability(id);
                _him.StartMove(move);
                Projectile wave = null;
                Vector2 from = default, point = default;
                Step(60, () =>
                {
                    if (wave != null || _context.Projectiles.Count == 0) return;
                    wave = _context.Projectiles[0];
                    from = wave.Position;
                    point = _him.rig.World(B.Sword, _him.BladeTipLocal);
                });
                Assert.IsNotNull(wave, id);
                Assert.Less(Mathf.Abs(from.x - point.x), .6f, $"{id}: the wave at {from}, the point at {point}");
                Assert.Less(point.y, .8f, id + ": the point is at the deck");
            }
            Fight(7f);
            var slam = Ability(ShidenAbilities.VanguardBreakId);
            _him.StartMove(slam);
            bool struck = false;
            Step(60, () =>
            {
                var shock = _context.Hazards.FirstOrDefault(h => h.Def.id == ShidenAbilities.ShockId);
                if (struck || shock == null || !shock.Struck) return;
                struck = true;
                Assert.Less(Mathf.Abs(shock.Centre.x - _him.rig.World(B.Sword, _him.BladeTipLocal).x), .35f, "the shock breaks out round the point");
            });
            Assert.IsTrue(struck);
        }

        // ---------------------------------------------------------------------------------------------- one button
        /// <summary>A Kage with his starting sword who walks in and presses nothing but Sword loses to him. Before he had moves of his own that Kage always won.</summary>
        [Test]
        public void PressingOnlyTheSwordButton_NoLongerBeatsHim()
        {
            int won = 0;
            const int Fights = 8;
            for (int seed = 0; seed < Fights; seed++)
            {
                Fight(3.6f, new AIInputSource { level = StageWorld.FoeLevel(Rules.StageWorldKind.SubBoss) }, new OnlySword(), 40 + seed);
                for (int i = 0; i < 60 * 120 && _kage.state != FState.KO && _him.state != FState.KO; i++) _loop.StepHeadless();
                if (_him.state == FState.KO) won++;
            }
            Debug.Log($"[Shiden] the sword button alone wins {won} of {Fights}");
            Assert.LessOrEqual(won, Fights / 4);
        }

        /// <summary>Walks up to him and swings: four cuts, a breath, four more.</summary>
        sealed class OnlySword : IInputSource
        {
            int _wait, _link;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                float dx = self.opponent.Pos.x - self.Pos.x;
                if (_wait > 0) { _wait--; return o; }
                if (Mathf.Abs(dx) > 1.15f) { _link = 0; o.dx = (int)Mathf.Sign(dx); return o; }
                o.s = true;
                _wait = ++_link % 4 == 0 ? 12 : 9;
                return o;
            }
        }

        // ---------------------------------------------------------------------------------------------- his own
        [Test]
        public void NoMoveOfHis_IsOneOfTheSpearFamilysOrOneOfKages_AndNothingThrows()
        {
            Fight(2f);
            var sets = new MoveSets();
            var others = new[] { WeaponFamilies.Spear, WeaponFamilies.Katana }.SelectMany(f => sets.Get(f).All).Where(m => m != null && m.hits.Count > 0).Select(m => m.id).ToList();
            CollectionAssert.IsEmpty(Set.Own.Select(m => m.id).Intersect(others));
            CollectionAssert.IsEmpty(Set.Own.Where(m => !m.id.StartsWith("shiden.")).Select(m => m.id));
            foreach (Btn b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                for (int fwd = -1; fwd <= 1; fwd++)
                    for (int dy = -1; dy <= 1; dy++)
                        Assert.IsFalse(Set.Select(b, fwd, dy, false, _him)?.isThrow ?? false, $"{b} {fwd} {dy}");
        }
    }
}
