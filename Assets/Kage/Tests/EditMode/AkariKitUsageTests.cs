using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari plays her designed kit (2026-12-06, owner: "most of the time the designed VFX skill of akari is not being used"): headless AI fights
    /// on a manual clock, one per phase, against a Kage who stands still and against a Kage driven by the shared AI. Each run counts what she
    /// starts: her signatures and style moves (the moves that carry her effects) against her plain fan normals.
    /// </summary>
    public class AkariKitUsageTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        /// <summary>A pressing player: walks in and mashes the light attack in reach, jumping in now and then.</summary>
        sealed class Masher : IInputSource
        {
            public Fighter target;
            int _t;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                _t++;
                if (target == null) return default;
                float dx = target.Pos.x - self.Pos.x;
                var i = new FrameInput();
                if (Mathf.Abs(dx) > 1.3f) i.dx = dx > 0 ? 1 : -1;
                else if (_t % 14 == 0) { if (_t % 3 == 0) i.k = true; else i.p = true; }
                if (_t % 240 == 0) i.jump = true;
                return i;
            }
        }

        enum Opp { Still, Ai, Masher }

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Akari.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, Fighter kage, Fighter akari) Fight(IInputSource akariIn, IInputSource kageIn, int seed)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("AkariKitUsage");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, akariIn);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-1.6f, 1f); kage.BeginFight();
            akari.ResetForRound(1.6f, -1f); akari.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, akari);
        }

        static readonly HashSet<string> Signatures = new(AkariFight.PhaseISignatures.Concat(AkariFight.PhaseIISignatures).Concat(AkariFight.PhaseIIISignatures));
        /// <summary>Her style moves and her fan arts (2026-12-21): designed moves of her kit with their own tells, cues and hanafubuki passes, not plain fan normals.</summary>
        static readonly HashSet<string> StyleMoves = new(AkariFight.StyleIds.Concat(AkariFight.FanArtIds));

        sealed class Usage
        {
            public int phase, frames, sig, style, normal;
            public readonly HashSet<string> sigsSeen = new();
            public readonly Dictionary<string, int> counts = new();
            public float SigPerMinute => sig * 3600f / Mathf.Max(1, frames);
            public float KitShare => (sig + style) / (float)Mathf.Max(1, sig + style + normal);
        }

        /// <summary>One phase of her AI for <paramref name="seconds"/>: what she starts (ids of abilities, by the move the ability starts).</summary>
        Usage Run(int phase, Opp opp, int seconds, int seed)
        {
            var ai = new AIInputSource { level = 0.8f };
            var masher = new Masher();
            IInputSource kageIn = opp switch { Opp.Ai => new AIInputSource { level = 0.6f }, Opp.Masher => masher, _ => new StandStill() };
            var (loop, kage, akari) = Fight(ai, kageIn, seed);
            masher.target = akari;
            float[] hp = { 0.95f, 0.6f, 0.28f, 0.1f };
            akari.health = akari.maxHealth * hp[phase];
            akari.Phases.JumpTo(phase);
            // an ability's move carries the ability's id (its phase variants too)
            var byMove = new Dictionary<string, string>();
            foreach (var id in AkariFight.AllAbilityIds) byMove[id] = id;
            var u = new Usage { phase = phase };
            MoveDef last = null;
            int lastFrame = -1;
            for (int f = 0; f < 60 * seconds; f++)
            {
                loop.StepHeadless();
                kage.health = kage.maxHealth;
                // her health stays in the phase's band; small drops stay, so her style still sees the blows that land on her
                if (akari.health < akari.maxHealth * (hp[phase] - 0.04f)) akari.health = akari.maxHealth * hp[phase];
                u.frames++;
                if (!akari.IsAttacking || akari.move == null) { last = null; continue; }
                bool started = akari.move != last || akari.moveFrame < lastFrame;
                last = akari.move; lastFrame = akari.moveFrame;
                if (!started || !byMove.TryGetValue(akari.move.id, out var aid)) continue;
                u.counts[aid] = u.counts.TryGetValue(aid, out var n) ? n + 1 : 1;
                if (Signatures.Contains(aid)) { u.sig++; u.sigsSeen.Add(aid); }
                else if (StyleMoves.Contains(aid)) u.style++;
                else u.normal++;
            }
            Assert.AreEqual(phase, akari.Phases.Index, "the phase held");
            return u;
        }

        static string Report(Usage u, string who) =>
            $"phase {u.phase + 1} vs {who}: signatures {u.sig} ({u.SigPerMinute:0.0}/min, {u.sigsSeen.Count} kinds), style and fan arts {u.style}, fan normals {u.normal}; kit share {u.KitShare:P0}\n   "
            + string.Join(", ", u.counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key.Replace("akari.", "") + " " + kv.Value));

        [Test]
        public void She_plays_her_signatures_often_in_every_phase()
        {
            var report = new List<string>();
            var fails = new List<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                foreach (var opp in new[] { Opp.Still, Opp.Ai, Opp.Masher })
                {
                    // one fight against a masher says little: its count goes from 10 to 22. So the mean of four, of which 13 a minute is the least
                    var fights = Enumerable.Range(0, opp == Opp.Masher ? 4 : 1).Select(i => Run(phase, opp, 60, 1000 + phase * 7 + (int)opp + 100 * i)).ToList();
                    var u = fights[0];
                    float often = fights.Average(f => f.SigPerMinute);
                    string who = opp switch { Opp.Ai => "an AI Kage", Opp.Masher => "a mashing Kage", _ => "a still Kage" };
                    report.Add(Report(u, who));
                    if (often < (opp == Opp.Masher ? 13f : 15f)) fails.Add($"phase {phase + 1} vs {who}: only {often:0.0} signatures a minute");
                    if (u.KitShare < 0.6f) fails.Add($"phase {phase + 1} vs {who}: signatures and style moves are only {u.KitShare:P0} of what she plays");
                }
            }
            TestContext.WriteLine(string.Join("\n", report));
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/akari-kit-usage.txt"), string.Join("\n", report));
            Assert.IsEmpty(fails, string.Join("\n", fails) + "\n\n" + string.Join("\n", report));
        }

        [Test]
        public void She_is_a_harder_fight_than_Raikon_on_every_knob()
        {
            var a = CharacterCatalog.Get(Akari.Id);
            var r = CharacterCatalog.Get(Raikon.Id);
            Assert.GreaterOrEqual(a.MaxHealth(), r.MaxHealth() * 1.4f, "half again his health, near enough");
            Assert.Greater(a.MaxHealth() / (1f - a.defense), r.MaxHealth() / (1f - r.defense), "more to chew through after defence");
            Assert.Greater(a.defense, r.defense);
            Assert.Greater(a.damageMul, r.damageMul);
            Assert.Greater(a.aiSkill, r.aiSkill);
            var ab = BossCatalog.Get(Akari.Id);
            var rb = BossCatalog.Get(Raikon.Id);
            for (int i = 0; i < 3; i++)
            {
                Assert.Greater(a.damageMul * ab.phases[i].damageMul, r.damageMul * rb.phases[i].damageMul, $"phase {i + 1} hits harder");
                Assert.Less(ab.phases[i].cooldownMul, rb.phases[i].cooldownMul, $"phase {i + 1} cools down faster");
            }
        }

        [Test]
        public void Every_cue_a_move_of_hers_authors_plays_while_the_move_runs()
        {
            AkariFight.Register();
            var missing = new List<string>();
            int moves = 0;
            foreach (var m in AkariFight.AllMoves.ToArray())
            {
                var (loop, kage, akari) = Fight(new StandStill(), new StandStill(), 4242);
                akari.health = akari.maxHealth * 0.28f;
                akari.Phases.JumpTo(2);
                var played = new List<(MoveDef move, string cue)>();
                var reached = new Dictionary<MoveDef, int>();
                CueObserver obs = (string id, Vector2 pos, in CueArgs a) =>
                {
                    if (a.owner == akari && akari.move != null) played.Add((akari.move, id));
                };
                EffectCues.Played += obs;
                try
                {
                    akari.QueueForcedMove(m);
                    for (int f = 0; f < 600; f++)
                    {
                        loop.StepHeadless();
                        kage.health = kage.maxHealth; akari.health = akari.maxHealth * 0.28f;
                        if (akari.IsAttacking) reached[akari.move] = Mathf.Max(reached.TryGetValue(akari.move, out var r) ? r : -1, akari.moveFrame);
                        if (f > 4 && !akari.IsAttacking && akari.ForcedMove == null) break;
                    }
                }
                finally { EffectCues.Played -= obs; }
                if (!reached.ContainsKey(m)) { missing.Add(m.id + " never ran"); continue; }
                moves++;
                foreach (var (ran, upTo) in reached)
                {
                    var expect = ran.cues.Where(c => c.frame <= upTo).GroupBy(c => c.cue).ToDictionary(g => g.Key, g => g.Count());
                    var got = played.Where(p => p.move == ran).GroupBy(p => p.cue).ToDictionary(g => g.Key, g => g.Count());
                    foreach (var (cue, n) in expect)
                    {
                        int g = got.TryGetValue(cue, out var k) ? k : 0;
                        if (g < n) missing.Add($"{ran.id}: {cue} played {g} of {n} (frames {string.Join(",", ran.cues.Where(c => c.cue == cue).Select(c => c.frame))}; reached f{upTo})");
                    }
                }
            }
            Assert.Greater(moves, 40, "her whole kit");
            Assert.IsEmpty(missing, "cues that never played:\n" + string.Join("\n", missing));
        }

        /// <summary>
        /// How the two tests above stand over many seeds, because any change to her fight moves the one seed they play. Written to Logs/akari-kit.txt. On 2026-12-24
        /// a masher saw the whole kit in 12, 12 and 11 of 12 fights of phases I to III when she didn't read him, and in 12, 11 and 9 when she did.
        /// </summary>
        [Test, Explicit("a measurement: 36 fights of 90 s"), Timeout(600000)]
        public void Coverage_against_a_masher_over_many_seeds()
        {
            var b = BossCatalog.Get(Akari.Id);
            var lines = new List<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                var want = b.phases[phase].abilities.Where(Signatures.Contains).ToArray();
                var runs = Enumerable.Range(0, 12).Select(i => Run(phase, Opp.Masher, 90, 2001 + i)).ToList();
                lines.Add($"phase {phase + 1}: all {want.Length} seen in {runs.Count(u => want.All(u.sigsSeen.Contains))} of 12, {runs.Average(u => want.Count(u.sigsSeen.Contains)):0.0} on average; " +
                          $"{runs.Average(u => u.SigPerMinute):0.0} signatures a minute (least {runs.Min(u => u.SigPerMinute):0.0}), kit share {runs.Average(u => u.KitShare):P0}");
            }
            System.IO.File.WriteAllLines("Logs/akari-kit.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }

        [Test]
        public void Every_phase_shows_every_signature_it_enables_within_a_minute_and_a_half()
        {
            var b = BossCatalog.Get(Akari.Id);
            var report = new List<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                var want = b.phases[phase].abilities.Where(Signatures.Contains).ToArray();
                foreach (var opp in new[] { Opp.Still, Opp.Masher })
                {
                    // One seeded fight per case. Against the Masher, phase II shows every signature within 90 s in 13 of 16 seeds
                    // (1998-2013, measured 2026-12-13 after the health retune; Aerial Dive in 15 of 16), so the base moved from 2000
                    // to 2001 when seed 2007 became a miss (owner's choice). Any change to her fight can move a case onto a miss.
                    var u = Run(phase, opp, 90, 2001 + phase * 5 + (int)opp);
                    var unseen = want.Where(id => !u.sigsSeen.Contains(id)).ToArray();
                    report.Add($"phase {phase + 1} vs {opp}: {want.Length - unseen.Length}/{want.Length}" + (unseen.Length > 0 ? " — never: " + string.Join(", ", unseen) : ""));
                }
            }
            TestContext.WriteLine(string.Join("\n", report));
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/akari-kit-coverage.txt"), string.Join("\n", report));
            Assert.IsTrue(report.All(r => !r.Contains("never")), string.Join("\n", report));
        }
    }
}
