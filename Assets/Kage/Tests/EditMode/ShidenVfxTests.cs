using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>The Lieutenant keeps his point on the drawing, warns only while a stance can answer, and sends lightning away from that same point.</summary>
    public class ShidenVfxTests
    {
        [SetUp]
        public void Register()
        {
            ShidenAbilities.RegisterCues();
            typeof(Hazard).GetMethod("RegisterCues", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        }

        [TestCase(ShidenAbilities.BraceId, "ShidenSetPoint", 18, 92)]
        [TestCase(ShidenAbilities.VanguardGuardId, "ShidenUpright", 8, 55)]
        public void The_stance_is_visible_for_exactly_its_live_frames(string id, string name, int first, int last)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 4f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Shiden.Id));
            if (id == ShidenAbilities.VanguardGuardId) f.Phases.JumpTo(1);
            var m = AbilityCatalog.Get(id).move;
            f.StartMove(m);
            int frames = 0;
            for (int i = 0; i < 180; i++)
            {
                run.Step();
                bool live = f.IsAttacking && f.move == m && f.moveFrame >= first && f.moveFrame <= last;
                var art = run.Drawn(name);
                Assert.AreEqual(live, art.Count == 1, $"move frame {f.moveFrame}");
                if (live) frames++;
            }
            Assert.Greater(frames, 30);
            Assert.AreEqual(1, run.Count(name));
            Assert.Zero(run.Count("ShidenNeedle"));

            var answer = m.braceAnswer ?? m.counterAnswer;
            f.StartMove(answer);
            run.PlayOut();
            Assert.AreEqual(1, run.Count("ShidenNeedle"));
            Assert.Positive(run.Count("ShidenTipGlint"));
        }

        [TestCase(ShidenAbilities.ChargeId, 1)]
        [TestCase(ShidenAbilities.VaultId, 1)]
        [TestCase(ShidenAbilities.MakiOtoshiId, 2)]
        [TestCase(ShidenAbilities.ForkedBoltId, 2)]
        [TestCase(ShidenAbilities.YieldingPointId, 1)]
        [TestCase("shiden.probe", 1)]
        [TestCase("shiden.fang", 2)]
        [TestCase("shiden.centre", 1)]
        [TestCase("shiden.collar", 1)]
        [TestCase("shiden.lunge", 1)]
        public void Each_thrust_runs_along_the_drawn_shaft_to_the_point(string id, int count)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 5f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Shiden.Id));
            Assert.IsNotNull(f.Sprites);
            var m = AbilityCatalog.Get(id)?.move ?? f.moves.All.Single(x => x != null && x.id == id);
            f.StartMove(m);
            bool reached = false, pierced = false;
            for (int i = 0; i < 180 && f.IsAttacking; i++)
            {
                run.Step();
                if (f.move != m) continue;
                var needles = run.Drawn("ShidenNeedle");
                if (f.moveFrame < m.hits[0].from) Assert.IsEmpty(needles);
                Vector2 tip = f.Sprites.Weapon(1f);
                foreach (var core in run.Drawn("ShidenNeedleCore"))
                    pierced |= core.SqrDistance(tip + (tip - f.Sprites.Weapon(0f)).normalized * .34f) < .001f;
                foreach (var b in needles)
                {
                    Assert.Less(b.SqrDistance(f.Sprites.Weapon(1f)), .012f);
                    reached |= b.SqrDistance(f.Sprites.Weapon(.53f)) < .01f && b.size.magnitude > .8f;
                }
            }
            Assert.IsTrue(reached, "the glint lengthens along the shaft");
            Assert.IsTrue(pierced, "the silver line carries on beyond the point");
            Assert.AreEqual(count, run.Count("ShidenNeedle"));
            Assert.Positive(run.Count("ShidenTipGlint"));
            if (id == ShidenAbilities.MakiOtoshiId) Assert.AreEqual(1, run.Count("ShidenBeat"));
            Assert.IsNull(run.badMesh);
        }

        [TestCase(ShidenAbilities.ChargeId)]
        [TestCase(ShidenAbilities.VaultId)]
        [TestCase(ShidenAbilities.SkyfallId)]
        [TestCase(ShidenAbilities.VanguardGuardId)]
        [TestCase(ShidenAbilities.BraceId)]
        public void A_heavy_point_drives_one_stepped_bolt_through_a_hit(string id)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 4f);
            var f = run.boss;
            var m = AbilityCatalog.Get(id).move;
            m = m.counterAnswer ?? m.braceAnswer ?? m;
            f.StartMove(m);
            var w = m.hits[0];
            f.Look.Block(f, Vector2.up, Vector2.left, w);
            Assert.IsEmpty(run.Drawn("ShidenThrough"));
            f.Look.Hit(f, Vector2.up, Vector2.left, w, false);
            run.Tick(1f / 60f);
            Assert.GreaterOrEqual(run.Drawn("ShidenThrough").Single().size.magnitude, 1.5f);
            run.Tick(.5f);
            Assert.IsEmpty(run.Drawn("ShidenThrough"));
        }

        [TestCase(ShidenAbilities.WheelId, "ShidenPierce", "ShidenReap")]
        [TestCase(ShidenAbilities.SojutsuSweepId, "ShidenReap", "ShidenFang")]
        public void Each_turn_opens_its_own_cut_on_the_drawn_spear(string id, string first, string second)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 4f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Shiden.Id));
            var m = AbilityCatalog.Get(id).move;
            f.StartMove(m);
            var shown = new bool[2];
            var trail = run.root.transform.Find("ShidenSweep/ShidenSweep_0").GetComponent<MeshFilter>().sharedMesh;
            var swept = new bool[2];
            for (int i = 0; i < 120 && f.IsAttacking; i++)
            {
                run.Step();
                if (f.move != m) continue;
                for (int j = 0; j < m.hits.Count; j++)
                {
                    var w = m.hits[j];
                    if (f.moveFrame < w.from || f.moveFrame > w.to) continue;
                    if (trail.vertexCount > 0) swept[j] |= trail.vertices.Any(v => Vector2.Distance(v, f.Sprites.Weapon(1f)) < .08f);
                    foreach (var b in run.Drawn("ShidenCrossBlade"))
                        shown[j] |= b.SqrDistance(f.Sprites.Weapon(1f)) < .01f;
                }
            }
            CollectionAssert.DoesNotContain(shown, false);
            CollectionAssert.DoesNotContain(swept, false, "both turns leave a cut on the drawn point");
            Assert.AreEqual(2, run.Count("ShidenCrossBlade"));
            Assert.AreEqual(1, run.Count(first));
            Assert.AreEqual(1, run.Count(second));
            Assert.IsNull(run.badMesh);
        }

        [TestCase(ShidenAbilities.VanguardBreakId, "ShidenVanguard")]
        [TestCase(ShidenAbilities.SkyfallId, "ShidenSkyfall")]
        public void The_measure_and_its_shock_keep_the_edges_of_the_box(string id, string name)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 4f);
            var m = AbilityCatalog.Get(id).move;
            run.boss.StartMove(m);
            bool warned = false, struck = false;
            for (int i = 0; i < 130; i++)
            {
                run.Step();
                foreach (var h in run.context.Hazards)
                {
                    var b = run.Drawn(h.Struck ? name : "ShidenMeasure").Single();
                    Assert.AreEqual(h.Centre.x, b.center.x, .005f);
                    Assert.AreEqual(h.Def.size.x, b.size.x, .005f);
                    warned |= !h.Struck;
                    struck |= h.Struck;
                    if (h.Struck) Assert.IsEmpty(run.Drawn("ShidenMeasure"));
                }
            }
            Assert.IsTrue(warned && struck);
            Assert.AreEqual(1, run.Count(name));
            Assert.IsNull(run.badMesh);

            run.boss.StartMove(m);
            for (int i = 0; i < 50 && run.context.Hazards.Count == 0; i++) run.Step();
            Assert.IsNotEmpty(run.Drawn("ShidenMeasure"));
            run.context.Hazards.Single().Kill();
            run.Tick(1f / 60f);
            Assert.IsEmpty(run.Drawn("ShidenMeasure"));
            run.PlayOut();
            Assert.AreEqual(1, run.Count(name), "only the first shock was allowed to strike");
        }

        [TestCase(ShidenAbilities.RaijinLanceId)]
        [TestCase(ShidenAbilities.StormFurrowId)]
        public void The_wave_leaves_the_drawn_point_and_keeps_its_cross_and_wake_until_contact(string id)
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 6f, bossX: 2f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Shiden.Id));
            f.Phases.JumpTo(1);
            var m = AbilityCatalog.Get(id).move;
            var head = m.projectile.bodyMesh();
            Assert.AreEqual("ShidenRaijinWave", head.name);
            Assert.IsTrue(head.colors.All(c => c.a > .99f));
            Assert.AreEqual(m.projectile.radius, head.bounds.extents.x, .001f);
            Assert.AreEqual(m.projectile.radius, head.bounds.extents.y, .001f);
            f.StartMove(m);
            int frames = 0;
            for (int i = 0; i < 150; i++)
            {
                run.Step();
                foreach (var shot in run.context.Projectiles)
                {
                    Assert.AreSame(m.projectile, shot.Def);
                    Assert.AreSame(head, shot.GetComponentInChildren<MeshFilter>().sharedMesh);
                    if (frames++ == 0) Assert.Less(run.Drawn("ShidenLaunch").Single().SqrDistance(f.Sprites.Weapon(1f)), .01f);
                    var wake = run.Drawn("ShidenWaveWake").Single();
                    Assert.Less(wake.SqrDistance(shot.Position), .01f);
                    Assert.Less((wake.center.x - shot.Position.x) * shot.Dir, 0f);
                }
            }
            Assert.Greater(frames, 10);
            Assert.AreEqual(1, run.Count("ShidenWaveHit"));
            Assert.IsEmpty(run.Drawn("ShidenWaveWake"));
            Assert.IsNull(run.badMesh);
        }

        [Test]
        public void A_wave_that_misses_sheds_its_last_two_rails_at_expiry()
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 3f);
            var wave = ShidenAbilities.RaijinWave;
            Projectile.Spawn(run.context, run.boss, wave, Vector2.up * wave.radius, 1f);
            for (int i = 0; i <= wave.lifeFrames && run.context.Projectiles.Count > 0; i++) run.Step();
            Assert.IsEmpty(run.context.Projectiles);
            Assert.Zero(run.Count("ShidenWaveHit"));
            Assert.IsNotEmpty(run.Drawn("ShidenWaveWake"));
            for (int i = 0; i < 12; i++) run.Step();
            Assert.IsEmpty(run.Drawn("ShidenWaveWake"));
        }

        [Test]
        public void The_second_phase_runs_two_rails_up_the_spear_then_only_static_remains()
        {
            using var run = new ActTwoMotifRun(Shiden.Id, 4f);
            run.boss.Phases.JumpTo(1);
            for (int i = 0; i < 12; i++) run.Step();
            Assert.Greater(run.Drawn("ShidenStandard").Single().size.magnitude, 1f);
            for (int i = 0; i < 30; i++) run.Step();
            Assert.IsEmpty(run.Drawn("ShidenStandard"));
            run.vfx.ShidenAura(run.boss, 1);
            run.Tick(1f / 60f);
            Assert.IsNotEmpty(run.Drawn("ShidenStatic"));
            Assert.IsEmpty(run.Drawn("ShidenTipGlint"));
        }
    }
}
