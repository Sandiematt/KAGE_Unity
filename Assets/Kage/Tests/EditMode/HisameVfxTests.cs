using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What is Hisame's own in her effects (docs/act1-subbosses-vfx.md §3): each blade of water lies on the fan that cuts, both when both do, her two throws show their own art and break once,
    /// the smoke never covers the fighters for long, and the late cut is as wide as its box. What all four of Act I share is in <see cref="ActOneSubBossVfxTests"/>.
    /// </summary>
    public class HisameVfxTests
    {
        const string Far = "HisameFanCutFar", Near = "HisameFanCutNear";

        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.Get(Hisame.Id);
            HisameAbilities.RegisterCues();
        }

        [TearDown]
        public void TearDown() => SampledTrail.TestClock = null;

        static float Hue(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }

        static bool On(ActTwoMotifRun run, string trail, Vector2 rim)
        {
            foreach (var b in KuroeVfxTests.Strokes(run, trail))
            {
                var wide = b;
                wide.Expand(0.25f);
                if (wide.Contains(new Vector3(rim.x, rim.y, b.center.z))) return true;
            }
            return false;
        }

        [Test]
        public void Her_water_is_rain_blue_with_a_paler_edge()
        {
            Color own = CharacterCatalog.Get(Hisame.Id).colors.main;
            foreach (var c in new[] { Vfx.HisameWater, Vfx.HisameDeep, Vfx.HisamePale })
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Hue(c), Hue(own))), 16f, ColorUtility.ToHtmlStringRGB(c));
            Assert.Greater(Vfx.HisameEdge.grayscale, Vfx.HisameWater.grayscale + 0.15f);
            Assert.Less(Vfx.HisameDark.grayscale, 0.06f);
        }

        [Test]
        public void The_near_fan_of_her_blows_is_the_near_fan_on_the_rig()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 4f);
            if (run.boss.Sprites != null) Assert.Ignore("drawn from a set: the drawing names the near fan its weapon");
            Vector2 near = run.boss.rig.World(B.HandN, run.boss.NearBladeTipLocal), far = run.boss.rig.World(B.Sword, run.boss.BladeTipLocal);
            Assert.Less(Vector2.Distance(near, HisameFans.At(run.boss, true, 1f)), 0.01f);
            Assert.Less(Vector2.Distance(far, HisameFans.At(run.boss, false, 1f)), 0.01f);
        }

        [Test]
        public void Rain_Scissors_cuts_with_one_fan_and_then_the_other()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 5f, contacts: true);
            var m = AbilityCatalog.Get(HisameAbilities.RainScissorsId).move;
            run.boss.StartMove(m);
            int far = 0, near = 0;
            for (int i = 0; i < m.total + 30; i++)
            {
                run.Step();
                float t = run.boss.move == m ? run.boss.MoveTime : float.MaxValue;
                if (t >= m.hits[0].from && t <= m.hits[0].to)
                {
                    if (On(run, Far, HisameFans.At(run.boss, false, 1f))) far++;
                    Assert.IsEmpty(KuroeVfxTests.Strokes(run, Near), "the near fan waits at her hip");
                }
                if (t >= m.hits[1].from && t <= m.hits[1].to && On(run, Near, HisameFans.At(run.boss, true, 1f))) near++;
            }
            Assert.Greater(far, 0, "the far fan first");
            Assert.Greater(near, 0, "then the near one");
            Assert.IsEmpty(KuroeVfxTests.Strokes(run, Far));
            Assert.IsEmpty(KuroeVfxTests.Strokes(run, Near));
        }

        [Test]
        public void Lightning_Cut_crackles_then_cuts_with_both_fans_and_flashes_one_thunder_fan()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 6f, contacts: true);
            var m = AbilityCatalog.Get(HisameAbilities.LightningCutId).move;
            run.boss.StartMove(m);
            bool far = false, near = false, early = false;
            float fan = 0f;
            for (int i = 0; i < m.total + 30; i++)
            {
                run.Step();
                float t = run.boss.move == m ? run.boss.MoveTime : float.MaxValue;
                var flash = run.Drawn("HisameThunderFan");
                early |= t < m.hits[0].from && flash.Count > 0;
                foreach (var b in flash) fan = Mathf.Max(fan, Mathf.Max(b.size.x, b.size.y));
                if (t < m.hits[0].from || t > m.hits[0].to) continue;
                far |= On(run, Far, HisameFans.At(run.boss, false, 1f));
                near |= On(run, Near, HisameFans.At(run.boss, true, 1f));
            }
            Assert.IsTrue(far && near, "one blade for each fan");
            Assert.Greater(run.Count("HisameCrackle"), 3, "static while she crouches");
            Assert.AreEqual(1, run.Count("HisameThunderFan"));
            Assert.IsFalse(early, "and not before the cut");
            Assert.That(fan, Is.InRange(0.5f, 1.15f), "a flash on the fan: the large one comes only with a blow that lands");
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void The_large_thunder_fan_comes_only_with_a_heavy_blow_that_lands()
        {
            foreach (var (gap, lands) in new[] { (6f, false), (1.6f, true) })
            {
                using var run = new ActTwoMotifRun(Hisame.Id, gap, contacts: true);
                var m = AbilityCatalog.Get(HisameAbilities.KasumiMaiId).move;
                run.boss.StartMove(m);
                for (int i = 0; i < m.total + 30; i++)
                {
                    int before = run.landed;
                    run.Step();
                    if (before == 0 && run.landed == 0) Assert.Zero(run.Count("HisameHitFan"));
                }
                if (!lands) Assert.Zero(run.landed + run.Count("HisameHitFan"));
                else if (run.landed > 0) Assert.Greater(run.Count("HisameSplinters"), 0);
                Assert.Zero(run.LiveCount);
            }
        }

        [TestCase(HisameAbilities.RainGustId, "HisameGustTail", "HisameGustBreak", "HisameRainGust")]
        [TestCase(HisameAbilities.PartingFanId, "HisameGustTail", "HisameGustBreak", "HisameRainGust")]
        [TestCase(HisameAbilities.SmokeBombId, "HisameBombTrail", "HisameSmokeScreen", "HisameSmokeBomb")]
        public void What_she_throws_shows_its_own_art_in_the_air_and_breaks_once(string id, string tail, string breaks, string body)
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 6f, bossX: 2f, contacts: true);
            var m = AbilityCatalog.Get(id).move;
            run.boss.StartMove(m);
            int flying = 0, tails = 0;
            for (int i = 0; i < 200; i++)
            {
                run.Step();
                foreach (var p in run.context.Projectiles) Assert.IsTrue(p.GetComponentsInChildren<MeshFilter>().Any(f => f.sharedMesh != null && f.sharedMesh.name == body), body);
                var drawn = run.Drawn(tail);
                if (run.context.Projectiles.Count > 0) { flying++; tails += drawn.Count; }
                else Assert.IsEmpty(drawn, "the tail goes with it");
            }
            Assert.Greater(flying, 5);
            Assert.GreaterOrEqual(tails, flying - 3);
            Assert.AreEqual(1, run.Count(breaks), "it breaks once");
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void The_smoke_is_gone_in_half_a_second_and_low_in_front_of_the_fighters()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 3f);
            Vector2 p = new(-1.5f, 0.2f);
            run.vfx.HisameCue(HisameAbilities.SmokeBurstCue, p, new CueArgs { owner = run.boss, dir = Vector2.left });
            run.vfx.HisameCue(HisameAbilities.SmokeBurstCue, p + Vector2.right * 0.1f, new CueArgs { owner = run.boss, dir = Vector2.left });
            float wide = 0f;
            int shown = 0;
            for (int i = 0; i < 60; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("HisameSmokeScreen")) { wide = Mathf.Max(wide, b.size.x); shown++; }
            }
            Assert.AreEqual(1, run.Count("HisameSmokeScreen"), "the hit and the end of one bomb are one screen");
            Assert.Greater(wide, 1f, "a screen");
            Assert.LessOrEqual(shown, 31);
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void Inazuma_leaves_mist_behind_and_a_late_cut_as_wide_as_its_box()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 2f, contacts: true);
            run.boss.StartMove(HisameAbilities.InazumaStepMove);
            int warned = 0, struck = 0;
            for (int i = 0; i < 150; i++)
            {
                run.Step();
                foreach (var h in run.context.Hazards)
                {
                    float wide = h.Def.size.x;
                    if (h.Phase == HazardPhase.Telegraph)
                    {
                        if (h.Age < 2) continue;
                        var mark = run.Drawn("HisameLateMark");
                        Assert.AreEqual(1, mark.Count);
                        Assert.That(mark[0].size.x, Is.InRange(wide - 0.05f, wide + 0.15f), "the mark is as wide as the box");
                        Assert.Less(Mathf.Abs(mark[0].center.x - h.Centre.x), 0.08f);
                        warned++;
                    }
                    else
                    {
                        var cut = run.Drawn("HisameLateCut");
                        Assert.AreEqual(1, cut.Count, "it shows on every frame that can hurt");
                        Assert.IsEmpty(run.Drawn("HisameLateMark"), "and the mark is out");
                        Assert.That(cut[0].size.x, Is.InRange(wide * 0.85f, wide + 0.35f));
                        Assert.Greater(cut[0].size.y, h.Def.size.y * 0.85f);
                        struck++;
                    }
                }
            }
            Assert.Greater(warned, 10);
            Assert.Greater(struck, 0);
            Assert.AreEqual(2, run.Count("HisameMistStep"), "where she leaves, and where she comes out");
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void A_killed_late_cut_takes_its_mark_along()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 2f);
            run.boss.StartMove(HisameAbilities.InazumaStepMove);
            while (run.frame < 60 && run.Drawn("HisameLateMark").Count == 0) run.Step();
            Assert.IsNotEmpty(run.Drawn("HisameLateMark"));
            foreach (var h in run.context.Hazards.ToList()) h.Kill();
            run.Step();
            Assert.IsEmpty(run.Drawn("HisameLateMark"));
            for (int i = 0; i < 40; i++) run.Step();
            Assert.Zero(run.Count("HisameLateCut"));
        }

        [Test]
        public void Kocho_leaves_mist_where_she_jumps_and_where_she_lands()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 2f, contacts: true);
            var m = AbilityCatalog.Get(HisameAbilities.KochoId).move;
            run.boss.StartMove(m);
            float left = run.boss.Pos.x;
            float? first = null, second = null;
            for (int i = 0; i < m.total + 30; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("HisameMistStep"))
                {
                    if (run.Count("HisameMistStep") == 1) first ??= b.center.x;
                    else if (Mathf.Abs(b.center.x - run.boss.Pos.x) < 0.8f) second ??= b.center.x;
                }
            }
            Assert.AreEqual(2, run.Count("HisameMistStep"));
            Assert.IsTrue(first.HasValue && second.HasValue);
            Assert.Less(Mathf.Abs(first.Value - left), 0.8f);
            Assert.Greater(Mathf.Abs(second.Value - first.Value), 1f, "she came down on his other side");
        }

        [Test]
        public void The_rain_gust_is_a_bowed_blade_and_no_disc()
        {
            var mesh = HisameAbilities.RainGustBlade.bodyMesh();
            var v = mesh.vertices;
            var tris = mesh.triangles;
            Vector2 p = new(-0.11f, 0f);         // between the two tips and behind the back of the bow
            static float Side(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            for (int i = 0; i < tris.Length; i += 3)
            {
                float a = Side(v[tris[i]], v[tris[i + 1]], p), b = Side(v[tris[i + 1]], v[tris[i + 2]], p), c = Side(v[tris[i + 2]], v[tris[i]], p);
                Assert.IsFalse(a > 0f && b > 0f && c > 0f || a < 0f && b < 0f && c < 0f, "triangle " + i / 3 + " fills the hollow of the bow");
            }
        }

        [Test]
        public void Downpour_opens_one_fan_of_rain_behind_her_and_it_falls()
        {
            using var run = new ActTwoMotifRun(Hisame.Id, 3f);
            for (int i = 0; i < 5; i++) run.Step();
            Assert.Zero(run.Count("HisameDownpourFan"), "nothing of it before");
            SubBossAura.EnterHisame(run.boss, 1);
            SubBossAura.EnterHisame(run.boss, 1);
            float wide = 0f;
            int shown = 0;
            for (int i = 0; i < 60; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("HisameDownpourFan")) { wide = Mathf.Max(wide, b.size.x); shown++; }
            }
            Assert.AreEqual(1, run.Count("HisameDownpourFan"));
            Assert.That(wide, Is.InRange(0.7f, 1.15f), "it shows behind her, and is no scenery: no blow lands here");
            Assert.LessOrEqual(shown, 33, "gone in about half a second");
        }
    }
}
