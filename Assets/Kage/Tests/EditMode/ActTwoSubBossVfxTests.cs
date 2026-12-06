using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Verifies Act II Crimson Blossom sub-boss redesign (Tsugumi, Sayo, Kasane):
    /// dedicated CombatLooks, HDR emissive &amp; flowing rig parts, cue registration,
    /// SubBossAura attachment &amp; Phase 2 escalation, and intact gameplay skeletons.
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
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Kasane.Id })
                CharacterCatalog.Get(id);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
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
            Assert.IsInstanceOf<KasaneLook>(CombatLook.For(Kasane.Id));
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

        // the budget of one sub-boss motif at its busiest frame, cues and contacts together (Akari's cues run to 60 particles each)
        const int MaxLiveEffects = 8, MaxParticles = 24;

        static void AssertRestrained(ActTwoMotifRun run, string what)
        {
            Assert.IsNull(run.badMesh, what + ": an effect mesh has a non-finite vertex");
            Assert.IsFalse(run.PetalsMade, what + " made Akari's petals");
            Assert.LessOrEqual(run.maxLive, MaxLiveEffects, what + ": effects alive at once");
            Assert.LessOrEqual(run.maxParticles, MaxParticles, what + ": particles alive at once");
            for (int i = 0; i < 60 && run.Live.Count > 0; i++) run.Step();
            Assert.AreEqual(0, run.Live.Count, what + ": every effect ends once the move is over");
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
            float holdLen = 0f, arcSpan = 0f;
            bool overhead = false, warnedHigh = false, warnedLate = false;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                var m = run.boss.move;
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

        [Test]
        public void Act_II_presence_phase_bursts_and_contacts_stay_small()
        {
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Kasane.Id })
            {
                using var run = new ActTwoMotifRun(id, 1.5f);
                var v = run.vfx;
                Vector2 p = run.kage.rig.World(B.Chest, Vector2.zero), d = Vector2.left;
                void Then(System.Action a) { a(); for (int i = 0; i < 30; i++) run.Step(); }
                // the phase-one presence draws nothing
                v.TsugumiAura(run.boss, 0); v.SayoAura(run.boss, 0); v.KasaneAura(run.boss, 0);
                Assert.AreEqual(0, run.Live.Count, id + ": no phase-one presence");
                Assert.AreEqual(0, run.vfx.GetComponentsInChildren<ParticleSystem>().Sum(ps => ps.particleCount), id + ": no phase-one motes");
                switch (id)
                {
                    case Tsugumi.Id:
                        Then(() => v.TsugumiPhaseBurst(run.boss)); Then(() => v.TsugumiNick(p, d, true)); Then(() => v.TsugumiGuardFlick(p, d));
                        for (int i = 0; i < 12; i++) { v.TsugumiAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    case Sayo.Id:
                        Then(() => v.SayoPhaseBurst(run.boss)); Then(() => v.SayoNick(p, d, true)); Then(() => v.SayoGuardTick(p, d));
                        for (int i = 0; i < 12; i++) { v.SayoAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                    default:
                        Then(() => v.KasanePhaseBurst(run.boss)); Then(() => v.KasaneIronHit(p, d, true)); Then(() => v.KasaneGuardSparks(p, d));
                        Then(() => v.KasaneLedgerStamp(null, p)); Then(() => v.KasaneCatch(null, p));
                        for (int i = 0; i < 12; i++) { v.KasaneAura(run.boss, 1); for (int k = 0; k < 15; k++) run.Step(); }
                        break;
                }
                AssertRestrained(run, id + " presence and contacts");
            }
        }
    }
}
