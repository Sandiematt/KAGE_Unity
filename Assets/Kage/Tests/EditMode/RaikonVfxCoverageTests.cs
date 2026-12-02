using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Every effect of Raikon's shows in every fight (2026-12-01, owner: "some of the VFX is being missed … all VFX in this BOSS"). Two halves:
    /// <list type="bullet">
    /// <item>Every cue a move of his authors plays while the move runs, frame 0 included. A move's first update never passed frame 0, so the
    /// Afterimage Feint decoy (cue and hazard), the Final Overload's dim and cloud, the blink links' eye flash and five more never played.</item>
    /// <item>Every phase plays every ability it enables (<see cref="PhaseDef.showWholeKit"/>), so their effects come up even when Kage never spams,
    /// jumps or strings four blows, and even when he stays in close.</item>
    /// </list>
    /// Headless fights on a manual clock: the cues are observed through <see cref="EffectCues.Played"/>, which fires before the drawing is gated off.
    /// </summary>
    public class RaikonVfxCoverageTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Raikon.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter raikon) Fight(float kageX, float raikonX, IInputSource raikonIn)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("RaikonVfxCoverage");
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, raikonIn);
            var ctx = b.Build();
            ctx.Begin();
            float toRaikon = Mathf.Sign(raikonX - kageX);
            kage.ResetForRound(kageX, toRaikon); kage.BeginFight();
            raikon.ResetForRound(raikonX, -toRaikon); raikon.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, raikon);
        }

        static IEnumerable<MoveDef> HisMoves()
        {
            Raikon.Def();
            foreach (var fi in typeof(RaikonAscendant).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (fi.FieldType == typeof(MoveDef) && fi.GetValue(null) is MoveDef m) yield return m;
        }

        // ================================================================ every cue of every move

        [Test]
        public void Every_cue_a_move_of_his_authors_plays_while_the_move_runs_frame_0_included()
        {
            var missing = new List<string>();
            int moves = 0;
            foreach (var m in HisMoves())
            {
                var (loop, _, kage, raikon) = Fight(-1.5f, 1.5f, new StandStill());
                raikon.Phases.JumpTo(2);
                var played = new List<(MoveDef move, string cue)>();
                var reached = new Dictionary<MoveDef, int>();
                CueObserver obs = (string id, Vector2 pos, in CueArgs a) =>
                {
                    if (a.owner == raikon && raikon.move != null) played.Add((raikon.move, id));
                };
                EffectCues.Played += obs;
                try
                {
                    raikon.QueueForcedMove(m);
                    for (int f = 0; f < 420; f++)
                    {
                        loop.StepHeadless();
                        kage.health = kage.maxHealth; raikon.health = raikon.maxHealth * 0.3f;
                        if (raikon.IsAttacking) reached[raikon.move] = Mathf.Max(reached.TryGetValue(raikon.move, out var r) ? r : -1, raikon.moveFrame);
                        if (f > 4 && !raikon.IsAttacking && raikon.ForcedMove == null) break;
                    }
                }
                finally { EffectCues.Played -= obs; }
                Assert.IsTrue(reached.ContainsKey(m), m.id + " ran");
                moves++;
                foreach (var (ran, upTo) in reached)
                {
                    // every authored cue up to the last frame the move reached, as many times as it is authored
                    var expect = ran.cues.Where(c => c.frame <= upTo).GroupBy(c => c.cue).ToDictionary(g => g.Key, g => g.Count());
                    var got = played.Where(p => p.move == ran).GroupBy(p => p.cue).ToDictionary(g => g.Key, g => g.Count());
                    foreach (var (cue, n) in expect)
                    {
                        int g = got.TryGetValue(cue, out var k) ? k : 0;
                        if (g < n) missing.Add($"{ran.id}: {cue} played {g} of {n} (frames {string.Join(",", ran.cues.Where(c => c.cue == cue).Select(c => c.frame))}; reached f{upTo})");
                    }
                }
            }
            Assert.Greater(moves, 30, "the whole kit, the expansion and the phase shifts");
            Assert.IsEmpty(missing, "cues that never played:\n" + string.Join("\n", missing));
        }

        [Test]
        public void Afterimage_Feint_stands_its_decoy_on_its_first_frame()
        {
            var (loop, ctx, _, raikon) = Fight(-1.5f, 1.5f, new StandStill());
            raikon.QueueForcedMove(RaikonAscendant.AfterimageFeint);
            loop.StepHeadless();
            loop.StepHeadless();
            Assert.AreEqual(RaikonAscendant.AfterimageFeint, raikon.move);
            Assert.IsTrue(ctx.Hazards.Any(h => h.Def == RaikonAscendant.DecoyPop), "the decoy's hazard is authored on frame 0 and stands at once");
        }

        // ================================================================ every ability of every phase

        [Test]
        public void His_phases_show_their_whole_kit()
        {
            var b = RaikonAscendant.Boss();
            Assert.IsTrue(b.phases.All(p => p.showWholeKit), "every phase plays every ability it enables");
        }

        [Test]
        public void Every_phase_plays_every_ability_it_enables_against_a_foe_who_never_attacks_or_jumps()
        {
            var ai = new AIInputSource();
            var (loop, _, kage, raikon) = Fight(-1.0f, 1.0f, ai);
            Assert.IsNotNull(ai.profile, "Raikon decides with the boss profile");
            var b = RaikonAscendant.Boss();
            float[] health = { 0.95f, 0.6f, 0.3f };       // inside each phase's band, so the phase holds
            var report = new List<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                raikon.Phases.JumpTo(phase);
                var want = b.phases[phase].abilities;
                int frames = 0, near = 0, mid = 0, far = 0, kageDown = 0, attacking = 0;
                const int Limit = 60 * 90;                   // a minute and a half of one phase at most
                for (; frames < Limit; frames++)
                {
                    loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    raikon.health = raikon.maxHealth * health[phase];
                    float d = Mathf.Abs(kage.Pos.x - raikon.Pos.x);
                    if (d < 1.5f) near++; else if (d < 3f) mid++; else far++;
                    if (kage.IsDown || kage.state is FState.Launched or FState.Hitstun) kageDown++;
                    if (raikon.IsAttacking) attacking++;
                    if (want.All(raikon.AbilitySeen)) break;
                }
                var unseen = want.Where(id => !raikon.AbilitySeen(id)).ToArray();
                float n = Mathf.Max(1, frames);
                report.Add($"phase {phase + 1}: {want.Length - unseen.Length}/{want.Length} in {frames / 60f:0.0} s" + (unseen.Length > 0 ? " — never: " + string.Join(", ", unseen) : "")
                    + $" [distance <1.5 m {near / n:P0}, 1.5–3 m {mid / n:P0}, >3 m {far / n:P0}; Kage down or in hit-stun {kageDown / n:P0}; Raikon attacking {attacking / n:P0}]");
                Assert.AreEqual(phase, raikon.Phases.Index, "the phase held");
            }
            TestContext.WriteLine(string.Join("\n", report));
            Assert.IsTrue(report.All(r => !r.Contains("never")), string.Join("\n", report));
        }

        [Test]
        public void A_phase_that_does_not_show_its_whole_kit_keeps_its_reactions_as_reactions()
        {
            var ai = new AIInputSource();
            var (loop, _, kage, raikon) = Fight(-1.0f, 1.0f, ai);
            raikon.Phases.JumpTo(1);
            var phase = raikon.Phases.Current;
            phase.showWholeKit = false;
            try
            {
                for (int f = 0; f < 60 * 30; f++)
                {
                    loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    raikon.health = raikon.maxHealth * 0.6f;
                }
                Assert.IsFalse(raikon.AbilitySeen(RaikonAscendant.SkySplitterId), "the anti-air only answers a jump: Kage never jumped");
                Assert.IsFalse(raikon.AbilitySeen(RaikonAscendant.IronGuardId), "the guard only answers spam: Kage never attacked");
            }
            finally { phase.showWholeKit = true; }
        }
    }
}
