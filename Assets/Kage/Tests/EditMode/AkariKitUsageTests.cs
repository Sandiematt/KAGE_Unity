using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari shows what she has (2026-12-06, owner: "most of the time the designed VFX skill of akari is not being used"): headless AI fights on a manual clock, one for each phase, against a Kage
    /// who stands still, one driven by the shared AI and one who mashes. Each run counts what she starts.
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

        /// <summary>What she shows: everything of a phase but the neat touches between, which come up by the dozen anyway.</summary>
        static readonly HashSet<string> Signatures = new(AkariFight.AllAbilityIds.Except(new[]
        {
            // quick hands, and what only answers something he does
            AkariFight.IronSnapId, AkariFight.AnkleSweepId, AkariFight.WeaveSnapId, AkariFight.IronBridgeId, AkariFight.SakuraReversalId, AkariFight.RingRepulseId, AkariFight.BackflipVolleyId,
            AkariFight.SkyStepVaultId,
        }));

        sealed class Usage
        {
            public int phase, frames, sig, touch;
            public readonly HashSet<string> sigsSeen = new();
            public readonly Dictionary<string, int> counts = new();
            public float SigPerMinute => sig * 3600f / Mathf.Max(1, frames);
        }

        /// <summary>One phase of her AI for <paramref name="seconds"/>: what she starts (ids of abilities, by the move the ability starts).</summary>
        Usage Run(int phase, Opp opp, int seconds, int seed)
        {
            var ai = new AIInputSource { level = 0.8f };
            var masher = new Masher();
            IInputSource kageIn = opp switch { Opp.Ai => new AIInputSource { level = 0.6f }, Opp.Masher => masher, _ => new StandStill() };
            var (loop, kage, akari) = Fight(ai, kageIn, seed);
            masher.target = akari;
            float[] hp = { 0.95f, 0.7f, 0.3f };
            akari.health = akari.maxHealth * hp[phase];
            akari.Phases.JumpTo(phase);
            // an ability's move carries the ability's id, and the demon's drawing of it that and a word more
            var byMove = new Dictionary<string, string>();
            foreach (var id in AkariFight.AllAbilityIds) byMove[id] = byMove[id + ".demon"] = id;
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
                else u.touch++;
            }
            Assert.AreEqual(phase, akari.Phases.Index, "the phase held");
            return u;
        }

        static string Report(Usage u, string who) =>
            $"phase {u.phase + 1} vs {who}: signatures {u.sig} ({u.SigPerMinute:0.0}/min, {u.sigsSeen.Count} kinds), touches {u.touch}\n   "
            + string.Join(", ", u.counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key.Replace("akari.", "") + " " + kv.Value));

        [Test]
        public void She_is_never_idle_and_shows_what_she_has_in_every_phase()
        {
            var report = new List<string>();
            var fails = new List<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                foreach (var opp in new[] { Opp.Still, Opp.Ai, Opp.Masher })
                {
                    // one fight against a masher says little, so the mean of four
                    var fights = Enumerable.Range(0, opp == Opp.Masher ? 4 : 1).Select(i => Run(phase, opp, 60, 1000 + phase * 7 + (int)opp + 100 * i)).ToList();
                    var u = fights[0];
                    float often = fights.Average(f => f.SigPerMinute), blows = fights.Average(f => (f.sig + f.touch) * 3600f / f.frames);
                    string who = opp switch { Opp.Ai => "an AI Kage", Opp.Masher => "a mashing Kage", _ => "a still Kage" };
                    report.Add(Report(u, who));
                    // she never waits but for the breath after a chain. The demon makes the fewest moves, and the longest
                    // one who fights back takes a part of her time: she reels, or waits behind her guard
                    if (often < (opp == Opp.Still ? 15f : 11f)) fails.Add($"phase {phase + 1} vs {who}: only {often:0.0} signatures a minute");
                    if (blows < (opp == Opp.Still ? 33f : 20f)) fails.Add($"phase {phase + 1} vs {who}: only {blows:0.0} moves a minute");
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
        public void Every_blow_of_hers_is_told_and_seen_in_the_colour_of_what_it_does()
        {
            AkariFight.Register();
            var missing = new List<string>();
            int moves = 0;
            foreach (var m in AkariFight.AllMoves.ToArray())
            {
                var (loop, kage, akari) = Fight(new StandStill(), new StandStill(), 4242);
                akari.health = akari.maxHealth * 0.28f;
                akari.Phases.JumpTo(2);
                loop.StepHeadless();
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
                    for (int f = 0; f < 900; f++)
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
                    foreach (var tone in new[] { RingTone.Gold, RingTone.Crimson })
                        foreach (var cue in new[] { RingCue.Tell, RingCue.Strike })
                        {
                            int want = ran.hits.Count(w => w.from <= upTo && w.level == HitLevel.Unblockable == (tone == RingTone.Crimson)), got = played.Count(p => p.move == ran && p.cue == AkariRings.Cue(cue, tone));
                            if (got < want) missing.Add($"{ran.id}: {cue} {tone} played {got} of {want}; reached f{upTo}");
                        }
            }
            Assert.AreEqual(AkariFight.AllMoves.Count, moves, "her whole kit");
            Assert.IsEmpty(missing, "cues that never played:\n" + string.Join("\n", missing));
        }

        /// <summary>How the two tests above stand over many seeds, because any change to her fight moves the one seed they play. Written to Logs/akari-kit.txt.</summary>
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
                          $"{runs.Average(u => u.SigPerMinute):0.0} signatures a minute (least {runs.Min(u => u.SigPerMinute):0.0})");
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
                    // one seeded fight for each case; Coverage_against_a_masher_over_many_seeds says how it stands over many
                    var u = Run(phase, opp, 90, 2001 + phase * 5 + (int)opp);
                    var unseen = want.Where(id => !u.sigsSeen.Contains(id)).ToArray();
                    // a masher in front of the demon stands nearer than the star and the heart ask for (1.0 and 1.2 m), and in ninety seconds she shows him seven or eight of the ten (Coverage..., 12 fights)
                    bool fewer = unseen.Length <= (phase == 2 && opp == Opp.Masher ? 3 : 0);
                    report.Add($"phase {phase + 1} vs {opp}: {want.Length - unseen.Length}/{want.Length}" + (unseen.Length > 0 ? (fewer ? " without " : " — never: ") + string.Join(", ", unseen) : ""));
                }
            }
            TestContext.WriteLine(string.Join("\n", report));
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/akari-kit-coverage.txt"), string.Join("\n", report));
            Assert.IsTrue(report.All(r => !r.Contains("never")), string.Join("\n", report));
        }
    }
}
