using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's moves against the contract her drawings and her effects are made to (docs/act2-sprite-moves/akari.md): the ids, the frames, every blow with its window, its level, its damage and the
    /// place it lands on, how far her rings reach beyond it, and how far she travels. A number that changes in the fight has to change there, and in what is drawn to it.
    /// </summary>
    public class AkariMoveSetTests
    {
        const HitLevel High = HitLevel.High, Mid = HitLevel.Mid, Low = HitLevel.Low, Over = HitLevel.Overhead, Red = HitLevel.Unblockable;
        const HitPoint Rear = HitPoint.Fist, Front = HitPoint.FistF, RearHeel = HitPoint.FootN, FrontHeel = HitPoint.FootF, Knee = HitPoint.KneeN;

        /// <summary>A blow of the contract: its frames, level, JS damage, what strikes and where, what it does (h heavy, f floors, l launches, t throws, r trips) and how far its rings get.</summary>
        sealed class Blow
        {
            public int from, to;
            public HitLevel level;
            public double js;
            public HitPoint with;
            public Vector2 at;
            public char does;
            public float rings;
        }

        static Blow B(int from, int to, HitLevel level, double js, HitPoint with, float x, float y, char does = ' ', float rings = 0f) =>
            new() { from = from, to = to, level = level, js = js, with = with, at = new Vector2(x, y), does = does, rings = rings };

        static readonly Blow[] None = new Blow[0];

        /// <summary>A ring snapped off the fist needs four frames to be at its furthest, so such a blow is open for five.</summary>
        static readonly (string id, int total, float travel, Blow[] blows)[] Contract =
        {
            ("ironSnap", 32, .25f, new[] { B(12, 14, Mid, 5, Rear, 1.22f, 1.36f) }),
            ("quadFlurry", 66, .80f, new[] { B(13, 15, Mid, 4, Front, 1.05f, 1.40f), B(23, 25, Mid, 4, Rear, 1.08f, 1.38f), B(34, 38, High, 5, Front, 1.08f, 1.44f, ' ', 1.8f), B(47, 51, Mid, 8, Rear, 1.16f, 1.34f, 'h', 1.8f) }),
            ("elbowSky", 48, .55f, new[] { B(13, 15, Mid, 5, Front, .80f, 1.38f), B(25, 29, High, 9, Rear, .92f, 1.62f, 'l') }),
            ("flyingKnee", 52, 1.70f, new[] { B(15, 19, Mid, 7, Knee, .78f, 1.10f), B(27, 31, Mid, 8, Rear, 1.20f, 1.30f, 'h', 1.8f) }),
            ("flyingKnee.demon", 52, 1.70f, new[] { B(15, 19, Mid, 7, Knee, .78f, 1.10f), B(27, 31, Mid, 8, Rear, 1.20f, 1.30f, 'h', 1.8f) }),
            ("ankleSweep", 40, .30f, new[] { B(16, 20, Low, 6, FrontHeel, 1.24f, .12f, 'r') }),
            ("ankleSweep.demon", 40, .30f, new[] { B(16, 20, Low, 6, FrontHeel, 1.24f, .12f, 'r') }),
            ("axeHeel", 48, .30f, new[] { B(22, 26, Over, 10, FrontHeel, 1.30f, 1.10f, 'f') }),
            ("crimsonPalm", 54, .25f, new[] { B(25, 30, Red, 11, Rear, 1.16f, 1.24f, 't') }),
            ("weaveSnap", 42, .30f, new[] { B(14, 17, Mid, 8, Front, 1.06f, 1.38f, 'h') }),
            ("trappingHands", 58, .55f, new[] { B(11, 13, Mid, 3, Rear, 1.00f, 1.36f), B(21, 23, Mid, 4, Front, .80f, 1.36f), B(33, 37, Mid, 8, Front, 1.12f, 1.22f, 't') }),
            ("ironBridge", 50, 0f, None),
            ("ironBridge.answer", 44, .68f, new[] { B(14, 16, Mid, 5, Front, .80f, 1.36f), B(26, 30, Mid, 8, Rear, 1.18f, 1.32f, 'h', 1.8f) }),

            ("sakuraReversal", 60, 0f, None), ("sakuraReversal.demon", 60, 0f, None),
            ("sakuraReversal.answer", 46, 0f, new[] { B(18, 23, Red, 13, FrontHeel, 1.30f, 1.12f, 't') }), ("sakuraReversal.answer.demon", 46, 0f, new[] { B(18, 23, Red, 13, FrontHeel, 1.30f, 1.12f, 't') }),
            ("ringRepulse", 44, -.12f, new[] { B(16, 20, Red, 7, RearHeel, 1.24f, 1.04f, 't') }),
            ("backflipVolley", 66, -2.80f, None),
            ("goldWhip", 50, .35f, new[] { B(16, 19, Mid, 6, Front, 1.10f, 1.34f, ' ', 3.8f), B(28, 32, High, 8, Rear, 1.14f, 1.42f, 'h', 3.7f) }),
            ("returningOrbit", 46, 0f, None), ("returningOrbit.demon", 46, 0f, None),
            ("crimsonWave", 50, .20f, None), ("crimsonWave.demon", 50, .20f, None),
            ("purpleSnare", 38, 0f, None),
            ("skyStepVault", 48, 0f, new[] { B(24, 30, Over, 8, FrontHeel, .95f, .70f) }),
            ("chainOfFive", 84, .85f, new[] { B(22, 26, High, 5, Front, 1.02f, 1.50f, ' ', 3.4f), B(40, 44, Low, 6, Rear, .95f, .50f, ' ', 3.4f), B(62, 67, Over, 10, Front, 1.05f, 1.00f, 'f', 3.3f) }),
            ("ringLock", 118, 0f, None),
            ("ringSaw", 44, 0f, None),

            ("hannyasPrison", 26, 0f, None),
            ("hannyasPrison.flurry", 130, 0f, new[]
            {
                B(14, 16, Mid, 3, Front, 1.05f, 1.40f), B(24, 26, Mid, 3, Rear, 1.08f, 1.38f), B(35, 37, High, 4, Front, 1.08f, 1.44f), B(63, 66, Mid, 5, Rear, 1.16f, 1.34f),
                B(74, 78, High, 7, RearHeel, 1.16f, 1.62f), B(104, 109, Over, 11, FrontHeel, 1.20f, 1.00f, 'f'),
            }),
            ("ringNodeBlitz", 96, 10.2f, new[] { B(18, 24, Mid, 5, Front, 1.05f, 1.30f), B(44, 50, Mid, 5, Rear, 1.05f, 1.25f), B(70, 76, High, 8, FrontHeel, 1.20f, 1.45f, 'h') }),
            ("orbitCyclone", 68, 2.20f, new[] { B(18, 21, Mid, 4, FrontHeel, 1.36f, 1.12f), B(30, 33, Mid, 4, FrontHeel, 1.36f, 1.12f), B(42, 47, High, 8, FrontHeel, 1.36f, 1.48f, 'h') }),
            ("demonUpper", 52, .30f, new[] { B(16, 21, Red, 10, Rear, .90f, 1.70f, 'l') }),
            ("independentCross", 60, 1.15f, new[] { B(18, 21, Mid, 5, Front, .80f, 1.36f), B(30, 34, Mid, 7, Rear, 1.12f, 1.32f, 'h') }),
            ("fallingStar", 92, 0f, None),
            ("heartOfTen", 140, 0f, None),

            ("shiftOrbit", 108, 0f, None), ("shiftHannya", 126, 0f, None),
            ("requiem", 90, 0f, None), ("requiem.judgment", 250, 0f, None), ("requiem.spent", 130, 0f, None),
        };

        public static IEnumerable<string> Ids => Contract.Select(c => c.id);
        static (string id, int total, float travel, Blow[] blows) Sheet(string id) => Contract.Single(c => c.id == id);
        static MoveDef Move(string id) => AkariFight.Move("akari." + id);

        /// <summary>The id without the word that names the demon's drawing. (Demon Backflip Upper has it at the front.)</summary>
        static string Plain(string id) => id != null && id.EndsWith(".demon") ? id[..^6] : id;

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp] public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Akari.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        [Test]
        public void She_has_the_moves_of_the_contract_and_no_other()
        {
            CollectionAssert.AreEquivalent(Contract.Select(c => "akari." + c.id), AkariFight.AllMoveIds);
            var hers = AkariFight.AllAbilityIds.ToArray();
            CollectionAssert.AllItemsAreUnique(hers);
            CollectionAssert.AreEqual(hers, CharacterCatalog.Get(Akari.Id).abilities);
            // what no button starts: the answers, the flurry in the cage, the shifts, Tenfold Judgment, and the demon's drawings of what she has already
            var led = new[]
            {
                AkariFight.IronBridgeAnswerId, AkariFight.SakuraReversalAnswerId, AkariFight.PrisonFlurryId, AkariFight.ShiftOrbitId, AkariFight.ShiftHannyaId, AkariFight.RequiemId,
                AkariFight.TenfoldJudgmentId, AkariFight.RequiemSpentId,
            };
            CollectionAssert.AreEquivalent(AkariFight.AllMoveIds.Where(id => !id.EndsWith(".demon")).Except(led), hers);
            foreach (string id in hers)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a?.move, id);
                Assert.Greater(a.cooldownFrames, 0, id);
                Assert.AreEqual(id, a.move.id, "a clip is found by the id of the move");
            }
        }

        [Test]
        public void The_demon_has_drawings_of_her_own_for_what_she_keeps()
        {
            _root = new GameObject("Akari the demon");
            var b = new FightBuilder(_root.transform, 1, manualClock: true);
            b.AddGround();
            var her = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
            b.Build().Begin();
            foreach (string id in AkariFight.KeptIds)
            {
                her.Phases.JumpTo(0);
                Assert.IsNull(AkariFight.Ability(id).move.variantFor(her), id);
                her.Phases.JumpTo(2);
                Assert.IsTrue(her.AbilityEnabled(id), id);
                var hers = AkariFight.Ability(id).move.variantFor(her);
                Assert.AreEqual(id + ".demon", hers.id);
                Assert.AreEqual(AkariFight.Ability(id).move.total, hers.total);
            }
            Assert.AreEqual(AkariFight.SakuraReversalAnswerId + ".demon", AkariFight.SakuraReversalDemon.counterAnswer.id);
        }

        [TestCaseSource(nameof(Ids))]
        public void Its_frames_and_blows_are_the_sheet_s(string id)
        {
            var (_, total, travel, blows) = Sheet(id);
            var m = Move(id);
            Assert.AreEqual(total, m.total, "frames");
            Assert.AreEqual(blows.Length, m.hits.Count, "blows");
            for (int i = 0; i < blows.Length; i++)
            {
                var (want, w) = (blows[i], m.hits[i]);
                Assert.AreEqual((want.from, want.to, want.level), (w.from, w.to, w.level), $"blow {i + 1}");
                Assert.AreEqual(AkariFight.Dmg(want.js), w.dmg, $"blow {i + 1}: damage");
                Assert.IsTrue(w.fixedDamage, $"blow {i + 1}: the number of the sheet");
                Assert.AreEqual(want.does is 'f' or 'r', w.knockdown, $"blow {i + 1}: floors him");
                Assert.AreEqual(want.does == 'l', w.launch, $"blow {i + 1}: launches");
                Assert.AreEqual(want.does is 'h' or 'f' or 't' || want.level == Red, w.heavy, $"blow {i + 1}: heavy");
                CollectionAssert.Contains(w.points, want.with, $"blow {i + 1}: what strikes");
                Assert.IsFalse(w.unguardable, "gold can be guarded, and red can't be parried either");
                Assert.AreEqual(want.rings > 0f, w.line != null, $"blow {i + 1}: rings thrown out");
                if (want.rings > 0f) Assert.AreEqual(want.rings, Enumerable.Range(w.from, w.to - w.from + 1).Max(f => w.line(f).to.x), .06f, $"blow {i + 1}: how far they get");
            }
            Assert.AreEqual(travel, m.motions.Sum(e => e.vel.x * (e.to - e.from + 1) / 60f), .02f, "travel");
        }

        /// <summary>The drawings are made to these places and may slide 0.45 m to them. The skeleton itself is held to 0.12.</summary>
        [Test]
        public void Every_blow_lands_where_the_sheet_says()
        {
            _root = new GameObject("Akari's reach");
            var b = new FightBuilder(_root.transform, 1, manualClock: true);
            b.AddGround();
            var her = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
            b.Build().Begin();
            var bad = new List<string>();
            foreach (var (id, _, _, blows) in Contract)
                for (int i = 0; i < blows.Length; i++)
                {
                    var (m, w) = (Move(id), Move(id).hits[i]);
                    float nearest = float.MaxValue;
                    for (int frame = w.from; frame <= w.to; frame++)
                        nearest = Mathf.Min(nearest, Vector2.Distance(blows[i].at, SpriteBridge.Furthest(her, m, new HitWindow { from = frame, to = frame, points = new[] { blows[i].with } }).at));
                    if (nearest > .12f) bad.Add($"{id}, blow {i + 1}: {nearest:0.00} m from {blows[i].at}");
                }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void What_strikes_near_the_body_strikes_too()
        {
            foreach (var w in AkariFight.AllMoves.SelectMany(m => m.hits))
            {
                if (w.points.Contains(HitPoint.Fist) || w.points.Contains(HitPoint.FistF)) CollectionAssert.Contains(w.points, HitPoint.Ring, "a fist counts with the rings on its forearm");
                if (w.points.Contains(HitPoint.FootF)) CollectionAssert.Contains(w.points, HitPoint.ShinF, "and a heel with its shin");
                if (w.points.Contains(HitPoint.FootN)) CollectionAssert.Contains(w.points, HitPoint.ShinN);
            }
        }

        [Test]
        public void Every_button_gives_a_move_of_the_phase_and_none_of_the_family_s()
        {
            _root = new GameObject("Akari's buttons");
            var b = new FightBuilder(_root.transform, 1, manualClock: true);
            b.AddGround();
            b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var her = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
            b.Build().Begin();
            Assert.IsInstanceOf<AkariMoves>(her.moves);
            Assert.IsFalse(her.moves.All.Any(m => m.id.StartsWith("twin.") && m != her.moves.throwGrab && m != her.moves.throwWhiff), "none of the twin family's");
            var given = new HashSet<MoveDef>();
            for (int phase = 0; phase < 3; phase++)
            {
                her.Phases.JumpTo(phase);
                var has = her.Phases.Current.abilities;
                foreach (var button in new[] { Btn.P, Btn.K, Btn.S })
                    foreach (int fwd in new[] { -1, 0, 1 })
                        foreach (int dy in new[] { -1, 0, 1 })
                        {
                            var m = her.moves.Select(button, fwd, dy, false, her);
                            CollectionAssert.Contains(has, Plain(m?.id), $"phase {phase + 1}, {button} {fwd} {dy}");
                            Assert.AreEqual(phase == 2 && AkariFight.KeptIds.Contains(Plain(m.id)), m.id.EndsWith(".demon"), "drawn as she is seen now");
                            given.Add(m);
                            Assert.IsNull(her.moves.Select(button, fwd, dy, true, her), "nothing in the air");
                        }
            }
            CollectionAssert.AreEquivalent(((FoeMoves)her.moves).Own, given, "and all of them come from a button");
        }

        [Test]
        public void She_can_not_be_touched_only_where_the_sheet_says_so()
        {
            void From(string id, int from, int to) => Assert.AreEqual((from, to), (Move(id).invulnFrom, Move(id).invulnTo), id);
            From("weaveSnap", 3, 10);
            From("backflipVolley", 6, 34);
            From("demonUpper", 0, 11);
            From("shiftOrbit", 0, 90);
            From("shiftHannya", 0, 108);
            From("requiem", AkariFight.RequiemHolds, 90);
            From("requiem.judgment", 0, 250);
            Assert.AreEqual((6, 28), (AkariFight.IronBridge.counterFrom, AkariFight.IronBridge.counterTo));
            Assert.AreEqual((6, 36), (AkariFight.SakuraReversal.counterFrom, AkariFight.SakuraReversal.counterTo));
            foreach (var hold in new[] { AkariFight.IronBridge, AkariFight.SakuraReversal, AkariFight.SakuraReversalDemon })
            {
                Assert.IsTrue(hold.counterFrontOnly, hold.id);
                Assert.AreEqual(Plain(hold.id) + ".answer" + (hold.id.EndsWith(".demon") ? ".demon" : ""), hold.counterAnswer.id);
                Assert.GreaterOrEqual(hold.total - hold.counterTo, 22, hold.id + ": left alone she is open");
            }
            foreach (var m in AkariFight.AllMoves) foreach (var w in m.hits) Assert.IsFalse(m.Invulnerable(w.from) || m.Vanished(w.from), m.id + ": who strikes can be struck");
        }

        [Test]
        public void Every_move_is_well_formed()
        {
            foreach (var m in AkariFight.AllMoves)
            {
                for (int i = 1; i < m.keys.Count; i++) Assert.Less(m.keys[i - 1].frame, m.keys[i].frame, m.id + ": poses in the order of their frames");
                Assert.AreEqual(m.total, m.keys[^1].frame, m.id + ": it ends in a pose");
                Assert.IsTrue(m.steps.All(s => s.frame <= m.total), m.id + ": nothing happens after its end");
            }
        }

        // ================================================================ fair, however fast

        static float RateOf(MoveDef m) => m.trueTime ? 1f : AkariFight.PhaseRate[m.id.EndsWith(".demon") || AkariFight.HannyaIds.Any(m.id.StartsWith) ? 2 : AkariFight.OrbitIds.Any(m.id.StartsWith) ? 1 : 0];

        [Test]
        public void Between_two_blows_of_a_string_a_guard_can_go_up_and_after_the_last_she_is_open()
        {
            foreach (var m in AkariFight.AllMoves.Where(m => m.hits.Count > 0))
            {
                float rate = RateOf(m);
                for (int i = 1; i < m.hits.Count; i++)
                {
                    float apart = (m.hits[i].from - m.hits[i - 1].from) / rate;
                    Assert.GreaterOrEqual(apart, 7.8f, m.id + ": the short lockout after a parry is over");
                    Assert.IsTrue(m.hits[i - 1].trueStun);
                    Assert.Less(m.hits[i - 1].stun, apart, $"{m.id}, blow {i}: he can guard the next one, whether this one landed or not");
                }
                Assert.GreaterOrEqual((m.total - m.hits[^1].to) / rate, 10f, m.id + ": the last one's recovery stands");
            }
        }

        [Test]
        public void Nothing_of_hers_strikes_within_ten_frames_of_a_blow_of_the_cage()
        {
            float rate = AkariFight.PhaseRate[2];
            int Tick(int frame) => Mathf.CeilToInt(frame / rate - 1e-3f);
            int shut = Tick(16), begins = Tick(AkariFight.HannyasPrison.total);
            for (int pulse = AkariFight.FirstPulse; pulse <= AkariFight.CageFrames; pulse += AkariFight.PulseEvery)
                foreach (var w in AkariFight.PrisonFlurry.hits)
                    Assert.GreaterOrEqual(Mathf.Abs(begins + Tick(w.from) - shut - pulse), AkariFight.BetweenParries, $"the blow on {w.from} and the ring on {pulse}");
        }

        [Test]
        public void The_beats_of_the_judgment_and_of_the_contest_can_all_be_parried()
        {
            CollectionAssert.AreEqual(new[] { 0, 28, 54, 78, 90, 112, 123, 134, 154, 188 }, AkariFight.Beats);
            foreach (var beats in new[] { AkariFight.Beats, AkariFight.LockBeats })
                for (int i = 1; i < beats.Length; i++) Assert.GreaterOrEqual(beats[i] - beats[i - 1], AkariFight.BetweenParries);
            Assert.IsTrue(AkariFight.TenfoldJudgment.trueTime && AkariFight.RingLock.trueTime, "in true sixtieths, whatever her rate");
            Assert.GreaterOrEqual(AkariFight.BeatShown, 18, "seen before it strikes");
            Assert.Less(AkariFight.LockBeats[^1], AkariFight.LockOver);
            Assert.GreaterOrEqual(AkariFight.RequiemKneels - AkariFight.RequiemLands, 50, "and then she is open");
        }

        [Test]
        public void Her_chains_stay_in_the_phase_that_has_them()
        {
            var strings = BossTuning.Current.Table(Akari.Id);
            CollectionAssert.AreEqual(new[] { .72f, .88f, .96f }, strings.chance);
            CollectionAssert.AreEqual(new[] { 8, 5, 2 }, strings.beat);
            for (int phase = 0; phase < 3; phase++)
            {
                var has = AkariFight.PhaseAbilities(phase);
                foreach (string id in has.Where(id => AkariFight.Ability(id).chain != null && !(phase == 0 && id == AkariFight.TrappingHandsId)))
                    Assert.IsTrue(AkariFight.Ability(id).chain.Any(has.Contains), $"{id} leads somewhere in phase {phase + 1}");
            }
            foreach (string id in AkariFight.AllAbilityIds) Assert.AreEqual(AkariFight.Ability(id).move.hits.Count == 0, AkariFight.Ability(id).landsLater, id + ": what her rings do later is no miss");
        }
    }
}
