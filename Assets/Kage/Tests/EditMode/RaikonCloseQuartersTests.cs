using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Raikon's close-quarters set (docs/raikon-ascendant-vfx.md, "Close-quarters set"; RaikonAscendant.CloseQuarters.cs, Vfx.CloseQuarters.cs). Every
    /// blow he throws with Kage in close plays its cue on the window's first frame: the cut for a blade, the kick for a leg, the ram for the hilt or a
    /// fist. This holds in every phase, for his abilities and his ordinary tachi strings alike, and never for a blow thrown from out of range. His close
    /// abilities are featured. The effects build over their whole life in every phase. Headless fights run on a manual clock, so the cues are observed
    /// through <see cref="EffectCues.Played"/>.
    /// </summary>
    public class RaikonCloseQuartersTests
    {
        GameObject _root;
        SimulationMode2D _simMode;
        readonly List<string> _played = new();

        void OnPlayed(string id, Vector2 pos, in CueArgs a)
        {
            if (System.Array.IndexOf(RaikonAscendant.CloseCueIds, id) >= 0 && a.owner != null && a.owner.Character != null && a.owner.Character.id == Raikon.Id) _played.Add(id);
        }

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            CharacterCatalog.Get(Raikon.Id);
            _played.Clear();
            EffectCues.Played += OnPlayed;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= OnPlayed;
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
            Vfx.I = null;
        }

        /// <summary>Kage (guarding, so blocked blows push him back less) at <paramref name="kageX"/> and Raikon at <paramref name="raikonX"/>, facing each other.</summary>
        (FightLoop loop, Fighter kage, Fighter raikon) Fight(float kageX, float raikonX)
        {
            _root = new GameObject("RaikonCloseQuarters");
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kageIn = new ScriptedInput();
            kageIn.Add(600, buttons: "G");
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new ScriptedInput());
            var ctx = b.Build();
            ctx.Begin();
            float toRaikon = Mathf.Sign(raikonX - kageX);
            kage.ResetForRound(kageX, toRaikon); kage.BeginFight();
            raikon.ResetForRound(raikonX, -toRaikon); raikon.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, raikon);
        }

        static void Run(FightLoop loop, int frames, System.Action each = null)
        {
            for (int i = 0; i < frames; i++) { loop.StepHeadless(); each?.Invoke(); }
        }

        /// <summary>
        /// Plays <paramref name="pick"/> as a forced move in phase <paramref name="phase"/> from <paramref name="gap"/> m. Returns every move that ran (the
        /// pick and any follow-up it set off on contact, like Tsuba Press's cleave) and the close cues played, in order.
        /// </summary>
        (List<MoveDef> moves, List<string> cues) Throw(int phase, float gap, System.Func<Fighter, MoveDef> pick)
        {
            var (loop, kage, raikon) = Fight(-gap * 0.5f, gap * 0.5f);
            raikon.Phases.JumpTo(phase);
            Assert.AreEqual(phase, RaikonAscendant.PhaseOf(raikon));
            var m = pick(raikon);
            Assert.IsNotNull(m);
            _played.Clear();
            var ran = new List<MoveDef>();
            raikon.QueueForcedMove(m);
            Run(loop, 220, () =>
            {
                kage.health = kage.maxHealth; raikon.health = raikon.maxHealth;
                if (raikon.IsAttacking && (ran.Count == 0 || ran[^1] != raikon.move)) ran.Add(raikon.move);
            });
            Assert.IsNotEmpty(ran, "the move ran");
            return (ran, new List<string>(_played));
        }

        /// <summary>One close cue per blow of every move that ran, in the order the blows opened.</summary>
        static List<string> Expected(List<MoveDef> ran) =>
            ran.SelectMany(m => m.hits.OrderBy(w => w.from).Select(RaikonAscendant.CloseCueFor)).ToList();

        // ================================================================ data

        [Test]
        public void The_close_quarters_cues_are_registered_once_each()
        {
            RaikonAscendant.RegisterCues();
            Assert.AreEqual(RaikonAscendant.CueIds.Length, RaikonAscendant.CueIds.Distinct().Count(), "no cue id twice");
            foreach (var id in RaikonAscendant.CloseCueIds)
            {
                Assert.Contains(id, RaikonAscendant.CueIds);
                Assert.IsTrue(EffectCues.IsRegistered(id), id);
            }
        }

        [Test]
        public void Each_kind_of_blow_gets_its_own_close_quarters_cue()
        {
            Assert.AreEqual(RaikonAscendant.CloseCutCue, RaikonAscendant.CloseCueFor(new HitWindow { points = new[] { HitPoint.Blade } }));
            Assert.AreEqual(RaikonAscendant.CloseKickCue, RaikonAscendant.CloseCueFor(new HitWindow { points = new[] { HitPoint.FootN, HitPoint.ShinN } }));
            Assert.AreEqual(RaikonAscendant.CloseRamCue, RaikonAscendant.CloseCueFor(new HitWindow { points = new[] { HitPoint.Hilt } }));
            Assert.AreEqual(RaikonAscendant.CloseRamCue, RaikonAscendant.CloseCueFor(new HitWindow { points = new[] { HitPoint.Fist } }), "the palm and the elbow");
            // every window of his kit and of his tachi strings has one
            Raikon.Def();
            int n = 0;
            foreach (var fi in typeof(RaikonAscendant).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (fi.GetValue(null) is not MoveDef m) continue;
                foreach (var w in m.hits) { Assert.IsNotNull(RaikonAscendant.CloseCueFor(w), m.id); n++; }
            }
            Assert.Greater(n, 40, "the whole kit");
        }

        [Test]
        public void His_close_abilities_are_featured_and_each_phase_has_some()
        {
            Raikon.Def();
            foreach (var id in RaikonAscendant.CloseQuartersIds)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a, id);
                Assert.LessOrEqual(a.range.x, 0.3f, id + " is thrown from in close");
                Assert.GreaterOrEqual(a.chance, RaikonAscendant.CloseQuartersChance, id + " is rarely passed over when it comes up");
                Assert.Less(a.cooldownFrames, 7f * 60f * 0.8f, id + " comes round sooner than it used to");
            }
            Assert.Greater(RaikonAscendant.CloseQuartersWeight, 1f);
            Assert.Less(RaikonAscendant.CloseQuartersCooldown, 1f);
            var b = RaikonAscendant.Boss();
            foreach (var p in b.phases)
                Assert.IsTrue(RaikonAscendant.CloseQuartersIds.Any(id => p.abilities.Contains(id)), p.name + " has a close ability");
        }

        // ================================================================ in a fight

        [Test]
        public void Every_blow_he_throws_in_close_plays_its_cue_in_every_phase()
        {
            var picks = new (string name, System.Func<Fighter, MoveDef> pick)[]
            {
                ("Pommel Check → Front Kick", _ => RaikonAscendant.PommelKick),
                ("Tsuba Press", f => f.AbilityMove(RaikonAscendant.TsubaPressId)),
                ("Kesa-Giri", f => RaikonAscendant.PhaseOf(f) >= 1 ? RaikonAscendant.KesaGiriStorm : RaikonAscendant.KesaGiri),
                ("his tachi cut (S)", f => f.moves.Select(Btn.S, 0, 0, false, f)),
                ("his tachi pommel (P)", f => f.moves.Select(Btn.P, 0, 0, false, f)),
                ("his tachi kick (K)", f => f.moves.Select(Btn.K, 0, 0, false, f)),
            };
            for (int phase = 0; phase < 3; phase++)
            {
                foreach (var (name, pick) in picks)
                {
                    var (ran, cues) = Throw(phase, 1.0f, pick);
                    var expect = Expected(ran);
                    Assert.IsNotEmpty(expect, name);
                    string ids = string.Join(" → ", ran.Select(m => m.id));
                    CollectionAssert.AreEqual(expect, cues, $"phase {phase + 1}, {name} ({ids}): one close cue per blow, on its first active frame");
                    if (_root != null) Object.DestroyImmediate(_root);
                    _root = null;
                }
            }
        }

        [Test]
        public void A_blow_thrown_from_out_of_range_keeps_only_its_own_effects()
        {
            var (_, cues) = Throw(0, 5f, _ => RaikonAscendant.KesaGiri);
            CollectionAssert.IsEmpty(cues, "Kage was 5 m off: no close-quarters cue");
            Assert.Greater(5f, RaikonAscendant.CloseRange);
        }

        [Test]
        public void His_close_ability_plays_the_ram_then_the_kick_with_the_storm_or_without()
        {
            var (_, p1) = Throw(0, 1.0f, _ => RaikonAscendant.PommelKick);
            Object.DestroyImmediate(_root);
            var (_, p3) = Throw(2, 1.0f, _ => RaikonAscendant.PommelKick);
            CollectionAssert.AreEqual(new[] { RaikonAscendant.CloseRamCue, RaikonAscendant.CloseKickCue }, p1, "the hilt, then the push kick");
            CollectionAssert.AreEqual(p1, p3, "the same set in the first phase and the last");
        }

        // ================================================================ the effects build

        [Test]
        public void The_close_quarters_effects_build_over_their_whole_life_in_every_phase()
        {
            var go = new GameObject("CloseQuartersVfx");
            _root = go;
            var v = go.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(v, null);
            Vfx.I = v;
            Vector2 hand = new(0f, 1.1f);
            for (int phase = 0; phase < 3; phase++)
            {
                v.CloseRam(hand, new Vector2(1f, 0.2f), phase, 1.25f);
                foreach (var kind in new[] { Vfx.CloseKind.Blade, Vfx.CloseKind.Limb })
                {
                    int calls = 0;
                    // a 140° downward swing round the hand in 10 samples, then the blow is over
                    v.CloseCrescent((out Vector2 a, out Vector2 b) =>
                    {
                        float ang = (70f - 14f * calls++) * Mathf.Deg2Rad;
                        a = hand;
                        b = hand + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.1f;
                        return calls <= 10;
                    }, kind, phase, 0f);
                }
                // a thrust: the limb drives straight out along its own line (a push kick), which must still draw a streak, not a band of no width
                int pushes = 0;
                v.CloseCrescent((out Vector2 a, out Vector2 b) =>
                {
                    float x = 0.08f * pushes++;
                    a = new Vector2(x, 0.6f);
                    b = new Vector2(x + 0.7f, 0.62f);
                    return pushes <= 8;
                }, Vfx.CloseKind.Limb, phase, 0f);
            }
            var live = (System.Collections.IList)typeof(Vfx).GetField("_live", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(v);
            // the sparks, arcs and streaks are batched out of _live into shared ribbons (Vfx's Dyn batches): count those items too
            int batched = 0;
            if (typeof(Vfx).GetField("_dynBatchList", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(v) is System.Collections.IList batches)
                foreach (var batch in batches)
                    if (batch?.GetType().GetField("items")?.GetValue(batch) is System.Collections.IList items) batched += items.Count;
            Assert.Greater(live.Count + batched, 20, "the effects are alive");
            var fxType = typeof(Vfx).GetNestedType("Fx", System.Reflection.BindingFlags.NonPublic);
            var tField = fxType.GetField("t");
            var lifeField = fxType.GetField("life");
            int crescents = 0;
            for (int step = 0; step <= 40; step++)
            {
                for (int i = 0; i < live.Count; i++)
                {
                    var fx = live[i];
                    float life = (float)lifeField.GetValue(fx);
                    tField.SetValue(fx, Mathf.Min(life, step / 60f));
                    fx.GetType().GetMethod("Tick").Invoke(fx, new object[] { Mathf.Clamp01(step / 60f / Mathf.Max(1e-3f, life)) });
                    // no NaN vertex anywhere (one makes the renderer drop the whole mesh: "Invalid worldAABB"; the first render found one at a crescent's head)
                    foreach (var fi in fx.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                    {
                        if (fi.FieldType != typeof(Ribbon) || fi.GetValue(fx) is not Ribbon rib) continue;
                        foreach (var p in rib.mesh.vertices)
                            Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y), $"{fx.GetType().Name}.{fi.Name} at step {step}");
                    }
                }
            }
            foreach (var fx in live)
            {
                if (fx.GetType().Name != "CloseCrescentFx") continue;
                crescents++;
                Assert.Less((float)lifeField.GetValue(fx), Vfx.CloseMaxOpen + 0.5f, "the crescent ended with its blow and set its own exit");
            }
            Assert.AreEqual(9, crescents, "a cut, a kick and a thrust in each phase");
        }
    }
}
