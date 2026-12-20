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
            boss.health = boss.maxHealth * 0.49f;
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
                (Tsugumi.Id, new[] { Vfx.TsugumiGlint, Vfx.TsugumiGlintDeep }),
                (Sayo.Id, new[] { Vfx.SayoEdge, Vfx.SayoEdgeDeep }),
                (Utsushi.Id, new[] { Vfx.UtsushiEcho }),
                (Kasane.Id, new[] { Vfx.KasaneSickle, Vfx.KasaneLedgerRed, Vfx.KasaneLedgerEdge }),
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
            boss.health = boss.maxHealth * 0.49f;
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

        // the budget of one sub-boss motif at its busiest frame, cues and contacts together, with the signature pass's set pieces (Akari's cues run to
        // 60 particles each; the shards, coins, bands and masks are ribbons, not particles)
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
            var releases = new List<int> { fan.projectileFrame };
            releases.AddRange(fan.extraThrows.Select(t => t.frame));
            Assert.AreEqual(3, releases.Count, "high, mid and low");

            run.boss.QueueForcedMove(fan);
            var glintY = new float[3];
            var onFloor = new HashSet<object>();
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fan)
                    for (int k = 0; k < 3; k++)
                        if (run.boss.moveFrame == releases[k] - 1)
                        {
                            var g = run.Drawn("TsugumiFanGlint");
                            Assert.AreEqual(1, g.Count, $"the glint is lit the frame before release {k}");
                            glintY[k] = g[0].center.y;
                            Vector2 hand = run.boss.rig.World(B.HandN, run.boss.NearBladeBaseLocal);
                            Assert.Less(Vector2.Distance(g[0].center, hand), 0.05f, $"glint {k} is on the throwing hand");
                        }
                foreach (var (fx, b) in run.DrawnEach("TsugumiKunaiTrail"))
                    if (b.min.y < 0.1f) onFloor.Add(fx);
                if (i > 5 && !run.boss.IsAttacking && run.context.Projectiles.Count == 0) break;
            }
            Assert.Greater(glintY[0], glintY[1], "the high glint sits above the mid one");
            Assert.Greater(glintY[1], glintY[2], "the mid glint sits above the low one");
            Assert.AreEqual(3, run.played.Count(p => p.cue == TsugumiAbilities.FanCastCue), "three kunai thrown");
            Assert.AreEqual(3, run.Count("TsugumiKunaiTrail"), "one trail per kunai");
            Assert.AreEqual(1, onFloor.Count, "the low kunai, and only the low kunai, marks the floor under it");
            AssertRestrained(run, "Courier's Fan");
        }

        [Test]
        public void Slow_Hand_holds_a_thin_line_traces_one_arc_and_the_overhead_warns_on_the_raised_hands()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.0f);
            var slow = AbilityCatalog.Get(SayoAbilities.Slow).move;
            int beat = slow.hits[0].from;
            run.boss.QueueForcedMove(slow);
            float holdLen = 0f, arcSpan = 0f, lateLen = 0f;
            bool overhead = false, warnedHigh = false, warnedLate = false, lineEarly = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                var m = run.boss.move;
                foreach (var b in run.Drawn("SayoLateLine")) lateLen = Mathf.Max(lateLen, b.size.magnitude);
                if (m == slow && run.boss.moveFrame < beat + 3 && run.Drawn("SayoLateLine").Count > 0) lineEarly = true;
                if (m == slow && run.boss.moveFrame == 20)
                {
                    var hold = run.Drawn("BladeHoldArc");
                    Assert.AreEqual(1, hold.Count, "the line is held mid-windup");
                    holdLen = hold[0].size.magnitude;
                }
                // the cut: the overhead takes the move on the contact frame, and the arc carries on fading through its first frames
                if ((m == slow && run.boss.moveFrame >= beat) || (m != null && m.id == SayoAbilities.Overhead && run.boss.moveFrame <= 3))
                    foreach (var b in run.Drawn("BladeHoldArc")) arcSpan = Mathf.Max(arcSpan, b.size.magnitude);
                if (m != null && m.id == SayoAbilities.Overhead)
                {
                    overhead = true;
                    var warn = run.Drawn("SayoOverheadWarning");
                    int f = run.boss.moveFrame, off = m.hits[0].from - 4;
                    if (f == 10)
                    {
                        Assert.AreEqual(1, warn.Count, "the raised hands carry the warning");
                        Vector2 hands = Vector2.Lerp(run.boss.rig.World(B.HandF, run.boss.rig.def.fistLocal), run.boss.rig.World(B.HandN, run.boss.rig.def.fistLocal), 0.5f);
                        Assert.Less(Vector2.Distance(warn[0].center, hands), 0.12f, "on the hands");
                        warnedHigh = warn[0].center.y > run.boss.rig.World(B.Chest, Vector2.zero).y;
                    }
                    if (f >= off + 2 && warn.Count > 0) warnedLate = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.Greater(holdLen, 0.2f, "a line along the kodachi");
            Assert.Greater(arcSpan, holdLen * 0.8f, "the cut leaves an arc");
            Assert.IsTrue(overhead, "Slow Hand's contact brought the overhead");
            Assert.IsTrue(warnedHigh, "the warning is up on the raised hands");
            Assert.IsFalse(warnedLate, "the warning is out before the blade comes down");
            Assert.IsFalse(lineEarly, "the late line comes after the cut");
            Assert.Greater(lateLen, 2f, "one long hairline along the cut");
            Assert.AreEqual(1, run.Count("SayoStrobe"), "the swing is stamped as a strobe");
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
            bool caught = false, accentAfterCatch = false, sickle = false;
            int stampAt = -1;
            for (int i = 0; i < 220; i++)
            {
                run.Step();
                var m = run.boss.move;
                if (m == cast && windupSpan < 0f && run.boss.moveFrame >= release - 5 && run.boss.moveFrame < release - 3)
                {
                    var accent = run.Drawn("KasaneWeightAccent");
                    Assert.AreEqual(1, accent.Count, "the weight is lit through the windup");
                    windupSpan = Mathf.Max(accent[0].size.x, accent[0].size.y);
                    Assert.IsTrue(run.boss.TryChainWhipWorld(0f, out _, out var weight, out _, out _));
                    Assert.IsTrue(accent[0].Contains(new Vector3(weight.x, weight.y, accent[0].center.z)), "the accent rides the weight");
                }
                if (m != null && m == cast.onContact)
                {
                    caught = true;
                    if (run.Drawn("KasaneWeightAccent").Count > 0) accentAfterCatch = true;
                    var stamp = run.Drawn("KasaneStampInk");
                    if (stamp.Count > 0 && stampAt < 0)
                    {
                        stampAt = run.boss.moveFrame;
                        Vector2 chest = run.kage.rig.World(B.Chest, Vector2.zero);
                        Assert.Less(Vector2.Distance(stamp[0].center, chest), 0.15f, "the stamp is on the caught fighter");
                        Assert.Less(Mathf.Max(stamp[0].size.x, stamp[0].size.y), 0.5f, "a small stamp");
                    }
                    if (run.boss.moveFrame == m.hits[0].from && run.Drawn("BladeHoldArc").Count > 0) sickle = true;
                    if (run.boss.moveFrame >= 6 && run.boss.moveFrame < m.hits[0].from - 3)
                        foreach (var b in run.Drawn("BladeHoldArc"))
                            Assert.Less(b.size.magnitude, 1f, "the held line lies on the sickle, not along the chain it is reeling in");
                    if (run.boss.moveFrame >= m.hits[0].from - 2) Assert.AreEqual(0, run.Drawn("KasaneStampInk").Count, "the stamp is gone before the reap");
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            if (castId == KasaneAbilities.Chain) Assert.Greater(windupSpan, 0.7f, "the full cast's turn traces a circle");
            else Assert.Less(windupSpan, 0.35f, "the flick shows only a point on the weight");
            Assert.IsTrue(caught, "the cast caught Kage and the reap followed");
            Assert.AreEqual(1, run.played.Count(p => p.cue.EndsWith(".catch")), "one catch");
            Assert.AreEqual(1, run.Count("KasaneStampInk"), "one stamp");
            Assert.IsFalse(accentAfterCatch, "the weight's accent stops at the catch");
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

        [Test]
        public void Courier_Step_curls_smoke_where_she_leaves_and_where_she_stops_and_cuts_one_short_arc()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 2.2f);
            var step = AbilityCatalog.Get(TsugumiAbilities.StepId).move;
            run.boss.QueueForcedMove(step);
            float leaveX = float.NaN, stopX = float.NaN, arcSpan = 0f;
            bool smokeLeaving = false, smokeStopping = false, paneAtLeave = false;
            for (int i = 0; i < 200; i++)
            {
                int tells = run.played.Count(c => c.cue == TsugumiAbilities.StepTellCue), stops = run.played.Count(c => c.cue == TsugumiAbilities.StepArriveCue);
                run.Step();
                if (run.played.Count(c => c.cue == TsugumiAbilities.StepTellCue) > tells) { leaveX = run.boss.Pos.x; smokeLeaving = SmokeAtFeet(run); }
                if (!float.IsNaN(leaveX) && run.boss.move == step && Mathf.Abs(run.boss.Pos.x - leaveX) < 0.05f)
                    foreach (var b in run.Drawn("TsugumiGlassPane")) paneAtLeave |= b.min.x < leaveX && b.max.x > leaveX && b.size.y > 1f;
                if (run.played.Count(c => c.cue == TsugumiAbilities.StepArriveCue) > stops) { stopX = run.boss.Pos.x; smokeStopping = SmokeAtFeet(run); }
                foreach (var b in run.Drawn("BladeArc")) arcSpan = Mathf.Max(arcSpan, Mathf.Max(b.size.x, b.size.y));
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsFalse(float.IsNaN(leaveX), "the tell played");
            Assert.IsFalse(float.IsNaN(stopX), "she reached the end of the step");
            Assert.Greater(Mathf.Abs(stopX - leaveX), 1.5f, "she stops well away from where she left");
            Assert.IsTrue(smokeLeaving, "smoke curls at her feet on the tell");
            Assert.IsTrue(smokeStopping, "a second curl where she stops");
            Assert.AreEqual(1, run.Count("BladeArc"), "one arc for the step's one blow");
            Assert.AreEqual(2, run.Count("TsugumiGlassPane"), "a glass pane where she leaves and one where she stops");
            Assert.IsTrue(paneAtLeave, "the first pane stands where she left");
            Assert.Greater(arcSpan, 0.15f, "the knife leaves an arc");
            Assert.Less(arcSpan, 1.4f, "an arc, not a smear along the 17 m/s step");
            AssertRestrained(run, "Courier Step");
        }

        [Test]
        public void Half_Fang_glints_on_the_low_blade_before_the_first_cut_and_each_cut_leaves_an_arc()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f);
            var fang = AbilityCatalog.Get(SayoAbilities.Fang).move;
            int first = fang.hits[0].from;
            run.boss.QueueForcedMove(fang);
            bool glinted = false, glintAtCut = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fang)
                {
                    int f = run.boss.moveFrame;
                    var g = run.Drawn("SayoFangGlint");
                    if (!glinted && f >= first - 5 && f <= first - 3)
                    {
                        Assert.AreEqual(1, g.Count, "the blade glints before the first cut");
                        Vector2 tip = run.boss.rig.World(B.Sword, run.boss.BladeTipLocal);
                        Assert.Less(Vector2.Distance(g[0].center, tip), 0.2f, "on the kodachi");
                        glinted = true;
                    }
                    if (f >= first && g.Count > 0) glintAtCut = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(glinted, "Half Fang glinted");
            Assert.IsFalse(glintAtCut, "the glint is out before the cut");
            Assert.AreEqual(2, run.Count("BladeArc"), "one arc for each of the two cuts");
            Assert.AreEqual(2, run.Count("SayoStrobe"), "each cut is stamped as a strobe of still lines");
            AssertRestrained(run, "Half Fang");
        }

        [Test]
        public void Counter_Stance_holds_its_stillness_only_while_the_counter_is_live()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f);
            var counter = AbilityCatalog.Get(SayoAbilities.Counter).move;
            run.boss.QueueForcedMove(counter);
            bool held = false, late = false, banded = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == counter)
                {
                    int f = run.boss.moveFrame;
                    var still = run.Drawn("SayoCounterStance");
                    var bands = run.Drawn("SayoKasumiBand");
                    if (f >= counter.counterFrom + 6 && f <= counter.counterTo - 2 && still.Count == 1) held = true;
                    if (f >= counter.counterFrom + 6 && f <= counter.counterTo - 2 && bands.Count == 1)
                        banded = bands[0].size.x > 1.2f && bands[0].min.y > run.boss.rig.groundY + 0.4f;
                    if (f >= counter.counterTo + 4 && (still.Count > 0 || bands.Count > 0)) late = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(held, "the stance's hairline is drawn while the counter is live");
            Assert.IsTrue(banded, "two kasumi bands hold behind her while the counter is live, off the floor");
            Assert.IsFalse(late, "both go out when the window closes");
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
                Assert.Less(band.colors.Max(c => c.a), strokeAlpha * 0.5f, "the echo is fainter");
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
            Assert.AreEqual(1, run.Count("UtsushiShedMask"), "the borrowed mask is left where it stood");
            Assert.AreEqual(1, run.played.Count(c => c.cue == UtsushiAbilities.BlinkArriveCue), "one arrival");
            AssertRestrained(run, "Stolen Blink");
        }

        [Test]
        public void Ledger_Fang_glints_twice_on_the_sickle_before_its_two_cuts()
        {
            using var run = new ActTwoMotifRun(Kasane.Id, 1.6f);
            var fang = AbilityCatalog.Get(KasaneAbilities.Fang).move;
            int cut = fang.hits[0].from;
            run.boss.QueueForcedMove(fang);
            int most = 0;
            bool lateGlint = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fang)
                {
                    var g = run.Drawn("KasaneFangGlint");
                    most = Mathf.Max(most, g.Count);
                    if (run.boss.moveFrame >= cut && g.Count > 0) lateGlint = true;
                    foreach (var b in g)
                        Assert.Less(Vector2.Distance(b.center, run.boss.rig.World(B.Sword, run.boss.BladeTipLocal)), 0.3f, "the glint is on the sickle");
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.AreEqual(2, run.Count("KasaneFangGlint"), "two glints");
            Assert.AreEqual(1, most, "one after the other");
            Assert.IsFalse(lateGlint, "both are out before the first cut");
            Assert.AreEqual(2, run.Count("BladeArc"), "one arc for each cut");
            Assert.AreEqual(2, run.Count("KasaneLedgerRule"), "an underline ruled under each cut");
            AssertRestrained(run, "Ledger Fang");
        }

        [Test]
        public void Ledger_Step_leaves_and_returns_through_ink_smoke_and_cuts_one_arc()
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
            Assert.AreEqual(2, run.Count("KasaneLedgerPage"), "a ledger page where he leaves and one where he reappears");
            Assert.AreEqual(1, run.Count("BladeArc"), "one arc for the cut");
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
                        Assert.AreEqual(1, run.Count("SayoKasumiWipe"), "kasumi bands sweep across her as Second Hand begins");
                        for (int i = 0; i < 12; i++) { v.SayoAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    case Utsushi.Id:
                        Then(() => v.UtsushiPhaseBurst(run.boss)); Then(() => v.UtsushiNick(p, d, true)); Then(() => v.UtsushiGuardTick(p, d));
                        Assert.AreEqual(1, run.Count("UtsushiCurtain"), "a curtain is drawn across it as Borrowed Blade begins");
                        Assert.AreEqual(1, run.Count("UtsushiMaskCrack"), "the heavy hit cracks a mask");
                        for (int i = 0; i < 12; i++) { v.UtsushiAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    default:
                        Then(() => v.KasanePhaseBurst(run.boss)); Then(() => v.KasaneIronHit(p, d, true)); Then(() => v.KasaneGuardSparks(p, d));
                        Assert.AreEqual(1, run.Count("KasaneBalanceBeam"), "the balance hangs over him as Balanced Accounts begins");
                        Then(() => v.KasaneLedgerStamp(null, p)); Then(() => v.KasaneCatch(null, p));
                        for (int i = 0; i < 12; i++) { v.KasaneAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                }
                AssertRestrained(run, id + " presence and contacts");
            }
        }

        // ============================================================== the signature pass (docs/act2-subbosses-vfx.md, "Signature pass")

        [Test]
        public void Return_to_Sender_gathers_shards_into_a_vial_on_the_knife_and_returns_it_down_one_long_line()
        {
            using var run = new ActTwoMotifRun(Tsugumi.Id, 4.5f);
            var lunge = AbilityCatalog.Get(TsugumiAbilities.LungeId).move;
            int cut = lunge.hits[0].from;
            run.boss.QueueForcedMove(lunge);
            bool gathered = false, shardsAfterCut = false;
            float lineLen = 0f;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == lunge)
                {
                    int f = run.boss.moveFrame;
                    var shards = run.Drawn("TsugumiReturnShards");
                    if (!gathered && f >= cut - 2 && f < cut)
                    {
                        Assert.AreEqual(1, shards.Count, "the vial is on the knife just before the cut");
                        Vector2 knife = run.boss.rig.World(B.Sword, Vector2.Lerp(run.boss.BladeBaseLocal, run.boss.BladeTipLocal, 0.6f));
                        Assert.Less(Vector2.Distance(shards[0].center, knife), 0.3f, "gathered on the blade");
                        Assert.Less(shards[0].size.magnitude, 0.6f, "drawn in close, no longer spread round her");
                        gathered = true;
                    }
                    if (f >= cut + 1 && shards.Count > 0) shardsAfterCut = true;
                }
                foreach (var b in run.Drawn("NeedleBody")) lineLen = Mathf.Max(lineLen, b.size.x);
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(gathered, "the shards gathered into a vial");
            Assert.IsFalse(shardsAfterCut, "the vial is returned on the cut");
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
            Assert.GreaterOrEqual(lowest, floor - 0.1f, "and stop at the floor");
            Assert.Greater(highest, p.y + 0.4f, "the memory rises out of the break");
            AssertRestrained(run, "Vial Burst");
        }

        [Test]
        public void Kaeshi_cuts_the_kasumi_bands_and_its_late_line_follows_the_cut()
        {
            using var run = new ActTwoMotifRun(Sayo.Id, 1.3f);
            var answer = AbilityCatalog.Get(SayoAbilities.Answer).move;
            int cut = answer.hits[0].from;
            run.boss.QueueForcedMove(answer);
            float whole = 0f, parted = 0f, line = 0f;
            bool lineBeforeCut = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                var bands = run.Drawn("SayoBandsCut");
                bool before = run.boss.move == answer && run.boss.moveFrame < cut;
                if (before && bands.Count == 1) whole = Mathf.Max(whole, bands[0].size.x);
                if (before && run.Drawn("SayoLateLine").Count > 0) lineBeforeCut = true;
                if (!before && bands.Count == 1) parted = Mathf.Max(parted, bands[0].size.x);
                foreach (var b in run.Drawn("SayoLateLine")) line = Mathf.Max(line, b.size.magnitude);
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.Greater(whole, 1.2f, "the stance's bands hold until the cut");
            Assert.Greater(parted, whole + 0.2f, "the cut parts them and the halves slide apart");
            Assert.IsFalse(lineBeforeCut, "the late line comes after the cut");
            Assert.Greater(line, 2f, "one long hairline along the cut");
            AssertRestrained(run, "Kaeshi");
        }

        [Test]
        public void Stolen_Fang_readies_under_a_spotlight_that_goes_out_on_the_cut()
        {
            using var run = new ActTwoMotifRun(Utsushi.Id, 1.6f);
            var fang = AbilityCatalog.Get(UtsushiAbilities.Fang).move;
            int first = fang.hits[0].from;
            run.boss.QueueForcedMove(fang);
            bool lit = false, late = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                if (run.boss.move == fang)
                {
                    int f = run.boss.moveFrame;
                    var spot = run.Drawn("UtsushiSpotlight");
                    if (f >= 7 && f <= first - 2 && spot.Count == 1)
                        lit |= spot[0].min.x < run.boss.Pos.x && spot[0].max.x > run.boss.Pos.x && spot[0].min.y < run.boss.rig.groundY + 0.05f
                            && spot[0].max.y > run.boss.rig.World(B.Head, Vector2.zero).y + 1f;
                    if (f >= first + 4 && spot.Count > 0) late = true;
                }
                if (i > 5 && !run.boss.IsAttacking) break;
            }
            Assert.IsTrue(lit, "a cone of light from above falls on it through the tell");
            Assert.IsFalse(late, "the light goes out on the cut");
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
