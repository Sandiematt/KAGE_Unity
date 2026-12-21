using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's fan arts (AkariFight.FanArts.cs, the 2026-12-21 combat pass): Skyward Bloom, Spring Gale, the Hazy Moon and the Peony Wheel. They
    /// register as her abilities, join her phases where they should, carry a tell and a punish window with damage in line with her kit, land from the
    /// middle of their bands, and her AI really plays each one in the phase that brings it.
    /// </summary>
    public class AkariMoveSetTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        /// <summary>Holds his guard, standing or crouching, and never moves.</summary>
        sealed class Guarding : IInputSource
        {
            readonly bool _low;
            public Guarding(bool low) { _low = low; }
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new FrameInput { guard = true, dy = _low ? -1 : 0 };
        }

        /// <summary>A pressing player: walks in and mashes in reach (as AkariKitUsageTests').</summary>
        sealed class Masher : IInputSource
        {
            int _t;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                _t++;
                var foe = self.opponent;
                if (foe == null) return default;
                float dx = foe.Pos.x - self.Pos.x;
                var i = new FrameInput();
                if (Mathf.Abs(dx) > 1.3f) i.dx = dx > 0 ? 1 : -1;
                else if (_t % 14 == 0) { if (_t % 3 == 0) i.k = true; else i.p = true; }
                return i;
            }
        }

        /// <summary>A turtle: walks in close (1.3 m) and holds his guard there, standing, a crouch now and then.</summary>
        sealed class Turtle : IInputSource
        {
            int _t;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                _t++;
                var foe = self.opponent;
                if (foe == null) return default;
                float dx = foe.Pos.x - self.Pos.x, d = Mathf.Abs(dx);
                if (d > 1.3f) return new FrameInput { dx = dx > 0 ? 1 : -1 };
                return new FrameInput { guard = true, dy = (_t / 90) % 3 == 2 ? -1 : 0 };
            }
        }

        /// <summary>A jumper: keeps two to three metres off and jumps every 50 frames.</summary>
        sealed class Hopper : IInputSource
        {
            int _t;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                _t++;
                var foe = self.opponent;
                if (foe == null) return default;
                float dx = foe.Pos.x - self.Pos.x, d = Mathf.Abs(dx);
                var i = new FrameInput();
                if (d > 3f) i.dx = dx > 0 ? 1 : -1;
                else if (d < 2f) i.dx = dx > 0 ? -1 : 1;
                if (_t % 50 == 0) i.jump = true;
                return i;
            }
        }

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

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter akari) Fight(float gap, int phase, IInputSource hers, IInputSource his, int seed)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("AkariMoveSet");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, his);
            var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, hers);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-gap * 0.5f, 1f); kage.BeginFight();
            akari.ResetForRound(gap * 0.5f, -1f); akari.BeginFight();
            kage.maxHealth = kage.health = 1e6f;
            akari.health = akari.maxHealth * Hp[phase];
            akari.Phases.JumpTo(phase);
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, akari);
        }

        static readonly float[] Hp = { 0.95f, 0.6f, 0.28f, 0.1f };
        static readonly string[] Melee = { AkariFight.SpringGaleId, AkariFight.HazyMoonId, AkariFight.PeonyWheelId };

        // ================================================================ data

        [Test]
        public void Fan_arts_register_and_each_phase_enables_its_own()
        {
            var def = CharacterCatalog.Get(Akari.Id);
            var b = BossCatalog.Get(Akari.Id);
            Assert.AreEqual(4, AkariFight.FanArtIds.Count(), "four new moves");
            foreach (var id in AkariFight.FanArtIds)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a?.move, id);
                Assert.IsFalse(a.when(null, null), id + ": the shared AI never picks it; her style presses it");
                CollectionAssert.Contains(def.abilities, id);
                Assert.Greater(a.cooldownFrames, 0, id + " has a cooldown");
                CollectionAssert.Contains(AkariFight.AllMoves, a.move, id + " is one of her moves");
            }
            CollectionAssert.IsSubsetOf(AkariFight.FanArtsI, b.phases[0].abilities);
            foreach (var id in AkariFight.FanArtsII) { CollectionAssert.DoesNotContain(b.phases[0].abilities, id); CollectionAssert.Contains(b.phases[1].abilities, id); }
            foreach (var id in AkariFight.FanArtsIII) { CollectionAssert.DoesNotContain(b.phases[1].abilities, id); CollectionAssert.Contains(b.phases[2].abilities, id); }
            CollectionAssert.IsSubsetOf(AkariFight.FanArtIds.ToArray(), b.phases[3].abilities, "the Requiem keeps them all");
            var moves = AkariStyle.Moves;
            foreach (var id in new[] { AkariFight.SkywardBloomId, AkariFight.SpringGaleId, AkariFight.HazyMoonId, AkariFight.HazyMoonHighId, AkariFight.HazyMoonLowId, AkariFight.PeonyWheelId })
                CollectionAssert.Contains(moves, id, id + " is a move her style may play");
        }

        [Test]
        public void Each_fan_art_has_a_tell_a_punish_window_and_damage_in_line_with_her_kit()
        {
            AkariFight.Register();
            int lightest = AkariFight.Dmg(3), heaviest = AkariFight.Dmg(15), comboCap = AkariFight.Dmg(30);
            var cut = new Dictionary<MoveDef, int>
            {
                // the frames before the first blow, counted from the press (the Hazy Moon's endings follow its feint)
                [AkariFight.SpringGale] = 0, [AkariFight.HazyMoonHigh] = AkariFight.HazyMoonFeint, [AkariFight.HazyMoonLow] = AkariFight.HazyMoonFeint,
                [AkariFight.PeonyWheel] = 0,
            };
            var tells = new HashSet<string> { AkariFight.GemCue, AkariFight.GemNearCue, AkariFight.ArcHighCue };
            foreach (var (m, lead) in cut)
            {
                var first = m.hits.OrderBy(w => w.from).First();
                int last = m.hits.Max(w => w.to);
                Assert.GreaterOrEqual(first.from + lead, 18, m.id + ": a wind-up he can see (18 frames or more)");
                Assert.IsTrue(m.cues.Any(c => c.frame < first.from && tells.Contains(c.cue)) || (lead > 0 && AkariFight.HazyMoon.cues.Any(c => tells.Contains(c.cue))),
                    m.id + ": a tell cue before the blow");
                Assert.GreaterOrEqual(m.total - last, 18, m.id + ": a recovery he can punish");
                foreach (var w in m.hits)
                {
                    Assert.IsTrue(w.fixedDamage, m.id);
                    Assert.That(w.dmg, Is.InRange(lightest, heaviest), m.id + " window damage");
                }
                Assert.LessOrEqual(m.hits.Sum(w => w.dmg), comboCap, m.id + ": no more than Thousand Cuts in all");
            }
            // the mix-up: one feint, two endings that cut on the same frame, one over a crouching guard and one under a standing one
            Assert.AreEqual(HitLevel.Overhead, AkariFight.HazyMoonHigh.hits.Single().level);
            Assert.AreEqual(HitLevel.Low, AkariFight.HazyMoonLow.hits.Single().level);
            Assert.AreEqual(AkariFight.HazyMoonHigh.hits[0].from, AkariFight.HazyMoonLow.hits[0].from, "both endings cut on the same beat");
            CollectionAssert.AreNotEquivalent(AkariFight.HazyMoonHigh.cues.Select(c => c.cue).ToArray(), AkariFight.HazyMoonLow.cues.Select(c => c.cue).ToArray(),
                "each ending has a cue of its own");
            Assert.IsTrue(AkariFight.HazyMoonHigh.hits.Concat(AkariFight.HazyMoonLow.hits).All(w => !w.unguardable), "both are guardable: it is a guess, not a gift");
            // the Peony Wheel's low is delayed after its two mids, with its own glint between
            var wheel = AkariFight.PeonyWheel.hits.OrderBy(w => w.from).ToArray();
            Assert.AreEqual(HitLevel.Low, wheel[2].level);
            Assert.GreaterOrEqual(wheel[2].from - wheel[1].to, 8, "the low comes after a beat");
            Assert.IsTrue(AkariFight.PeonyWheel.cues.Any(c => c.cue == AkariFight.GemNearCue && c.frame > wheel[1].to && c.frame < wheel[2].from), "a glint warns of the low");
            // Skyward Bloom: thrown on its wind-up, a launcher in line with her blade, and she stays open until it is home
            Assert.AreEqual(AkariFight.SkywardWindup, AkariFight.SkywardBloom.steps.Min(s => s.frame));
            Assert.That(AkariFight.Kite.hit.dmg, Is.InRange(lightest, heaviest));
            Assert.IsTrue(AkariFight.Kite.hit.launch && AkariFight.Kite.hit.fixedDamage);
            Assert.GreaterOrEqual(AkariFight.SkywardBloom.total - AkariFight.SkywardWindup, 40, "open while the blade is out");
        }

        // ================================================================ reach

        /// <summary>Presses <paramref name="id"/> in phase III with a still Kage <paramref name="d"/> metres off: her windows that hit or were guarded.</summary>
        HashSet<string> Probe(string id, float d, IInputSource his = null, int seed = 2718)
        {
            var def = CharacterCatalog.Get(Akari.Id);
            int slot = def.abilities.IndexOf(id) + 1;
            var (loop, ctx, kage, akari) = Fight(d, 2, new ScriptedInput().Add(2).Add(1, ability: slot).Add(600), his ?? new StandStill(), seed);
            var landed = new HashSet<string>();
            void On(CombatEvent e)
            {
                if (e.Source == akari && e.Target == kage && (e.Type == CombatEventType.Hit || e.Type == CombatEventType.Blocked)) landed.Add(e.MoveId + "#" + e.Window);
            }
            ctx.Events.Published += On;
            bool started = false;
            int idle = 0;
            for (int i = 0; i < 900 && idle < 30; i++)
            {
                loop.StepHeadless();
                started |= akari.IsAttacking;
                idle = started && !akari.IsAttacking ? idle + 1 : 0;
            }
            ctx.Events.Published -= On;
            Assert.IsTrue(started, id + " started");
            return landed;
        }

        [Test]
        public void Every_blow_of_each_melee_fan_art_lands_from_the_middle_of_its_band()
        {
            var bad = new List<string>();
            foreach (var id in Melee)
            {
                var a = AbilityCatalog.Get(id);
                float mid = Mathf.Max(0.6f, Mathf.Lerp(a.range.x, a.range.y, 0.5f));
                int windows = id == AkariFight.HazyMoonId ? 1 : a.move.hits.Count;
                var got = Probe(id, mid);
                if (got.Count < windows) bad.Add($"{id}: {got.Count} of {windows} from {mid:0.00} m ({string.Join(", ", got)})");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Skyward_Bloom_cuts_a_Kage_in_the_air_and_comes_home()
        {
            var def = CharacterCatalog.Get(Akari.Id);
            int slot = def.abilities.IndexOf(AkariFight.SkywardBloomId) + 1;
            var (loop, ctx, kage, akari) = Fight(3.2f, 0, new ScriptedInput().Add(2).Add(1, ability: slot).Add(600), new StandStill(), 4040);
            var hits = new List<string>();
            ctx.Events.Published += e => { if (e.Source == akari && e.Target == kage && e.Type == CombatEventType.Hit) hits.Add(e.MoveId); };
            bool thrown = false;
            for (int i = 0; i < 160; i++)
            {
                // he hangs at the top of a jump, 1.6 m up, until the blade has passed
                if (hits.Count == 0) { kage.rb.position = new Vector2(kage.rb.position.x, 1.6f); kage.rb.linearVelocity = Vector2.zero; }
                loop.StepHeadless();
                thrown |= ctx.Projectiles.Any(p => p.Def == AkariFight.Kite);
            }
            Assert.IsTrue(thrown, "the blade flew");
            CollectionAssert.Contains(hits, AkariFight.SkywardBloomId, "it cut him in the air: " + string.Join(", ", hits));
            Assert.IsFalse(ctx.Projectiles.Any(p => p.Def == AkariFight.Kite), "caught, or gone with her move");
            Assert.IsFalse(akari.IsAttacking && akari.move == AkariFight.SkywardBloom, "her recovery ran out");
        }

        [Test]
        public void Hazy_Moon_shows_both_endings_and_leans_against_the_guard_he_holds()
        {
            int Count(bool lowGuard, out int moons)
            {
                int roots = 0;
                moons = 0;
                for (int seed = 0; seed < 30; seed++)
                {
                    var (loop, _, _, akari) = Fight(1.2f, 1, new ScriptedInput(), new Guarding(lowGuard), 900 + seed);
                    akari.QueueForcedMove(AkariFight.HazyMoon);
                    for (int i = 0; i < AkariFight.HazyMoonFeint + 6; i++) loop.StepHeadless();
                    if (akari.move == AkariFight.HazyMoonLow) roots++;
                    else if (akari.move == AkariFight.HazyMoonHigh) moons++;
                }
                return roots;
            }
            int rootsStanding = Count(false, out int moonsStanding);
            int rootsCrouching = Count(true, out int moonsCrouching);
            string report = $"standing guard: {rootsStanding} low, {moonsStanding} high; crouching guard: {rootsCrouching} low, {moonsCrouching} high";
            Assert.AreEqual(30, rootsStanding + moonsStanding, "every feint ends in one of the two: " + report);
            Assert.AreEqual(30, rootsCrouching + moonsCrouching, report);
            Assert.Greater(rootsStanding, moonsStanding, "under a standing guard she goes low more often: " + report);
            Assert.Greater(moonsCrouching, rootsCrouching, "over a crouching one she goes high more often: " + report);
            Assert.Greater(moonsStanding + rootsCrouching, 0, "and the other ending still comes: " + report);
        }

        // ================================================================ her AI plays them

        [Test]
        public void Her_AI_plays_every_fan_art_in_the_phases_that_have_it()
        {
            var bring = new[] { AkariFight.FanArtsI, AkariFight.FanArtsII, AkariFight.FanArtsIII };
            var report = new List<string>();
            var fails = new List<string>();
            var played = new HashSet<string>();
            for (int phase = 0; phase < 3; phase++)
            {
                var counts = new Dictionary<string, int>();
                foreach (var (name, make) in new (string, System.Func<IInputSource>)[] { ("masher", () => new Masher()), ("turtle", () => new Turtle()), ("hopper", () => new Hopper()) })
                {
                    var ai = new AIInputSource { level = 0.8f };
                    var (loop, _, kage, akari) = Fight(3.2f, phase, ai, make(), 5100 + phase * 13 + name.Length);
                    MoveDef last = null;
                    int lastFrame = -1;
                    for (int f = 0; f < 60 * 60; f++)
                    {
                        loop.StepHeadless();
                        kage.health = kage.maxHealth;
                        if (akari.health < akari.maxHealth * (Hp[phase] - 0.04f)) akari.health = akari.maxHealth * Hp[phase];
                        if (!akari.IsAttacking || akari.move == null) { last = null; continue; }
                        bool started = akari.move != last || akari.moveFrame < lastFrame;
                        last = akari.move; lastFrame = akari.moveFrame;
                        if (started && AkariFight.FanArtIds.Contains(akari.move.id)) counts[akari.move.id] = counts.TryGetValue(akari.move.id, out int n) ? n + 1 : 1;
                    }
                    Assert.AreEqual(phase, akari.Phases.Index, "the phase held");
                }
                report.Add($"phase {phase + 1}: " + string.Join(", ", counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key.Replace("akari.", "") + " " + kv.Value)));
                if (counts.Count == 0) fails.Add($"phase {phase + 1} played no fan art");
                foreach (var id in counts.Keys)
                {
                    played.Add(id);
                    if (!BossCatalog.Get(Akari.Id).phases[phase].abilities.Contains(id)) fails.Add($"phase {phase + 1} played {id}, which it does not enable");
                }
            }
            // each one comes up in a phase that has it (they are rare beside her signatures, which come first: the owner wants those on screen)
            foreach (var id in AkariFight.FanArtIds)
                if (!played.Contains(id)) fails.Add($"{id} was never played (enabled from phase {System.Array.FindIndex(bring, b => b.Contains(id)) + 1})");
            TestContext.WriteLine(string.Join("\n", report));
            Assert.IsEmpty(fails, string.Join("\n", fails) + "\n" + string.Join("\n", report));
        }
    }
}
