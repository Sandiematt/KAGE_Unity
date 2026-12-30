using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Garan's empty hands, his turn at half health, the cleaver and every piece of deck that can hurt.</summary>
    public class GaranVfxTests
    {
        [SetUp]
        public void Register()
        {
            GaranAbilities.RegisterCues();
            typeof(Hazard).GetMethod("RegisterCues", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        }

        static MoveDef Move(Fighter f, string id) => AbilityCatalog.Get(id)?.move ?? f.moves.All.Single(m => m != null && m.id == id);

        [TestCase(GaranAbilities.StormFistId)]
        [TestCase(GaranAbilities.TsuppariId)]
        [TestCase(GaranAbilities.BrokenPalmId)]
        [TestCase(GaranAbilities.GedanComboId)]
        [TestCase(GaranAbilities.GateLiftId)]
        [TestCase(GaranAbilities.HammerDropId)]
        [TestCase(GaranAbilities.IronReapId)]
        [TestCase(GaranAbilities.ShikoStompId)]
        public void Each_bare_blow_compresses_air_at_the_drawn_contact(string id)
        {
            using var run = new ActTwoMotifRun(Garan.Id, 5f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Garan.Id));
            Assert.IsNotNull(f.Sprites);
            var iron = run.root.transform.Find("GaranIronArc/GaranIronArc_0").GetComponent<MeshFilter>().sharedMesh;
            var m = Move(f, id);
            f.StartMove(m);
            var seen = new bool[m.hits.Count];
            for (int i = 0; i < 160 && f.IsAttacking; i++)
            {
                run.Step();
                Assert.Zero(iron.vertexCount, "the cleaver is still on his back");
                for (int j = 0; j < seen.Length; j++)
                {
                    var w = m.hits[j];
                    if (f.move != m || f.moveFrame < w.from || f.moveFrame > w.to) continue;
                    foreach (var b in run.Drawn("GaranPressure"))
                        seen[j] |= Vector2.Distance(b.center, f.Sprites.Contact) < .29f;
                }
            }
            CollectionAssert.DoesNotContain(seen, false);
            Assert.AreEqual(seen.Length, run.Count("GaranPressure"));
            Assert.Zero(run.Count("GaranCleaver"));
            Assert.Zero(run.Count("GaranGust"));
            if (id == GaranAbilities.TsuppariId) Assert.AreEqual(4, run.Count("GaranPalm"));
            Assert.IsNull(run.badMesh);
        }

        [TestCase("garan.hew")]
        [TestCase("garan.arc")]
        [TestCase("garan.hamstring")]
        [TestCase("garan.fall")]
        [TestCase("garan.rend")]
        [TestCase("garan.storm")]
        [TestCase(GaranAbilities.FallingGateId)]
        [TestCase(GaranAbilities.TempestId)]
        public void Each_cut_carries_fire_to_the_drawn_tip(string id)
        {
            using var run = new ActTwoMotifRun(Garan.Id, 4f, contacts: true);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Garan.Id));
            f.Phases.JumpTo(1);
            var iron = run.root.transform.Find("GaranIronArc/GaranIronArc_0").GetComponent<MeshFilter>().sharedMesh;
            bool swept = false;
            var m = Move(f, id);
            f.StartMove(m);
            var seen = new bool[m.hits.Count];
            for (int i = 0; i < 160 && f.IsAttacking; i++)
            {
                run.Step();
                for (int j = 0; j < seen.Length; j++)
                {
                    var w = m.hits[j];
                    if (f.move != m || f.moveFrame < w.from || f.moveFrame > w.to) continue;
                    var tip = f.Sprites.Weapon(1f);
                    if (iron.vertexCount > 0) swept |= iron.vertices.Any(v => Vector2.Distance(v, tip) < .08f);
                    foreach (var b in run.Drawn("GaranCleaver"))
                        seen[j] |= b.SqrDistance(tip) < .01f && b.size.magnitude > .4f;
                }
            }
            CollectionAssert.DoesNotContain(seen, false);
            Assert.AreEqual(seen.Length, run.Count("GaranCleaver"));
            if (id == GaranAbilities.TempestId) Assert.IsTrue(swept, "the turning edge leaves iron at the point");
            Assert.GreaterOrEqual(run.Count("GaranGust"), seen.Length);
            if (m.hits.Any(w => w.level == HitLevel.Overhead)) Assert.Positive(run.Count("GaranDeck"));
            Assert.IsNull(run.badMesh);
        }

        [TestCase(GaranAbilities.StormFistId, "GaranStormFist", 1)]
        [TestCase(GaranAbilities.ShikoStompId, "GaranShikoLine", 1)]
        [TestCase(GaranAbilities.FaultStepsId, "GaranShikoLine", 2)]
        [TestCase(GaranAbilities.QuakeId, "GaranQuake", 1)]
        [TestCase("garan.faultFist", "GaranFaultline", 1)]
        [TestCase(GaranAbilities.WalkingFaultsId, "GaranFaultline", 2)]
        public void Every_mark_spans_the_box_and_the_rupture_lasts_through_the_strike(string id, string effect, int count)
        {
            using var run = new ActTwoMotifRun(Garan.Id, 5f);
            if (effect is "GaranQuake" or "GaranFaultline") run.boss.Phases.JumpTo(1);
            run.boss.StartMove(Move(run.boss, id));
            int struck = 0;
            for (int i = 0; i < 140; i++)
            {
                run.Step();
                foreach (var h in run.context.Hazards)
                {
                    var marks = run.Drawn("GaranFaultMark");
                    if (h.Struck)
                    {
                        Assert.IsEmpty(marks);
                        var rupture = run.Drawn(effect).Single();
                        if (effect is "GaranStormFist" or "GaranQuake" && h.Age == h.TelegraphFrames + 1)
                            Assert.Greater(rupture.size.y, .4f, "the slabs are up on the first held drawing");
                        struck++;
                    }
                    else
                    {
                        var b = marks.Single();
                        Assert.AreEqual(h.Centre.x, b.center.x, .005f);
                        Assert.AreEqual(h.Def.size.x, b.size.x, .005f);
                    }
                }
            }
            Assert.Positive(struck);
            Assert.AreEqual(count, run.Count("GaranFaultMark"));
            Assert.AreEqual(count, run.Count(effect));
            Assert.IsNull(run.badMesh);
        }

        [Test]
        public void The_raised_fists_replace_the_shared_dark_charge()
        {
            using var run = new ActTwoMotifRun(Garan.Id, 5f);
            run.boss.StartMove(Move(run.boss, GaranAbilities.StormFistId));
            Assert.IsTrue(run.boss.Look.Charge(run.boss));
            for (int i = 0; i < 10; i++) run.Step();
            Assert.IsNotEmpty(run.Drawn("GaranScar"));
        }

        [TestCase(GaranAbilities.StormFistId, "GaranThunder")]
        [TestCase(GaranAbilities.QuakeId, "GaranThunder")]
        [TestCase(GaranAbilities.FallingGateId, "GaranGateSplit")]
        [TestCase(GaranAbilities.BrokenPalmId, "GaranStaticPalm")]
        public void The_large_blow_opens_only_on_a_hit(string id, string effect)
        {
            using var run = new ActTwoMotifRun(Garan.Id, 4f);
            var f = run.boss;
            var m = Move(f, id);
            f.StartMove(m);
            var w = m.hits[0];
            Vector2 p = f.Pos + Vector2.up;
            f.Look.Block(f, p, Vector2.left, w);
            Assert.IsEmpty(run.Drawn(effect));
            f.Look.Hit(f, p, Vector2.left, w, false);
            run.Tick(1f / 60f);
            Assert.Greater(run.Drawn(effect).Single().size.magnitude, 1f);
            run.Tick(.5f);
            Assert.IsEmpty(run.Drawn(effect));
        }

        [Test]
        public void A_killed_fault_cannot_finish_drawing()
        {
            using var run = new ActTwoMotifRun(Garan.Id, 3f);
            run.boss.StartMove(Move(run.boss, GaranAbilities.QuakeId));
            for (int i = 0; i < 25 && run.context.Hazards.Count == 0; i++) run.Step();
            Assert.IsNotEmpty(run.Drawn("GaranFaultMark"));
            run.context.Hazards.Single().Kill();
            run.Tick(1f / 60f);
            Assert.IsEmpty(run.Drawn("GaranFaultMark"));
            run.PlayOut();
            Assert.Zero(run.Count("GaranQuake"));
        }

        [TestCase(.68f, true)]
        [TestCase(4f, false)]
        public void The_clinch_warns_either_way_but_slams_only_a_catch(float gap, bool catches)
        {
            using var run = new ActTwoMotifRun(Garan.Id, gap);
            run.boss.StartMove(Move(run.boss, GaranAbilities.ClinchId));
            run.PlayOut();
            Assert.AreEqual(1, run.Count("GaranClinch"));
            Assert.AreEqual(catches, run.Count("GaranClinchSlam") == 1);
            Assert.AreEqual(catches, run.Count("GaranImpact") == 1);
            Assert.AreEqual(catches, run.Count("GaranClinchCrater") == 1);
        }

        [Test]
        public void Horn_pressure_begins_on_the_run_and_leaves_with_it()
        {
            using var run = new ActTwoMotifRun(Garan.Id, 5f);
            var m = Move(run.boss, GaranAbilities.ChargeId);
            run.boss.StartMove(m);
            for (int i = 0; i < m.total + 2; i++)
            {
                run.Step();
                bool rushing = run.boss.IsAttacking && run.boss.move == m && run.boss.moveFrame >= m.hits[0].from;
                Assert.AreEqual(rushing, run.Drawn("GaranHornRush").Count > 0);
            }
            Assert.AreEqual(1, run.Count("GaranHornRush"));
        }

        [Test]
        public void The_scar_breaks_then_the_cleaver_catches_fire_before_the_roar()
        {
            using var run = new ActTwoMotifRun(Garan.Id, 4f);
            var f = run.boss;
            f.DrawFrom(SpriteRoster.Get(Garan.Id));
            f.health = f.maxHealth * .49f;
            bool small = false, lit = false;
            for (int i = 0; i < 145; i++)
            {
                run.Step();
                if (f.move != GaranMoves.draw) continue;
                foreach (var b in run.Drawn("GaranIgnition"))
                {
                    if (f.MoveTime < 26f) { Assert.Less(b.size.magnitude, .5f); small = true; }
                    if (f.MoveTime >= 50f && f.MoveTime < 60f) lit |= b.SqrDistance(f.Sprites.Weapon(1f)) < .01f;
                }
            }
            Assert.IsTrue(small && lit);
            Assert.AreEqual(1, run.Count("GaranScarBreak"));
            Assert.AreEqual(1, run.Count("GaranRoar"));
            Assert.IsEmpty(run.Drawn("GaranIgnition"));
            Assert.Zero(run.landed);
        }
    }
}
