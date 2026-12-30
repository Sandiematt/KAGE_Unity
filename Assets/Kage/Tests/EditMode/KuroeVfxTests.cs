using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What is Kuroe's own in her effects (docs/act1-subbosses-vfx.md §3): the stroke lies on the drawn brush and only blows of the brush write one, her seal hangs before her for as long as Censure
    /// catches a blow, the ink wave breaks once, and the line and the seal on the deck are as wide as what can hurt, for as long as it can. What all four of Act I share is in
    /// <see cref="ActOneSubBossVfxTests"/>.
    /// </summary>
    public class KuroeVfxTests
    {
        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.Get(Kuroe.Id);
            KuroeAbilities.RegisterCues();
        }

        [TearDown]
        public void TearDown() => SampledTrail.TestClock = null;

        static float Hue(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        static float Value(Color c) { Color.RGBToHSV(c, out _, out _, out float v); return v; }

        /// <summary>The bounds of the flat half of the strokes that show now.</summary>
        internal static List<Bounds> Strokes(ActTwoMotifRun run, string trail) => run.root.GetComponentsInChildren<MeshFilter>(true)
            .Where(m => m.name == trail + "_0" && m.sharedMesh != null && m.sharedMesh.vertexCount > 0).Select(m => m.sharedMesh.bounds).ToList();

        [Test]
        public void Black_ink_lies_on_an_edge_of_paper_and_gold()
        {
            Assert.Less(Value(Vfx.KuroeInk), 0.06f, "void-black");
            Assert.Greater(Value(Vfx.KuroePaper), 0.85f, "the edge carries it on a dark stage");
            Color own = CharacterCatalog.Get(Kuroe.Id).colors.main;
            foreach (var gold in new[] { Vfx.KuroeGold, Vfx.KuroeGoldDeep, Vfx.KuroeGoldHot })
            {
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Hue(gold), Hue(own))), 12f, "her own gold");
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(Hue(gold), Hue(Vfx.UnguardableRed))), 40f, "far from the red of what no guard stops");
            }
        }

        [Test]
        public void Each_stroke_ends_on_the_brush_and_shows_only_with_its_blow()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 5f, contacts: true);
            var m = KuroeAbilities.SumiNidanMove;
            run.boss.StartMove(m);
            var on = new int[m.hits.Count];
            for (int i = 0; i < m.total + 30; i++)
            {
                run.Step();
                var strokes = Strokes(run, "KuroeInkArc");
                float t = run.boss.move == m ? run.boss.MoveTime : float.MaxValue;
                if (t < m.hits[0].from - 4f) Assert.IsEmpty(strokes, "nothing while she raises it");
                for (int k = 0; k < m.hits.Count; k++)
                {
                    if (t < m.hits[k].from || t > m.hits[k].to || strokes.Count == 0) continue;
                    Vector2 tip = run.boss.Sprites != null ? run.boss.Sprites.Weapon(1f) : run.boss.rig.World(B.Sword, run.boss.BladeTipLocal);
                    var b = strokes[0];
                    b.Expand(0.3f);
                    if (b.Contains(new Vector3(tip.x, tip.y, b.center.z))) on[k]++;
                }
            }
            for (int k = 0; k < on.Length; k++) Assert.Greater(on[k], 0, $"stroke {k} is at the point of the brush while it cuts");
            Assert.IsEmpty(Strokes(run, "KuroeInkArc"), "and dries away after it");
            Assert.IsNull(run.badMesh);
        }

        [Test]
        public void A_boot_writes_no_stroke()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 5f, contacts: true);
            var boot = ((KuroeMoves)run.boss.moves).boot;
            run.boss.StartMove(boot);
            for (int i = 0; i < boot.total; i++)
            {
                run.Step();
                Assert.IsEmpty(Strokes(run, "KuroeInkArc"));
            }
        }

        [Test]
        public void Censures_seal_hangs_before_her_while_it_catches_a_blow_and_no_longer()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 4f);
            var m = AbilityCatalog.Get(KuroeAbilities.CensureId).move;
            run.boss.StartMove(m);
            int live = 0, shown = 0;
            for (int i = 0; i < m.total + 10; i++)
            {
                run.Step();
                var seal = run.Drawn("KuroeCensureSeal");
                float t = run.boss.move == m && run.boss.IsAttacking ? run.boss.MoveTime : float.MaxValue;
                if (t < m.counterFrom || t > m.counterTo + 1f) { Assert.IsEmpty(seal, $"frame {t}: the stance catches nothing now"); continue; }
                if (t < m.counterFrom + 3f || t > m.counterTo) continue;       // it opens in two or three frames
                live++;
                shown += seal.Count;
                foreach (var b in seal)
                {
                    Assert.Greater((b.center.x - run.boss.Pos.x) * run.boss.facing, 0f, "in front of her");
                    Assert.Less(b.size.x, 1f, "a tell is small");
                }
            }
            Assert.Greater(live, 20);
            Assert.AreEqual(live, shown, "one seal on every frame that catches");
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void A_blow_into_Censure_is_signed_for_and_a_broken_stance_is_not()
        {
            foreach (bool caught in new[] { true, false })
            {
                using var run = new ActTwoMotifRun(Kuroe.Id, 4f);
                var m = AbilityCatalog.Get(KuroeAbilities.CensureId).move;
                run.boss.StartMove(m);
                while (run.frame < 60 && run.Drawn("KuroeCensureSeal").Count == 0) run.Step();
                Assert.IsNotEmpty(run.Drawn("KuroeCensureSeal"));
                if (caught) run.boss.StartMove(m.counterAnswer);
                else { run.boss.ResetForRound(0f, -1f); run.boss.BeginFight(); }
                int left = 0;
                for (int i = 0; i < 30; i++)
                {
                    run.Step();
                    if (run.Drawn("KuroeCensureSeal").Count > 0) left++;
                }
                if (caught) Assert.That(left, Is.InRange(8, 20), "the seal shuts and is struck out while her answer comes");
                else Assert.Zero(left, "broken off is over");
            }
        }

        [Test]
        public void The_ink_wave_drags_its_tail_as_long_as_it_flies_and_breaks_once()
        {
            foreach (float gap in new[] { 4.2f, 9f })       // on Kage, and in the air at the end of its flight
            {
                using var run = new ActTwoMotifRun(Kuroe.Id, gap, bossX: 3f, contacts: true);
                Assert.AreEqual("KuroeInkWave", KuroeAbilities.InkWave.bodyMesh().name, "a stroke of ink, no plain disc");
                run.boss.StartMove(KuroeAbilities.BokusekiMove);
                int flying = 0, tails = 0;
                for (int i = 0; i < 170; i++)
                {
                    run.Step();
                    bool flies = run.context.Projectiles.Count > 0;
                    var tail = run.Drawn("KuroeWaveTail");
                    if (flies) { flying++; tails += tail.Count; }
                    else Assert.IsEmpty(tail, "the tail goes with it");
                }
                Assert.Greater(flying, 5);
                Assert.GreaterOrEqual(tails, flying - 2);
                Assert.AreEqual(1, run.Count("KuroeInkSplat"), $"it breaks once ({gap} m)");
                Assert.Zero(run.LiveCount);
            }
        }

        [Test]
        public void The_line_of_ink_marks_the_deck_as_wide_as_its_burst_and_stands_while_it_hurts()
        {
            var moves = new[]
            {
                KuroeAbilities.SumiNidanStormMove, AbilityCatalog.Get(KuroeAbilities.InkUndertowId).move, AbilityCatalog.Get(CloseQuarters.RedLine).move,
            };
            foreach (var m in moves) Follow(m, KuroeAbilities.InkLineMarkCue, "KuroeLineMark", "KuroeLineBurst");
        }

        [Test]
        public void The_censors_seal_marks_the_deck_as_wide_as_its_stamp_and_stands_while_it_hurts()
        {
            foreach (string id in new[] { KuroeAbilities.ThunderRedactionId, KuroeAbilities.CrossedSealId })
                Follow(AbilityCatalog.Get(id).move, KuroeAbilities.RedactionMarkCue, "KuroeSealMark", "KuroeRedaction");
        }

        static void Follow(MoveDef m, string markCue, string mark, string burst)
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 3f);
            run.boss.StartMove(m);
            int warned = 0, struck = 0;
            for (int i = 0; i < m.total + 90; i++)
            {
                run.Step();
                foreach (var h in run.context.Hazards)
                {
                    if (h.Def.telegraphCue != markCue) continue;
                    if (h.Phase == HazardPhase.Telegraph)
                    {
                        if (h.Age < 2) continue;
                        var over = run.Drawn(mark).Where(b => Mathf.Abs(b.center.x - h.Centre.x) < 0.15f).ToList();
                        Assert.IsNotEmpty(over, $"{m.id}: a mark over the box on frame {h.Age} of the warning");
                        Assert.That(over[0].size.x, Is.InRange(h.Def.size.x - 0.05f, h.Def.size.x + 0.25f), $"{m.id}: as wide as what will hurt");
                        Assert.Less(over[0].max.y, 0.45f, "it lies on the deck");
                        warned++;
                    }
                    else
                    {
                        var up = run.Drawn(burst).Where(b => Mathf.Abs(b.center.x - h.Centre.x) < 0.25f).ToList();
                        Assert.IsNotEmpty(up, $"{m.id}: the burst shows while it can hurt");
                        Assert.Greater(up[0].size.x, h.Def.size.x * 0.9f);
                        struck++;
                    }
                }
            }
            Assert.Greater(warned, 0, m.id);
            Assert.Greater(struck, 0, m.id);
            Assert.Zero(run.LiveCount, $"{m.id}: nothing stays");
            Assert.IsNull(run.badMesh);
        }

        [Test]
        public void The_seal_follows_Kage_then_stands()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 4f);
            run.boss.StartMove(KuroeAbilities.ThunderRedactionMove);
            while (run.frame < 60 && run.context.Hazards.Count == 0) run.Step();
            var h = run.context.Hazards[0];
            float x = -4f, stood = float.NaN;
            int follow = h.Def.followFrames;
            while (h.Phase == HazardPhase.Telegraph && run.frame < 120)
            {
                x += 0.04f;
                run.kage.rb.position = run.kage.transform.position = new Vector2(x, run.kage.Pos.y);
                run.Step();
                if (h.Phase != HazardPhase.Telegraph) break;
                var mark = run.Drawn("KuroeSealMark");
                if (mark.Count == 0) continue;
                Assert.Less(Mathf.Abs(mark[0].center.x - h.Centre.x), 0.12f, "the mark is over the box");
                if (h.Age == follow) stood = mark[0].center.x;
                if (h.Age > follow + 8) Assert.AreEqual(stood, mark[0].center.x, 0.08f, "it stands where it was left");
            }
            Assert.IsFalse(float.IsNaN(stood));
        }

        [TestCase(KuroeAbilities.ThunderRedactionId, "KuroeSealMark", "KuroeRedaction")]
        [TestCase(KuroeAbilities.InkUndertowId, "KuroeLineMark", "KuroeLineBurst")]
        public void A_killed_hazard_takes_its_mark_along(string id, string mark, string burst)
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 3f);
            run.boss.StartMove(AbilityCatalog.Get(id).move);
            while (run.frame < 60 && run.Drawn(mark).Count == 0) run.Step();
            Assert.IsNotEmpty(run.Drawn(mark));
            run.boss.ResetForRound(0f, -1f);
            run.boss.BeginFight();
            foreach (var h in run.context.Hazards.ToList()) h.Kill();
            run.Step();
            Assert.IsEmpty(run.Drawn(mark));
            for (int i = 0; i < 40; i++) run.Step();
            Assert.Zero(run.Count(burst), "and nothing comes down");
        }

        [Test]
        public void A_knockdown_sets_her_seal_behind_the_two_of_them_and_a_light_blow_does_not()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 2f);
            var look = CombatLook.For(Kuroe.Id);
            Vector2 p = run.boss.Pos + new Vector2(-1.5f, 1.2f);
            look.Hit(run.boss, p, Vector2.left, new HitWindow { points = new[] { HitPoint.Blade } }, false);
            run.Tick(1f / 60f);
            run.Step();
            Assert.AreEqual(1, run.Count("KuroeBlot"));
            Assert.Zero(run.Count("KuroeHitSeal"));
            look.Hit(run.boss, p, Vector2.left, new HitWindow { points = new[] { HitPoint.Blade }, heavy = true, knockdown = true }, false);
            for (int i = 0; i < 3; i++) run.Step();
            Assert.AreEqual(1, run.Count("KuroeHitSeal"));
            look.Hit(run.boss, p, Vector2.left, new HitWindow { points = new[] { HitPoint.Fist } }, false);
            run.Step();
            Assert.AreEqual(1, run.Count("KuroePalmSeal"), "her palm leaves its print");
            Assert.AreEqual(2, run.Count("KuroeBlot"), "and no blot");
            for (int i = 0; i < 40; i++) run.Step();
            Assert.Zero(run.LiveCount);
        }

        [Test]
        public void The_ink_wave_is_a_bowed_stroke_and_no_disc()
        {
            var mesh = KuroeAbilities.InkWave.bodyMesh();
            var v = mesh.vertices;
            var tris = mesh.triangles;
            Vector2 p = new(-0.085f, 0f);         // between the two tips and behind the back of the bow
            static float Side(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            for (int i = 0; i < tris.Length; i += 3)
            {
                float a = Side(v[tris[i]], v[tris[i + 1]], p), b = Side(v[tris[i + 1]], v[tris[i + 2]], p), c = Side(v[tris[i + 2]], v[tris[i]], p);
                Assert.IsFalse(a > 0f && b > 0f && c > 0f || a < 0f && b < 0f && c < 0f, "triangle " + i / 3 + " fills the hollow of the bow");
            }
        }

        [Test]
        public void Redacted_strikes_out_the_air_behind_her_once_and_briefly()
        {
            using var run = new ActTwoMotifRun(Kuroe.Id, 3f);
            for (int i = 0; i < 5; i++) run.Step();
            Assert.Zero(run.Count("KuroeRedacted"), "nothing of it before");
            SubBossAura.EnterKuroe(run.boss, 1);
            SubBossAura.EnterKuroe(run.boss, 1);
            float wide = 0f;
            int shown = 0;
            for (int i = 0; i < 60; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("KuroeRedacted")) { wide = Mathf.Max(wide, b.size.x); shown++; }
            }
            Assert.AreEqual(1, run.Count("KuroeRedacted"));
            Assert.That(wide, Is.InRange(0.7f, 1.15f), "it shows at her back, and is no scenery: no blow lands here");
            Assert.LessOrEqual(shown, 33, "gone in about half a second");
        }
    }
}
