using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Verifies Act II Crimson Blossom sub-boss redesign (Tsugumi, Sayo, Utsushi, Kasane):
    /// dedicated CombatLooks, HDR emissive &amp; flowing rig parts, cue registration,
    /// SubBossAura attachment &amp; Phase 2 escalation, intact gameplay skeletons, and each one's
    /// effects (docs/act2-subbosses-vfx.md) on its real moves, in its own colours, under the budget.
    /// </summary>
    public class ActTwoSubBossVfxTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id })
                CharacterCatalog.Get(id);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
            SampledTrail.TestClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, Fighter kage, Fighter boss) SpawnBoss(string bossId)
        {
            var root = new GameObject("ActTwoSubBoss_" + bossId);
            _roots.Add(root);
            var b = new FightBuilder(root.transform, 5250, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var boss = b.Spawn(CharacterCatalog.Get(bossId), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-1.5f, 1f); kage.BeginFight();
            boss.ResetForRound(1.5f, -1f); boss.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, boss);
        }

        [Test]
        public void Act_II_sub_bosses_have_dedicated_Crimson_Blossom_CombatLooks()
        {
            Assert.IsInstanceOf<TsugumiLook>(CombatLook.For(Tsugumi.Id));
            Assert.IsInstanceOf<SayoLook>(CombatLook.For(Sayo.Id));
            Assert.IsInstanceOf<UtsushiLook>(CombatLook.For(Utsushi.Id));
            Assert.IsInstanceOf<KasaneLook>(CombatLook.For(Kasane.Id));
        }

        [Test]
        public void Half_health_escalates_Utsushis_aura()
        {
            var (loop, _, boss) = SpawnBoss(Utsushi.Id);
            var aura = boss.GetComponent<SubBossAura>();
            Assert.IsNotNull(aura, "Utsushi has SubBossAura");
            Assert.AreEqual(SubBossAura.Kind.Utsushi, aura.BossKind);
            Assert.AreEqual(0, aura.Level, "phase 1 starts at level 0");
            var cut = boss.moves.Select(Btn.S, 0, 0, false, boss);
            boss.health = boss.maxHealth * 0.49f;
            boss.Phases.Tick();
            Assert.IsFalse(boss.Phases.InStance);
            Assert.AreSame(cut, boss.moves.Select(Btn.S, 0, 0, false, boss), "it keeps the first phase's buttons until its head begins to turn");
            for (int i = 0; i < 60; i++) loop.StepHeadless();
            Assert.AreEqual(1, boss.Phases.Index, "Utsushi entered phase 2");
            Assert.AreEqual("Borrowed Blade", boss.Phases.Current.name);
            Assert.AreEqual(1, aura.Level, "its aura escalated to phase 2");
        }

        /// <summary>The hue of <paramref name="c"/> in degrees, and how far apart two hues are round the wheel.</summary>
        static float Hue(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        static float HueGap(Color a, Color b) => Mathf.Abs(Mathf.DeltaAngle(Hue(a), Hue(b)));

        [Test]
        public void Each_sub_boss_draws_its_effects_in_its_own_costume_colours()
        {
            // the light of each set sits on the hue its costume glows in (FighterColors.main); Kasane's weight on the rose-gold of his crown and trim
            foreach (var (id, colours) in new (string, Color[])[]
            {
                (Tsugumi.Id, new[] { Vfx.TsugumiGlint, Vfx.TsugumiGlintDeep, Vfx.TsugumiDeep }),
                (Sayo.Id, new[] { Vfx.SayoEdge, Vfx.SayoEdgeDeep }),
                (Utsushi.Id, new[] { Vfx.UtsushiEcho, Vfx.UtsushiEchoDeep }),
                (Kasane.Id, new[] { Vfx.KasaneSickle, Vfx.KasaneSickleDeep, Vfx.KasaneLedgerRed, Vfx.KasaneLedgerEdge }),
            })
            {
                Color own = CharacterCatalog.Get(id).colors.main;
                foreach (var c in colours)
                    Assert.Less(HueGap(c, own), 20f, $"{id}: #{ColorUtility.ToHtmlStringRGB(c)} is on its own colour #{ColorUtility.ToHtmlStringRGB(own)}");
            }
            Assert.Less(HueGap(Vfx.KasaneWeightGlow, KasanePartSet.RoseGold), 12f, "Kasane's weight is his rose-gold");
            // the signature pass: each set piece's second colour is still the costume's own
            Assert.Less(HueGap(Vfx.KasaneCoinRim, KasanePartSet.RoseGold), 12f, "Kasane's coins are his rose-gold");
            Assert.Less(HueGap(Vfx.TsugumiRoseGlow, TsugumiPalette.RoseGold), 12f, "Tsugumi's seal and case corners are her rose-gold");
            Assert.Less(HueGap(Vfx.SayoBandBody, SayoPalette.IndigoLit), 12f, "Sayo's kasumi bands are her coat's indigo");
            Assert.Less(HueGap(Vfx.SayoBandGold, SayoPalette.RoseGold), 12f, "the bands' gold-leaf edge is her rose-gold trim");
            Assert.Less(HueGap(Vfx.UtsushiPlum, KMath.Hex("#241620")), 1f, "Utsushi's mask face is its costume's plum");
            Assert.Less(HueGap(Vfx.TsugumiSpark, TsugumiPalette.RoseGold), 12f, "Tsugumi's sparks are her rose-gold filigree");
            Assert.Greater(HueGap(Vfx.UtsushiEcho, Vfx.TsugumiGlint), 60f, "Utsushi, a Hollow, is not in the court's pink");
        }

        [TestCase(Tsugumi.Id, SubBossAura.Kind.Tsugumi, "Return to Sender")]
        [TestCase(Sayo.Id, SubBossAura.Kind.Sayo, "Second Hand")]
        [TestCase(Kasane.Id, SubBossAura.Kind.Kasane, "Balanced Accounts")]
        public void Half_health_escalates_Act_II_sub_boss_aura_and_ramps_wind(string id, SubBossAura.Kind kind, string phaseTwoName)
        {
            var (loop, kage, boss) = SpawnBoss(id);
            var aura = boss.GetComponent<SubBossAura>();
            Assert.IsNotNull(aura, id + " has SubBossAura");
            Assert.AreEqual(kind, aura.BossKind);
            Assert.AreEqual(0, aura.Level, "phase 1 starts at level 0");

            float wind0 = boss.rig.wind.steady.magnitude;
            var cut = boss.moves.Select(Btn.S, 0, 0, false, boss);
            boss.health = boss.maxHealth * 0.49f;
            boss.Phases.Tick();
            Assert.IsFalse(boss.Phases.InStance);
            Assert.AreSame(cut, boss.moves.Select(Btn.S, 0, 0, false, boss), id + " keeps the first phase's buttons until the change begins");
            for (int i = 0; i < 60; i++) loop.StepHeadless();

            Assert.AreEqual(1, boss.Phases.Index, id + " entered phase 2");
            Assert.AreEqual(phaseTwoName, boss.Phases.Current.name);
            Assert.AreEqual(1, aura.Level, id + " escalated aura to phase 2");
            Assert.Greater(boss.rig.wind.steady.magnitude, wind0 + 0.3f, id + " phase 2 ramped wind");
            Assert.AreEqual(boss.rig.wind.steady, kage.rig.wind.steady, "wind applies to Kage's rig as well");
        }

        [TestCase(Tsugumi.Id, "CourierWing", "MemoryVialGlow0", "HatVeilBack")]
        [TestCase(Sayo.Id, "SilverForelock", "ChestSakuraGlow", "MemoryRibbon")]
        [TestCase(Kasane.Id, "IronHorns", "BlossomCrest", "OfudaBack")]
        public void Redesigned_part_sets_preserve_gameplay_skeleton_and_add_HDR_glow_and_flow_parts(
            string id, string partA, string partB, string partC)
        {
            var baseline = KageModel.Skeleton("REF");
            var (_, _, boss) = SpawnBoss(id);
            var def = boss.rig.def;

            // Gameplay skeleton pivots & hurtboxes remain intact
            for (int i = 0; i < (int)B.COUNT; i++)
                Assert.AreEqual(baseline.pivot[i], def.pivot[i], $"{id} pivot {(B)i} preserved");
            Assert.AreEqual(baseline.hurt.Count, def.hurt.Count, $"{id} hurtbox count preserved");

            var names = boss.rig.Renderers.Where(r => r != null).Select(r => r.name).ToHashSet();
            Assert.IsTrue(names.Contains(partA), $"{id} has {partA}");
            Assert.IsTrue(names.Contains(partB), $"{id} has {partB}");
            Assert.IsTrue(names.Contains(partC), $"{id} has {partC}");
            Assert.GreaterOrEqual(def.parts.Count(p => p.glow > 1.5f), 3, $"{id} has HDR emissive parts for URP Bloom");
            Assert.GreaterOrEqual(boss.rig.SoftPartCount, 3, $"{id} has flowing cloth/ribbon soft parts");
        }

        [TestCase(Tsugumi.Id)]
        [TestCase(Sayo.Id)]
        [TestCase("utsushi")]
        [TestCase(Kasane.Id)]
        public void Act_two_sub_bosses_have_black_faces_and_white_eyes(string id)
        {
            var character = CharacterCatalog.Get(id) ?? new CharacterDef { partSet = id };
            var rig = CharacterCatalog.PartSet(id).Build(character);
            var eye = rig.parts.Single(p => p.name == "Eye");
            Assert.AreEqual(PartRole.Eye, eye.role);
            Assert.IsTrue(eye.polys.All(p => p.col == Color.white));
            var faces = id == "utsushi" ? new[] { "Face", "MourningMask" } : new[] { "Face" };
            foreach (var name in faces)
            {
                var face = rig.parts.Single(p => p.name == name);
                Assert.Less(face.order, eye.order);
                foreach (var (_, color) in face.polys)
                {
                    Assert.AreEqual(color.r, color.g);
                    Assert.AreEqual(color.r, color.b);
                    Assert.LessOrEqual(color.r, 0.10f);
                }
            }
        }

        // ============================================================== the motifs (docs/act2-subbosses-vfx.md): one each, under Akari
        // The owner's rule of 2026-12-25: the scenes stay as they are. What warns is small, and a piece as large as scenery comes only with a blow that has
        // landed. A test about such a piece runs with contacts and asks that nothing of it is there before.

        // the budget of one sub-boss motif at its busiest frame, cues and contacts together, with the signature pass's set pieces (Akari's cues run to
        // 60 particles each; the shards, coins, moons and masks are ribbons, not particles). A piece in two layers, flat and lit, counts as two.
        const int MaxLiveEffects = 18, MaxParticles = 40;

        static void AssertRestrained(ActTwoMotifRun run, string what)
        {
            Assert.IsNull(run.badMesh, what + ": an effect mesh has a non-finite vertex");
            Assert.IsFalse(run.PetalsMade, what + " made Akari's petals");
            Assert.LessOrEqual(run.maxLive, MaxLiveEffects, what + ": effects alive at once");
            Assert.LessOrEqual(run.maxParticles, MaxParticles, what + ": particles alive at once");
            for (int i = 0; i < 90 && run.LiveCount > 0; i++) run.Step();
            Assert.AreEqual(0, run.LiveCount, what + ": every effect ends once the move is over");
        }

        [Test]
        public void Courier_Fan_glint_builds_at_each_release_height_in_order_and_every_kunai_trails()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 4.5f);
            var fan = AbilityCatalog.Get(TsugumiAbilities.FanId).move;
            Assert.AreEqual(2, fan.extraThrows.Count, "high, mid and low");

            run.boss.QueueForcedMove(fan);
            // where each glint was seen last: on the frame before its knife leaves
            var glintY = new[] { float.NaN, float.NaN, float.NaN };
            var onFloor = new HashSet<object>();
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                int thrown = run.played.Count(p => p.cue == TsugumiAbilities.FanCastCue);
                var g = run.Drawn("TsugumiFanGlint");
                Assert.LessOrEqual(g.Count, 1, "one glint at a time");
                if (g.Count == 1)
                {
                    Assert.Less(thrown, 3, "none is left once the last knife has gone");
                    glintY[thrown] = g[0].center.y;
                    Vector2 hand = run.boss.rig.World(B.HandN, Vector2.zero);
                    Assert.Less(Vector2.Distance(g[0].center, hand), 0.05f, $"glint {thrown} is on the throwing hand");
                }
                foreach (var (fx, b) in run.DrawnEach("TsugumiKunaiTrail"))
                    if (b.min.y < 0.1f) onFloor.Add(fx);
                if (i > 5 && !run.boss.IsAttacking && run.context.Projectiles.Count == 0) break;
            }
            for (int k = 0; k < 3; k++) Assert.IsFalse(float.IsNaN(glintY[k]), $"a glint is lit before release {k}");
            Assert.Greater(glintY[0], glintY[1], "the high glint sits above the mid one");
            Assert.Greater(glintY[1], glintY[2], "the mid glint sits above the low one");
            Assert.AreEqual(3, run.played.Count(p => p.cue == TsugumiAbilities.FanCastCue), "three kunai thrown");
            Assert.AreEqual(1, run.Count("TsugumiFanCards"), "one hand of cards counts the knives that are left");
            Assert.AreEqual(3, run.Count("TsugumiKunaiTrail"), "one trail per kunai");
            Assert.AreEqual(1, onFloor.Count, "the low kunai, and only the low kunai, marks the floor under it");
            AssertRestrained(run, "Courier's Fan");
        }

        [Test]
        public void Slow_Hand_keeps_still_counts_from_the_click_to_the_cut_and_the_overhead_warns_on_the_raised_blade()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.0f, contacts: true);
            var slow = AbilityCatalog.Get(SayoAbilities.Slow).move;
            int beat = slow.hits[0].from, click = beat - SayoMoves.Count;
            run.boss.QueueForcedMove(slow);
            float hold = -1f, open = 0f, shut = float.MaxValue, lateLen = 0f, moon = 0f;
            int cutAt = -1, cutsOfSlow = -1, moonFrames = 0, lineFrames = 0;
            bool countEarly = false, countLeft = false, overhead = false, warnedHigh = false, warnedLate = false, lineEarly = false, moonEarly = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                var m = run.boss.move;
                int f = run.boss.moveFrame;
                if (m == slow)
                {
                    if (f >= beat && cutAt < 0) cutAt = i;
                    if (f >= 14 && f < click)
                    {
                        var still = run.Drawn("SayoHush");
                        Assert.AreEqual(1, still.Count, "lines hang still while she waits");
                        Assert.Less(Vector2.Distance(still[0].center, run.boss.rig.World(B.HandF, Vector2.zero)), 0.25f, "round her hand");
                        hold = still[0].size.magnitude;
                    }
                    var count = run.Drawn("SayoCount");
                    if (f < click && count.Count > 0) countEarly = true;
                    if (f >= beat && count.Count > 0) countLeft = true;
                    if (f >= click + 4 && f <= click + 7) foreach (var b in count) open = Mathf.Max(open, b.size.y);
                    if (f >= beat - 5 && f < beat) foreach (var b in count) shut = Mathf.Min(shut, b.size.y);
                }
                var line = run.Drawn("SayoLateLine");
                foreach (var b in line) lateLen = Mathf.Max(lateLen, b.size.magnitude);
                if (line.Count > 0) lineFrames++;
                if (line.Count > 0 && cutAt < 0) lineEarly = true;
                foreach (var b in run.Drawn("SayoSplitMoon"))
                {
                    if (run.landed == 0) moonEarly = true;
                    moonFrames++;
                    moon = Mathf.Max(moon, b.size.x);
                }
                if (m != null && m.id == SayoAbilities.Overhead)
                {
                    if (!overhead) cutsOfSlow = run.Count("SayoCut");
                    overhead = true;
                    var warn = run.Drawn("SayoOverheadWarning");
                    if (f >= 10 && f < m.hits[0].from - 4)
                    {
                        Assert.AreEqual(1, warn.Count, "the raised blade carries the warning");
                        Vector2 blade = run.boss.rig.World(B.Sword, Vector2.Lerp(run.boss.BladeBaseLocal, run.boss.BladeTipLocal, 0.55f));
                        Assert.Less(Vector2.Distance(warn[0].center, blade), 0.15f, "on the steel");
                        warnedHigh = warn[0].center.y > run.boss.rig.World(B.Chest, Vector2.zero).y;
                    }
                    if (f >= m.hits[0].from && warn.Count > 0) warnedLate = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.Greater(hold, 0f, "she waits before the click");
            Assert.Less(hold, 1f, "small, and close to her");
            Assert.IsFalse(countEarly, "nothing counts before the click");
            Assert.Greater(open, 0f, "the count opens on the click");
            Assert.Less(shut, open * 0.7f, "and closes towards the cut");
            Assert.IsFalse(countLeft, "it is gone as the cut lands");
            Assert.AreEqual(1, cutsOfSlow, "one painted cut for the swing");
            Assert.IsTrue(overhead, "Slow Hand's contact brought the overhead");
            Assert.IsTrue(warnedHigh, "the warning is up on the raised blade");
            Assert.IsFalse(warnedLate, "the warning is out as the blade comes down");
            Assert.IsFalse(lineEarly, "the late line comes behind the cut, never ahead of it");
            Assert.LessOrEqual(lineFrames, 11, "and is gone within ten frames");
            Assert.Greater(lateLen, 2f, "one long hairline along the cut");
            Assert.AreEqual(1, run.Count("SayoLateLine"), "one, and the overhead has none");
            Assert.IsFalse(moonEarly, "the scene stays as it is until the cut has landed");
            Assert.AreEqual(1, run.Count("SayoSplitMoon"), "then its moon stands behind them");
            Assert.Greater(moon, 1.5f, "a moon, not a spark");
            Assert.LessOrEqual(moonFrames, 15, "gone in a fifth of a second");
            AssertRestrained(run, "Slow Hand");
        }

        [TestCase(KasaneAbilities.Flick)]
        [TestCase(KasaneAbilities.Chain)]
        public void Ledger_Chain_lights_the_weight_stamps_one_catch_and_hands_over_to_the_sickle(string castId)
        {
            using var run = new ActTwoMotifRun(Kasane.Id, 2.3f);
            var cast = AbilityCatalog.Get(castId).move;
            int release = cast.hits[0].from;
            run.boss.QueueForcedMove(cast);
            float windupSpan = -1f;
            bool caught = false, accentAfterCatch = false, sickleWaits = false, sickle = false;
            int stampAt = -1;
            for (int i = 0; i < 220; i++)
            {
                run.Step();
                var m = run.boss.move;
                if (m == cast && windupSpan < 0f && run.boss.moveFrame >= release - 5 && run.boss.moveFrame < release - 3)
                {
                    var accent = run.Drawn("KasaneWeightAccent");
                    Assert.AreEqual(1, accent.Count, "the weight draws its wheel through the windup");
                    var b = accent[0];
                    windupSpan = Mathf.Max(b.size.x, b.size.y);
                    Assert.IsTrue(run.boss.TryChainWhipWorld(0f, out _, out var weight, out _, out _));
                    b.Expand(0.1f);
                    Assert.IsTrue(b.Contains(new Vector3(weight.x, weight.y, b.center.z)), "the wheel ends at the weight");
                }
                if (m != null && m == cast.onContact)
                {
                    int f = run.boss.moveFrame, cut = m.hits[0].from;
                    caught = true;
                    if (run.Drawn("KasaneWeightAccent").Count > 0) accentAfterCatch = true;
                    var stamp = run.Drawn("KasaneStampInk");
                    if (stamp.Count > 0 && stampAt < 0)
                    {
                        stampAt = f;
                        Vector2 chest = run.kage.rig.World(B.Chest, Vector2.zero);
                        Assert.Less(Vector2.Distance(stamp[0].center, chest), 0.15f, "the stamp is on the caught fighter");
                        Assert.Less(Mathf.Max(stamp[0].size.x, stamp[0].size.y), 0.5f, "a small stamp");
                    }
                    var teeth = run.Drawn("KasaneGoldenReap");
                    if (f < cut) Assert.IsEmpty(teeth, "nothing breaks off the hook before the reap");
                    else if (teeth.Count > 0) sickle = true;
                    foreach (var b in run.Drawn("KasaneSickleGlint"))
                    {
                        Assert.Less(b.size.magnitude, 1.2f, "a light on the sickle, not along the chain it is reeling in");
                        Assert.Less(Vector2.Distance(b.center, run.boss.rig.World(B.Sword, run.boss.BladeTipLocal - run.boss.BladeDirLocal * run.boss.BladeExtension)), 0.15f, "on its point");
                        sickleWaits = true;
                    }
                    if (f >= cut - 2) Assert.AreEqual(0, run.Drawn("KasaneStampInk").Count, "the stamp is gone before the reap");
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            if (castId == KasaneAbilities.Chain) Assert.Greater(windupSpan, 1.1f, "the full cast's turn traces a circle, and pulls");
            else Assert.Less(windupSpan, 1.1f, "the flick shows half a turn, and nothing round it");
            Assert.IsTrue(caught, "the cast caught Kage and the reap followed");
            Assert.AreEqual(1, run.played.Count(p => p.cue.EndsWith(".catch")), "one catch");
            Assert.AreEqual(1, run.Count("KasaneStampInk"), "one stamp");
            Assert.IsFalse(accentAfterCatch, "the weight's accent stops at the catch");
            Assert.IsTrue(sickleWaits, "the sickle catches the light before it reaps");
            Assert.IsTrue(sickle, "the sickle carries the reap");
            AssertRestrained(run, castId);
        }

        /// <summary>Where the live particles of <paramref name="system"/> (the scratch Vfx's "Dust", "Sparks", ...) are.</summary>
        static List<Vector2> Particles(ActTwoMotifRun run, string system)
        {
            var r = new List<Vector2>();
            foreach (var ps in run.vfx.GetComponentsInChildren<ParticleSystem>())
            {
                if (ps.name != system) continue;
                var arr = new ParticleSystem.Particle[ps.particleCount];
                int n = ps.GetParticles(arr);
                for (int i = 0; i < n; i++) r.Add(arr[i].position);
            }
            return r;
        }

        /// <summary>True when some live smoke sits within <paramref name="near"/> m of the boss's feet.</summary>
        static bool SmokeAtFeet(ActTwoMotifRun run, float near = 0.5f)
        {
            Vector2 feet = new(run.boss.Pos.x, run.boss.rig.groundY);
            return Particles(run, "Dust").Any(q => Mathf.Abs(q.x - feet.x) < near && q.y - feet.y < 0.6f);
        }

        /// <summary>True when a bank of drawn smoke (one effect, no particles) lies on the deck at the boss's feet, no higher than a shin.</summary>
        static bool BankAtFeet(ActTwoMotifRun run, string effect)
        {
            Vector2 feet = new(run.boss.Pos.x, run.boss.rig.groundY);
            return run.Drawn(effect).Any(b => b.min.x - 0.4f < feet.x && b.max.x + 0.4f > feet.x && Mathf.Abs(b.min.y - feet.y) < 0.1f && b.size.y < 0.4f);
        }

        [Test]
        public void Courier_Step_rolls_smoke_where_she_leaves_and_where_she_stops_and_cuts_once_with_each_knife()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 2.2f);
            var step = AbilityCatalog.Get(TsugumiAbilities.StepId).move;
            int off = step.motions[0].from;
            run.boss.QueueForcedMove(step);
            float leaveX = float.NaN, stopX = float.NaN, cutSpan = 0f;
            bool smokeLeaving = false, smokeStopping = false, paneBeforeHer = false;
            for (int i = 0; i < 200; i++)
            {
                int tells = run.played.Count(c => c.cue == TsugumiAbilities.StepTellCue), stops = run.played.Count(c => c.cue == TsugumiAbilities.StepArriveCue);
                run.Step();
                if (run.played.Count(c => c.cue == TsugumiAbilities.StepTellCue) > tells) { leaveX = run.boss.Pos.x; smokeLeaving = BankAtFeet(run, "TsugumiWineSmoke"); }
                // whole from the seventh frame after the tell until she sets off
                if (!float.IsNaN(leaveX) && run.boss.move == step && run.boss.moveFrame >= off - 12 && run.boss.MoveTime < off)
                    foreach (var b in run.Drawn("TsugumiGlassPane"))
                    {
                        Assert.Less(b.size.y, 1f, "the pane is the size of a letter: nothing as large as scenery stands there while she prepares");
                        float ahead = (b.center.x - run.boss.rig.World(B.Chest, Vector2.zero).x) * run.boss.facing;
                        paneBeforeHer |= Mathf.Abs(ahead - 0.5f) < 0.15f;
                    }
                if (run.played.Count(c => c.cue == TsugumiAbilities.StepArriveCue) > stops) { stopX = run.boss.Pos.x; smokeStopping = BankAtFeet(run, "TsugumiWineSmoke"); }
                foreach (var b in run.Drawn("TsugumiPrismCut")) cutSpan = Mathf.Max(cutSpan, Mathf.Max(b.size.x, b.size.y));
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsFalse(float.IsNaN(leaveX), "the tell played");
            Assert.IsFalse(float.IsNaN(stopX), "she reached the end of the step");
            Assert.Greater(Mathf.Abs(stopX - leaveX), 1.5f, "she stops well away from where she left");
            Assert.IsTrue(smokeLeaving, "smoke rolls from her feet on the tell");
            Assert.IsTrue(smokeStopping, "a second bank where she stops");
            Assert.AreEqual(2, run.Count("TsugumiPrismCut"), "one break in the air for each knife of the step's one blow");
            Assert.AreEqual(1, run.Count("TsugumiGlassPane"), "a glass pane where she leaves, and none where she stops");
            Assert.IsTrue(paneBeforeHer, "it stands before her breast until she goes through it");
            Assert.Greater(cutSpan, 0.15f, "the knives leave their mark");
            Assert.Less(cutSpan, 1.4f, "a mark, not a smear along the 17 m/s step");
            AssertRestrained(run, "Courier Step");
        }

        [Test]
        public void Half_Fang_clicks_a_count_before_the_first_cut_and_each_cut_is_painted_once()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f, contacts: true);
            var fang = AbilityCatalog.Get(SayoAbilities.Fang).move;
            int first = fang.hits[0].from, second = fang.hits[1].from, click = first - SayoMoves.Count;
            run.boss.QueueForcedMove(fang);
            bool lit = false, litAtCut = false, countLeft = false, cutEarly = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fang)
                {
                    int f = run.boss.moveFrame;
                    var g = run.Drawn("SayoClick");
                    if (!lit && f >= click + 2 && f <= click + 6)
                    {
                        Assert.AreEqual(1, g.Count, "the guard of the blade lights on the click");
                        Vector2 guard = run.boss.rig.World(B.Sword, Vector2.Lerp(run.boss.BladeBaseLocal, run.boss.BladeTipLocal, 0.12f));
                        Assert.Less(Vector2.Distance(g[0].center, guard), 0.25f, "on the kodachi, by the guard");
                        lit = true;
                    }
                    if (f >= first && g.Count > 0) litAtCut = true;
                    if (f < first && run.Count("SayoCut") > 0) cutEarly = true;
                    // a count is over on the frame its cut lands: the first one's, and after the dip the second one's
                    foreach (int cut in new[] { first, second })
                        if (f >= cut && f <= cut + 3 && run.Drawn("SayoCount").Count > 0) countLeft = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(lit, "Half Fang clicked");
            Assert.IsFalse(litAtCut, "the light is out before the cut");
            Assert.AreEqual(2, run.Count("SayoCount"), "one count from the click to the first cut, one from the dip to the second");
            Assert.IsFalse(countLeft, "each count is gone as its cut lands");
            Assert.IsFalse(cutEarly, "no cut is painted ahead of the first blow");
            Assert.AreEqual(2, run.Count("SayoCut"), "one painted cut for each of the two");
            AssertRestrained(run, "Half Fang");
        }

        [Test]
        public void Counter_Stance_holds_its_stillness_only_while_the_counter_is_live()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f);
            var counter = AbilityCatalog.Get(SayoAbilities.Counter).move;
            run.boss.QueueForcedMove(counter);
            bool held = false, late = false;
            float reach = 0f, left = 0f;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == counter)
                {
                    int f = run.boss.moveFrame;
                    var still = run.Drawn("SayoCounterStance");
                    if (f >= counter.counterFrom + 6 && f <= counter.counterTo - 2 && still.Count == 1)
                    {
                        var b = still[0];
                        held = true;
                        Assert.Greater(b.min.y, run.boss.rig.groundY + 0.4f, "off the floor");
                        Assert.Less(b.size.y, 1.5f, "close to her, no larger than she is");
                        float ahead = run.boss.facing > 0f ? b.max.x - run.boss.Pos.x : run.boss.Pos.x - b.min.x;
                        if (f <= counter.counterFrom + 9) reach = Mathf.Max(reach, ahead);
                        if (f >= counter.counterTo - 8) left = Mathf.Max(left, ahead);
                    }
                    if (f >= counter.counterTo + 4 && still.Count > 0) late = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(held, "the lunes stand before the scabbard while the counter is live");
            Assert.Greater(left, 0f, "the last of them lasts nearly to the end of the window");
            Assert.Less(left, reach - 0.1f, "the outer ones go first, so what is left of the window can be seen");
            Assert.IsFalse(late, "all are out when the window closes");
            AssertRestrained(run, "Counter Stance");
        }

        [Test]
        public void Utsushi_echo_trail_repeats_each_stroke_fainter_and_set_back()
        {
            var (_, _, boss) = SpawnBoss(Utsushi.Id);
            var root = new GameObject("EchoTrail");
            _roots.Add(root);
            var vfx = new GameObject("Vfx").AddComponent<Vfx>();
            vfx.transform.SetParent(root.transform, false);
            typeof(Vfx).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(vfx, null);
            Vfx.I = vfx;
            float now = 0f;
            SampledTrail.TestClock = () => now;
            var trail = new UtsushiEchoTrail(root.transform, Vfx.Order, boss);
            try
            {
                Mesh band = null, edge = null;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name == "UtsushiEchoTrail_0") band = mf.sharedMesh;
                    if (mf.name == "UtsushiEchoTrail_1") edge = mf.sharedMesh;
                }
                Assert.IsNotNull(band); Assert.IsNotNull(edge);
                Vector2 hand = new(0f, 1f);
                (Vector2, Vector2) Blade(float deg) { Vector2 d = KMath.Dir(deg); return (hand + d * 0.3f, hand + d * 0.8f); }

                // a six-frame cut, the tip sweeping 90° round the hand
                float last = 0f;
                for (int i = 0; i <= 6; i++)
                {
                    var (a, b) = Blade(90f - i * 15f);
                    last = now;
                    trail.Tick(true, a, b);
                    if (i == 1) Assert.AreEqual(0, edge.vertexCount + band.vertexCount, "a blade that has gone less than 0.35 m leaves nothing");
                    now += 1f / 60f;
                }
                var (ea, eb) = Blade(0f);
                trail.Tick(false, ea, eb);
                Assert.Greater(edge.vertexCount, 0, "the stroke draws its pearl edge");
                float strokeAlpha = band.colors.Max(c => c.a);
                float strokeRight = band.bounds.max.x;

                // past the stroke's own life, inside the echo's: the stroke has gone, its copy still runs
                now = last + UtsushiEchoTrail.Main + 0.03f;
                trail.Tick(false, ea, eb);
                Assert.AreEqual(0, edge.vertexCount, "the stroke itself is gone");
                Assert.Greater(band.vertexCount, 0, "its echo still runs behind it");
                Assert.Less(band.colors.Max(c => c.a), strokeAlpha * 0.7f, "the echo is fainter");
                float back = -boss.facing * Vfx.UtsushiEchoSetBack;
                Assert.Greater(band.bounds.max.x * Mathf.Sign(back), (strokeRight + back * 0.5f) * Mathf.Sign(back), "the echo is set back from the way it faces");

                now = last + UtsushiEchoTrail.Main + Vfx.UtsushiEchoDelay + 0.02f;
                trail.Tick(false, ea, eb);
                Assert.AreEqual(0, band.vertexCount, "then the echo ends too");
            }
            finally
            {
                trail.Dispose();
                Vfx.I = null;
            }
        }

        [Test]
        public void Stolen_Blink_marks_where_it_lands_leaves_a_ghost_and_clears_on_arrival()
        {
            using var run = new ActTwoMotifRun(Utsushi.Id, 3.2f);
            var blink = AbilityCatalog.Get(UtsushiAbilities.Blink).move;
            int arrive = blink.vanishTo + 1;
            run.boss.QueueForcedMove(blink);
            float markX = float.NaN;
            bool landedOnMark = false, cleared = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == blink)
                {
                    int f = run.boss.moveFrame;
                    var mark = run.Drawn("UtsushiBlinkMark");
                    if (f >= 6 && f < arrive - 2)
                    {
                        Assert.AreEqual(1, mark.Count, $"the landing spot is marked at frame {f}");
                        Assert.Less(mark[0].min.y, run.boss.rig.groundY + 0.1f, "on the floor");
                        markX = mark[0].center.x;
                    }
                    if (f >= arrive && f < arrive + 4 && !float.IsNaN(markX)) landedOnMark |= Mathf.Abs(run.boss.Pos.x - markX) < 0.1f;
                    if (f >= arrive + 8 && mark.Count == 0) cleared = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsFalse(float.IsNaN(markX), "the mark was drawn");
            Assert.IsTrue(landedOnMark, "it lands on the mark");
            Assert.IsTrue(cleared, "the mark goes once it has landed");
            Assert.AreEqual(1, run.seen.Keys.Count(k => k.EndsWith("_Ghost")), "a ghost is left where it stood");
            Assert.AreEqual(4, Doubles(run), "its double and the faint one after it, where it goes and where it comes out");
            Assert.AreEqual(1, run.Count("UtsushiShedMask"), "the borrowed mask is left where it stood");
            Assert.AreEqual(1, run.played.Count(c => c.cue == UtsushiAbilities.BlinkArriveCue), "one arrival");
            AssertRestrained(run, "Stolen Blink");
        }

        /// <summary>How many copies of the boss's own picture have been left (<see cref="FighterRig.Snapshot"/>).</summary>
        static int Doubles(ActTwoMotifRun run) => run.seen.Where(k => k.Key.EndsWith("_Ghost")).Sum(k => k.Value.Count);

        [Test]
        public void Ledger_Fang_glints_on_the_sickle_before_each_of_its_two_cuts()
        {
            using var run = new ActTwoMotifRun(Kasane.Id, 1.6f);
            var fang = AbilityCatalog.Get(KasaneAbilities.Fang).move;
            int cut = fang.hits[0].from, low = fang.hits[1].from;
            run.boss.QueueForcedMove(fang);
            int most = 0;
            bool glintInCut = false;
            float byHisEar = float.NaN, behindHisKnee = float.NaN;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fang)
                {
                    var g = run.Drawn("KasaneFangGlint");
                    most = Mathf.Max(most, g.Count);
                    int f = run.boss.moveFrame;
                    if (g.Count > 0 && fang.hits.Any(w => f >= w.from && f <= w.to)) glintInCut = true;
                    foreach (var b in g)
                    {
                        Assert.Less(Vector2.Distance(b.center, run.boss.rig.World(B.Sword, run.boss.BladeTipLocal)), 0.3f, "the glint is on the sickle");
                        if (f < cut) byHisEar = b.center.y;
                        else if (f < low) behindHisKnee = b.center.y;
                    }
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.AreEqual(2, run.Count("KasaneFangGlint"), "two glints");
            Assert.AreEqual(1, most, "one after the other");
            Assert.IsFalse(float.IsNaN(byHisEar), "one before the first cut");
            Assert.IsFalse(float.IsNaN(behindHisKnee), "one between the two");
            Assert.Greater(byHisEar, behindHisKnee + 0.3f, "each where its cut comes from: by his ear, then behind his knee");
            Assert.IsFalse(glintInCut, "each is out before its cut");
            Assert.AreEqual(2, run.Count("KasaneGoldenReap"), "teeth break off the hook on each cut");
            Assert.AreEqual(2, run.Count("KasaneLedgerRule"), "an underline ruled under each cut");
            AssertRestrained(run, "Ledger Fang");
        }

        [Test]
        public void Ledger_Step_leaves_and_returns_through_ink_smoke_and_cuts_once()
        {
            using var run = new ActTwoMotifRun(Kasane.Id, 2.4f);
            var step = AbilityCatalog.Get(KasaneAbilities.Step).move;
            run.boss.QueueForcedMove(step);
            bool leaving = false, returning = false;
            for (int i = 0; i < 200; i++)
            {
                int l = run.played.Count(c => c.cue == KasaneAbilities.StepLeaveCue), r = run.played.Count(c => c.cue == KasaneAbilities.StepReturnCue);
                run.Step();
                if (run.played.Count(c => c.cue == KasaneAbilities.StepLeaveCue) > l) leaving = SmokeAtFeet(run);
                if (run.played.Count(c => c.cue == KasaneAbilities.StepReturnCue) > r) returning = SmokeAtFeet(run);
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(leaving, "smoke where he leaves");
            Assert.IsTrue(returning, "smoke where he reappears");
            Assert.AreEqual(2, run.Count("KasaneLedgerPage"), "loose leaves of the ledger where he leaves and where he reappears");
            Assert.AreEqual(1, run.Count("KasaneGoldenReap"), "teeth break off the hook on his one cut");
            AssertRestrained(run, "Ledger Step");
        }

        [Test]
        public void Act_II_presence_phase_bursts_and_contacts_stay_small()
        {
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id })
            {
                using var run = new ActTwoMotifRun(id, 1.5f);
                var v = run.vfx;
                Vector2 p = run.kage.rig.World(B.Chest, Vector2.zero), d = Vector2.left;
                void Then(System.Action a) { a(); for (int i = 0; i < 30; i++) run.Step(); }
                // the phase-one presence draws nothing
                v.TsugumiAura(run.boss, 0); v.SayoAura(run.boss, 0); v.UtsushiAura(run.boss, 0); v.KasaneAura(run.boss, 0);
                Assert.AreEqual(0, run.LiveCount, id + ": no phase-one presence");
                Assert.AreEqual(0, run.vfx.GetComponentsInChildren<ParticleSystem>().Sum(ps => ps.particleCount), id + ": no phase-one motes");
                switch (id)
                {
                    case Tsugumi.Id:
                        Then(() => v.TsugumiPhaseBurst(run.boss)); Then(() => v.TsugumiNick(p, d, true)); Then(() => v.TsugumiGuardFlick(p, d));
                        Assert.AreEqual(2, run.Count("TsugumiVialCrack"), "both hat vials crack as her second phase begins");
                        Assert.AreEqual(1, run.Count("TsugumiVialBurst"), "the heavy hit breaks a vial");
                        for (int i = 0; i < 12; i++) { v.TsugumiAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    case Sayo.Id:
                        Then(() => v.SayoPhaseBurst(run.boss)); Then(() => v.SayoNick(p, d, true)); Then(() => v.SayoGuardTick(p, d));
                        Assert.AreEqual(1, run.Count("SayoEyes"), "one hairline of silver opens across her eyes as Second Hand begins, and nothing else");
                        for (int i = 0; i < 12; i++) { v.SayoAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    case Utsushi.Id:
                        Then(() => v.UtsushiPhaseBurst(run.boss)); Then(() => v.UtsushiNick(p, d, true)); Then(() => v.UtsushiGuardTick(p, d));
                        Assert.AreEqual(2, Doubles(run), "two outlines of itself close on its body as Borrowed Blade begins");
                        Assert.AreEqual(1, run.Count("UtsushiMaskCrack"), "the heavy hit cracks a mask");
                        for (int i = 0; i < 12; i++) { v.UtsushiAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    default:
                        Then(() => v.KasanePhaseBurst(run.boss)); Then(() => v.KasaneIronHit(p, d, true)); Then(() => v.KasaneGuardSparks(p, d));
                        Assert.AreEqual(1, run.Count("KasaneBalanceBeam"), "two small pans dip on his iron as Balanced Accounts begins");
                        Then(() => v.KasaneLedgerStamp(null, p)); Then(() => v.KasaneCatch(null, p));
                        var great = new HitWindow { knockdown = true, heavy = true, points = new[] { HitPoint.Blade } };
                        Then(() => run.boss.Look.Quake(run.boss, new Vector2(p.x, run.boss.rig.groundY))); Then(() => run.boss.Look.Block(run.boss, p, d, great));
                        Assert.Zero(run.Count("KasaneCrater"), "missed or guarded, a great blow leaves a flat mark");
                        Then(() => run.boss.Look.Hit(run.boss, p, d, great, false));
                        Assert.AreEqual(1, run.Count("KasaneCrater"), "the deck breaks once it has hit");
                        run.Step();
                        run.Step();
                        Assert.IsEmpty(run.Drawn("KasaneCrater"), "and is whole again half a second later");
                        for (int i = 0; i < 12; i++) { v.KasaneAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                }
                AssertRestrained(run, id + " presence and contacts");
            }
        }

        // ============================================================== the signature pass (docs/act2-subbosses-vfx.md, "Signature pass")

        [Test]
        public void Return_to_Sender_gathers_shards_into_a_vial_on_the_knife_and_returns_it_down_one_long_line_when_it_lands()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 4.5f, contacts: true);
            var lunge = AbilityCatalog.Get(TsugumiAbilities.LungeId).move;
            int cut = lunge.hits[0].from;
            run.boss.QueueForcedMove(lunge);
            bool gathered = false, glassAfterCut = false, lineEarly = false;
            float lineLen = 0f, wide = 0f, close = float.NaN;
            int wingFrames = 0;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                var line = run.Drawn("TsugumiReturnLine");
                int wings = run.Drawn("TsugumiPrismWings").Count;
                if (wings > 0) wingFrames++;
                if (run.landed == 0 && line.Count + wings > 0) lineEarly = true;
                foreach (var b in line) lineLen = Mathf.Max(lineLen, b.size.x);
                if (run.boss.move == lunge)
                {
                    int f = run.boss.moveFrame;
                    var shards = run.Drawn("TsugumiReturnShards");
                    var vial = run.Drawn("TsugumiReturnVial");
                    foreach (var b in shards) { close = b.size.magnitude; wide = Mathf.Max(wide, close); }
                    if (!gathered && f >= cut - 2 && f < cut)
                    {
                        Assert.AreEqual(1, vial.Count, "the vial is on the knife just before the cut");
                        Vector2 knife = run.boss.rig.World(B.Sword, Vector2.Lerp(run.boss.BladeBaseLocal, run.boss.BladeTipLocal, 0.55f));
                        Assert.Less(Vector2.Distance(vial[0].center, knife), 0.1f, "gathered on the blade");
                        Assert.Less(Mathf.Max(vial[0].size.x, vial[0].size.y), 0.7f, "small, and on the weapon");
                        Assert.IsEmpty(shards, "the shards have all gone into it");
                        gathered = true;
                    }
                    if (f >= cut + 1 && shards.Count + vial.Count > 0) glassAfterCut = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.Greater(wide, 0f, "shards come out of the air");
            Assert.Less(close, wide * 0.8f, "and close on the knife");
            Assert.IsTrue(gathered, "they gathered into a vial");
            Assert.IsFalse(glassAfterCut, "the vial goes with the cut");
            Assert.AreEqual(1, run.landed, "the thrust landed");
            Assert.IsFalse(lineEarly, "nothing runs across the stage before it has, and no wings stand on it");
            Assert.AreEqual(1, run.Count("TsugumiPrismWings"), "her wings burst as it does");
            Assert.LessOrEqual(wingFrames, 28, "and are gone within half a second");
            Assert.AreEqual(1, run.Count("TsugumiReturnLine"), "then it is returned");
            Assert.Greater(lineLen, 2f, "one long line along the thrust");
            AssertRestrained(run, "Return to Sender");
        }

        [Test]
        public void A_heavy_hit_breaks_a_vial_whose_shards_fall_to_the_floor_and_whose_memory_rises()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 1.5f);
            float floor = run.kage.rig.groundY;
            Vector2 p = run.kage.rig.World(B.Chest, Vector2.zero);
            run.vfx.TsugumiNick(p, Vector2.left, false, floor);
            for (int i = 0; i < 5; i++) run.Step();
            Assert.AreEqual(0, run.Count("TsugumiVialBurst"), "a light hit breaks no vial");
            run.vfx.TsugumiNick(p, Vector2.left, true, floor);
            float lowest = float.MaxValue, highest = float.MinValue;
            for (int i = 0; i < 50; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("TsugumiVialBurst")) lowest = Mathf.Min(lowest, b.min.y);
                foreach (var b in run.Drawn("TsugumiMemoryThread")) highest = Mathf.Max(highest, b.max.y);
            }
            Assert.AreEqual(1, run.Count("TsugumiVialBurst"), "one vial breaks");
            Assert.Less(lowest, p.y - 0.25f, "its shards fall");
            Assert.GreaterOrEqual(lowest, floor - 0.2f, "and stop at the floor: a piece lies there round its own middle, and none is longer than 0.2 m");
            Assert.Greater(highest, p.y + 0.4f, "the memory rises out of the break");
            AssertRestrained(run, "Vial Burst");
        }

        [Test]
        public void Kaeshi_splits_its_moon_when_it_lands_and_has_no_late_line()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f, contacts: true);
            var answer = AbilityCatalog.Get(SayoAbilities.Answer).move;
            run.boss.QueueForcedMove(answer);
            float whole = 0f, parted = 0f;
            int moonFrames = 0;
            bool moonEarly = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("SayoSplitMoon"))
                {
                    if (run.landed == 0) moonEarly = true;
                    if (moonFrames++ == 0) whole = b.size.x;
                    parted = Mathf.Max(parted, b.size.x);
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsFalse(moonEarly, "the scene stays as it is until the cut has landed");
            Assert.AreEqual(1, run.Count("SayoSplitMoon"), "then its moon stands behind the two of them");
            Assert.Greater(whole, 1.2f, "a moon, not a spark");
            Assert.Greater(parted, whole + 0.15f, "the cut parts it and the halves slide apart");
            Assert.LessOrEqual(moonFrames, 15, "and it is gone in a fifth of a second");
            Assert.Zero(run.Count("SayoLateLine"), "the moon says it all: she has him at arm's length");
            AssertRestrained(run, "Kaeshi");
        }

        [Test]
        public void Stolen_Fang_counts_its_cuts_with_small_masks_that_break_one_after_the_other()
        {
            using var run = new ActTwoMotifRun(Utsushi.Id, 1.6f);
            var fang = AbilityCatalog.Get(UtsushiAbilities.Fang).move;
            int first = fang.hits[0].from;
            run.boss.QueueForcedMove(fang);
            bool hung = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                // all three hang by the fourteenth frame, and none is let go before the third frame ahead of its cut
                if (run.boss.move == fang && run.boss.moveFrame >= 14 && run.boss.moveFrame <= first - 5)
                {
                    var masks = run.Drawn("UtsushiChorus");
                    Assert.AreEqual(1, masks.Count, $"the masks hang at frame {run.boss.moveFrame}");
                    Assert.Greater(masks[0].min.y, run.boss.rig.World(B.Head, Vector2.zero).y, "higher than its head, over the gap between the two");
                    Assert.Less(Mathf.Max(masks[0].size.x, masks[0].size.y), 1.3f, "small and close to it: no light falls on the stage while it prepares");
                    hung = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(hung, "the masks count through the tell");
            Assert.IsEmpty(run.Drawn("UtsushiChorus"), "the last has broken and fallen by the end of the move");
            Assert.AreEqual(1, run.Count("UtsushiChorus"), "one count for the move");
            Assert.AreEqual(1, run.Count("UtsushiFangGlint"), "the light runs up the blades");
            Assert.AreEqual(fang.hits.Count, run.Count("UtsushiMirrorCut"), "and every cut is said again");
            AssertRestrained(run, "Stolen Fang");
        }

        [Test]
        public void Borrowed_Cut_reaches_threads_from_Kage_to_Utsushi_and_snaps_them()
        {
            var copy = AbilityCatalog.Get(UtsushiAbilities.Copy)?.move;
            if (copy == null) Assert.Ignore("Borrowed Face is off in this tuning");
            using var run = new ActTwoMotifRun(Utsushi.Id, 2f);
            run.boss.QueueForcedMove(copy);
            bool spanned = false;
            for (int i = 0; i < 120; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("UtsushiStolenThreads"))
                    spanned |= b.min.x < run.kage.Pos.x + 0.3f && b.max.x > run.boss.Pos.x - 0.3f;
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.AreEqual(1, run.Count("UtsushiStolenThreads"), "one set of threads");
            Assert.IsTrue(spanned, "the threads run from Kage to it");
            AssertRestrained(run, "Borrowed Cut");
        }

        [Test]
        public void The_weight_spills_mon_coins_that_bounce_once_and_lie_flat_on_the_floor()
        {
            using (var cast = new ActTwoMotifRun(Kasane.Id, 1.6f))
            {
                Assert.AreEqual(0, KasaneLook.CoinsFor(cast.boss, false), "an ordinary blow spills nothing");
                Assert.AreEqual(3, KasaneLook.CoinsFor(cast.boss, true), "a heavy one spills three");
                cast.boss.QueueForcedMove(AbilityCatalog.Get(KasaneAbilities.Chain).move);
                cast.Step();
                cast.Step();
                Assert.AreEqual(KasaneAbilities.Chain, cast.boss.move?.id);
                Assert.AreEqual(6, KasaneLook.CoinsFor(cast.boss, false), "the full cast's weight spills six");
            }

            using var run = new ActTwoMotifRun(Kasane.Id, 1.6f);
            float floor = run.kage.rig.groundY;
            Vector2 p = run.kage.rig.World(B.Chest, Vector2.zero);
            run.vfx.KasaneCoinSpill(p, Vector2.left, 6, floor);
            float highest = float.MinValue;
            for (int i = 0; i < 72; i++)
            {
                run.Step();
                var coins = run.Drawn("KasaneCoins");
                if (i < 12) foreach (var b in coins) highest = Mathf.Max(highest, b.max.y);
                if (i == 70)
                {
                    Assert.AreEqual(1, coins.Count, "the coins are still there");
                    Assert.Less(coins[0].max.y, floor + 0.07f, "lying flat on the floor");
                    Assert.GreaterOrEqual(coins[0].min.y, floor - 0.01f, "not through it");
                }
            }
            Assert.Greater(highest, p.y + 0.1f, "they burst up off the contact first");
            Assert.AreEqual(1, run.Count("KasaneCoins"), "one spill");
            AssertRestrained(run, "Coin spill");
        }
    }
}
