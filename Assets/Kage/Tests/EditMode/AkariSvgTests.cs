using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class AkariSvgTests
    {
        // the web game's SVG cut and its painting (AkariMotion), kept beside her PSB look (AkariPsbRigTests)
        static RigDef Definition() => AkariPartSet.BuildSvg();

        // Renderer.bounds is the rotated bind AABB. Its empty corners can cross the
        // floor while every painted pixel stays above it.
        static float Bottom(MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.vertices
            .Min(v => r.transform.TransformPoint(v).y);

        [Test]
        public void CutMatchesTheOwnersTraceAndTheGameRig()
        {
            var data = SvgRigData.Load(AkariPartSet.Resource);
            Assert.AreEqual(data.hash, data.InputHash(Path.Combine(Application.dataPath, "..")));
            Assert.That(data.sources.Select(s => s.path), Does.Contain("Tools/akari_art/original/Akari.svg"));
            var def = Definition();
            Assert.AreEqual(Akari.BodyScale,CharacterCatalog.Get(Akari.Id).bodyScale);
            var reference = KageModel.Skeleton("reference");
            CollectionAssert.AreEqual(reference.pivot,def.pivot);
            CollectionAssert.AreEqual(reference.parent,def.parent);
            var soft = def.parts.Where(p => p.soft == SoftKind.Chain).ToArray();
            CollectionAssert.AreEquivalent(new[]{"hair","coat","scarf","dress",
                "fanN_ribbon","fanN_tassel0","fanN_tassel1","fanF_ribbon","fanF_tassel0","fanF_tassel1"},soft.Select(p=>p.name));
            Assert.AreEqual(14,soft.Sum(p=>p.chains.Count));
            foreach (var p in soft)
            {
                Assert.AreEqual(p.chains.Count,p.angleSprings.Length,p.name);
                Assert.That(p.chains.All(c=>c.Length == 5),p.name);
            }
            foreach (var p in data.parts) Assert.That(data.regions[p.region].polys, Is.Not.Empty, p.name);
        }

        [Test]
        public void EachHandHoldsOneWholeFanBetweenItsForearmAndItsFist()
        {
            var def = Definition();
            var names = def.parts.Select(p => p.name).ToArray();
            foreach (string gone in new[] { "blade", "weapon", "staff_end", "bow", "ribbon" })
                Assert.That(names, Has.No.Member(gone), "the scythe is gone");
            foreach (bool near in new[] { false, true })
            {
                string side = near ? AkariFans.Near : AkariFans.Far;
                var fan = def.parts.Where(p => p.name.StartsWith(side + "_")).ToArray();
                Assert.AreEqual(AkariFans.Pieces, fan.Length, side);
                Assert.AreEqual(AkariFans.Pleats, fan.Count(p => AkariFans.Parse(p.name, out _, out var piece, out _)
                    && piece == AkariFans.Piece.Pleat && !p.name.EndsWith("_glow")), side + " pleats");
                Assert.That(fan.All(p => p.bone == (near ? B.HandN : B.HandF)), side + " rides its own hand");
                int fore = def.parts.Find(p => p.name == (near ? "fore" : "fore_far")).order;
                int fist = def.parts.Find(p => p.name == (near ? "fist" : "fist_far")).order;
                Assert.That(fan.All(p => p.order > fore && p.order < fist), side + " lies over its forearm and under its fist");
                Assert.That(fan.Where(p => p.name.EndsWith("_glow")).All(p => p.glow > 1f), side + " glow pieces are HDR");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothPaintingsStandSlightlyAboveKageWithTheFansOnOpposingDiagonals(bool psb)
        {
            var root = new GameObject("Akari and Kage stance");
            try
            {
                FighterRig PoseRig(string name, RigDef def, float scale)
                {
                    var node = new GameObject(name);
                    node.transform.SetParent(root.transform, false);
                    node.transform.localScale = Vector3.one * scale;
                    var rig = node.AddComponent<FighterRig>();
                    rig.Build(def, 0);
                    rig.Apply(PoseLib.Stance());
                    for (int i = 0; i < 40; i++) rig.Secondary(1f / 60f, Vector2.zero);
                    return rig;
                }
                var kageDef = KageCharacter.Def();
                var kage = PoseRig("Kage", new KagePartSet().Build(kageDef), kageDef.bodyScale);
                var akari = PoseRig("Akari", psb ? AkariPartSet.BuildPsb() : Definition(), Akari.BodyScale);
                float Top(MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.vertices.Max(v => r.transform.TransformPoint(v).y);
                float kageTop = kage.Renderers.Where(r => r.enabled && r.name.StartsWith("Hair_")).Max(Top);
                var body = akari.Renderers.ToDictionary(r => r.name);
                float head = Top(body[psb ? "Head" : "head"]);
                Assert.That(head / kageTop, Is.InRange(1.025f, 1.13f), "crown height at gameplay scale");
                var near = body[psb ? "Boot_Near" : "boot_front"];
                var far = body[psb ? "Boot_Far" : "boot_back"];
                Assert.Greater(near.bounds.center.x - far.bounds.center.x, .52f * head, "wide base");
                if (!psb) // PSB mesh rects include transparent pixels. Its sole test uses the painted hull.
                {
                    Assert.That(Bottom(near), Is.EqualTo(0f).Within(.006f));
                    Assert.That(Bottom(far), Is.EqualTo(0f).Within(.006f));
                }
                var fans = (IAkariFanPainting)akari.Painting;
                Assert.True(fans.FanLine(true, out var lead, out var leadTip));
                Assert.True(fans.FanLine(false, out var rear, out var rearTip));
                Assert.Greater(lead.x - rear.x, .55f * head);
                Assert.Greater(lead.y - rear.y, .18f * head);
                Assert.Greater(leadTip.x, lead.x);
                Assert.Greater(leadTip.y, lead.y);
                Assert.Less(rearTip.x, rear.x);
                Assert.Less(rearTip.y, rear.y);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(0f)]
        [TestCase(180f)]
        public void GravityAndTakeoffPullLinksDownInWorldSpace(float tilt)
        {
            var root = new GameObject("Rotated seam");
            var mesh = new Mesh();
            try
            {
                root.transform.rotation = Quaternion.Euler(0, 0, tilt);
                var seam = new[] { Vector2.zero, Vector2.right * .12f, Vector2.right * .24f };
                mesh.vertices = seam.Select(p => (Vector3)p).ToArray();
                var feel = new AngleSpring(78, 32, .32f, 0, 0, 0, 0, .6f, .8f, 0, 1.2f, .36f);
                var chain = new SoftChains(mesh, root.transform, new[] { seam }, default, new[] { feel });
                for (int i = 0; i < 240; i++) chain.Tick(1f / 60f, 1f);
                float restingY = root.transform.TransformPoint(mesh.vertices[2]).y;
                Assert.Less(restingY, -.01f);
                for (int i = 0; i < 6; i++) chain.Tick(1f / 60f, 1f, Vector2.up * 8.4f);
                Assert.Less(root.transform.TransformPoint(mesh.vertices[2]).y, restingY - .005f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root);
            }
        }

        static float Spread(System.Collections.Generic.Dictionary<string, MeshRenderer> rs, string side) =>
            Vector2.Angle(rs[side + "_guard0"].transform.TransformVector(Vector3.right), rs[side + "_guard1"].transform.TransformVector(Vector3.right));

        [Test]
        public void BothFansStayInTheirFistsOffTheFloorAndSnapOpenOnTheirCutsThroughTheWaltz()
        {
            var root = new GameObject("Akari waltz");
            try
            {
                var fighter = root.AddComponent<Fighter>();
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var rig = visual.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var rs = rig.Renderers.ToDictionary(r => r.name);
                AkariAbilities.Register();
                var move = AkariAbilities.PetalWaltzMove;
                fighter.move = move;
                fighter.state = FState.Attack;
                var start = PoseLib.Stance();
                var pose = new Pose();
                var paint = rs["torso"].transform.parent.parent;
                float gathered = 999f, flung = 0f, closing = 0f;
                for (int i = 0; i <= move.total + 20; i++)
                {
                    if (i == move.total) fighter.state = FState.Idle;
                    fighter.moveFrame = Mathf.Min(i, move.total);
                    if (i < move.total) { move.Evaluate(rig.def, i, start, pose); rig.Apply(pose); }
                    else rig.Apply(PoseLib.Stance());
                    rig.Secondary(1f / 60f, Vector2.zero);
                    foreach (bool near in new[] { false, true })
                    {
                        string side = near ? AkariFans.Near : AkariFans.Far;
                        var fist = rs[near ? "fist" : "fist_far"].transform;
                        Assert.Less(Vector2.Distance(fist.position, rs[side + "_pivot"].transform.position), .08f, $"{side} pivot in its fist at {i}");
                        foreach (var r in rs.Values.Where(r => r.name.StartsWith(side + "_") && !r.name.Contains("ribbon") && !r.name.Contains("tassel")))
                            Assert.That(Bottom(r), Is.GreaterThanOrEqualTo(rig.groundY - .003f), $"{r.name} below the floor at {i}");
                    }
                    Assert.That(paint.localScale.x, Is.EqualTo(1f).Within(.0001f), $"side profile at frame {i}");
                    if (i == 9) gathered = Mathf.Max(Spread(rs, "fanN"), Spread(rs, "fanF"));
                    if (i == 19) flung = Spread(rs, "fanN");
                    if (i == 49) closing = Mathf.Min(Spread(rs, "fanN"), Spread(rs, "fanF"));
                }
                Assert.Less(gathered, 75f, "both fans gathered shut in the wind-up");
                Assert.Greater(flung, 115f, "lead fan open on the horizontal cut");
                Assert.Greater(closing, 115f, "both fans open on the closing cut");
                Assert.That(paint.localScale.x, Is.EqualTo(1f).Within(1e-4f), "and faces front again after it");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RunContactsAndTheFirstLandingFramePlantThePaintedSole()
        {
            var root = new GameObject("Akari foot contacts");
            try
            {
                var f = root.AddComponent<Fighter>();
                var rig = root.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var rs = rig.Renderers.ToDictionary(r => r.name);
                var gait = new Pose();
                f.state = FState.Run;
                int near = 0, far = 0;
                for (int frame = 0; frame < 60; frame++)
                {
                    PoseLib.RunCycle(frame / 60f, gait);
                    rig.Apply(gait);
                    rig.Secondary(1f / 60f, Vector2.right*4.6f);
                    if (gait.target[(int)Limb.LegN].y <= .1301f) { AssertPlant("boot_front"); near++; }
                    if (gait.target[(int)Limb.LegF].y <= .1301f) { AssertPlant("boot_back"); far++; }
                }
                Assert.That(Mathf.Min(near, far), Is.Positive);
                rig.Apply(PoseLib.PreLand());
                f.state = FState.Land;
                rig.Secondary(1f / 60f, Vector2.zero);
                AssertPlant("boot_front");
                AssertPlant("boot_back");

                void AssertPlant(string n) => Assert.That(Bottom(rs[n]),
                    Is.EqualTo(rig.groundY).Within(.003f), n);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TheDashSweepsBothFansBackHalfOpenLikeWings()
        {
            var root = new GameObject("Akari dash carry");
            try
            {
                var f = root.AddComponent<Fighter>();
                var rig = root.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var rs = rig.Renderers.ToDictionary(r => r.name);
                f.state = FState.Dash;
                for (int i = 0; i < 40; i++)
                {
                    rig.Apply(PoseLib.DashFwd());
                    rig.Secondary(1f / 60f, Vector2.right*9f);
                }
                foreach (string side in new[] { AkariFans.Near, AkariFans.Far })
                {
                    // half open, so each hand is seen to carry its fan, never a full shield dragged behind her
                    Assert.That(Spread(rs, side), Is.InRange(40f, 100f), side + " half open");
                    var fan = rs[side + "_pivot"].transform.parent;
                    Vector2 axis = fan.TransformVector(Vector3.right).normalized;
                    Assert.Less(axis.x, -.6f, side + " trails behind");
                    Assert.Less(fan.position.y, rs["arm_up"].transform.parent.position.y, side + " below the shoulder");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EveryRendererStaysWithinThePaintedReachThroughATurn()
        {
            var root = new GameObject("Akari turn");
            try
            {
                var rig = root.AddComponent<FighterRig>();
                var d = Definition();
                rig.Build(d, 0);
                var names = d.parts.Select(p => p.name).ToHashSet();
                var torso = rig.Renderers.First(r => r.name == "torso");
                for (int i = 0; i < 48; i++)
                {
                    if (i == 18) rig.SetFacing(-1f, true);
                    rig.Apply(PoseLib.Stance());
                    rig.Secondary(1f / 60f, Vector2.zero);
                    Vector2 centre = torso.transform.parent.position;
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (!r.enabled) continue;
                        string n = r.name.Replace("_Rim", "");
                        Assert.That(names, Does.Contain(n), "only Akari's own painting draws");
                        Assert.True(r.transform.IsChildOf(rig.transform));
                        var b = r.bounds;
                        float reach = n.StartsWith("fan") ? 2.1f : 1.65f;
                        Vector2 far = new(Mathf.Abs(b.center.x-centre.x) + b.extents.x,
                            Mathf.Abs(b.center.y-centre.y) + b.extents.y);
                        Assert.Less(far.magnitude, reach, $"{r.name} frame {i}");
                    }
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EverySeamSwaysAndStaysAttachedThroughAFlipAndAnImpulse()
        {
            var go = new GameObject("Akari motion");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                var d = Definition();
                rig.Build(d,0);
                rig.Apply(PoseLib.Stance());
                var renderers = rig.Renderers.ToDictionary(r=>r.name);
                var soft = d.parts.Where(p=>p.soft == SoftKind.Chain).ToArray();
                Mesh Surface(string name) => renderers[name].GetComponent<MeshFilter>().sharedMesh;
                var before = soft.ToDictionary(p=>p.name,p=>Surface(p.name).vertices);
                var pinned = soft.ToDictionary(p=>p.name,p=>p.chains.Select(c =>
                {
                    // a fan's hanging is drawn from its knot (fan space); the painting's own seams from their mount's painted pivot
                    Vector2 root = p.name.StartsWith("fan") ? c[0] : c[0]-(Vector2)renderers[p.name].transform.parent.localPosition;
                    var vertices = before[p.name];
                    int nearest = Enumerable.Range(0,vertices.Length).OrderBy(i=>((Vector2)vertices[i]-root).sqrMagnitude).First();
                    return nearest;
                }).ToArray());
                bool[] swayed = new bool[soft.Length];
                for (int frame = 0; frame < 120; frame++)
                {
                    if (frame == 36) rig.SetFacing(-1,true);
                    if (frame == 50) rig.Impulse(new Vector2(3,-2));
                    if (frame == 72) rig.wind = Wind.Blowing(new Vector2(2,.3f),1f,73);
                    rig.Secondary(1f/60,Vector2.zero);
                    for (int j = 0; j < soft.Length; j++)
                    {
                        string n = soft[j].name;
                        var vertices = Surface(n).vertices;
                        float max = 0;
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            float dist = (vertices[i]-before[n][i]).sqrMagnitude;
                            if (float.IsNaN(dist) || float.IsInfinity(dist)) Assert.Fail(n+" nonfinite at frame "+frame);
                            max = Mathf.Max(max,dist);
                        }
                        if (frame < 36 && max > .000001f) swayed[j] = true;
                        foreach (int i in pinned[n]) Assert.Less((vertices[i]-before[n][i]).magnitude,.055f,n+" root");
                    }
                    Assert.Less(Vector2.Distance(renderers["fist"].transform.position,renderers["fanN_pivot"].transform.position),.08f);
                    Assert.Less(Vector2.Distance(renderers["fist_far"].transform.position,renderers["fanF_pivot"].transform.position),.08f);
                    Assert.AreSame(renderers["fanN_pleat0"].transform.parent.parent,renderers["fanN_pivot"].transform.parent.parent);
                }
                Assert.That(swayed, Is.All.True);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EachFanIsInItsOwnFistFromTheFirstFrameAndTheNearLeafClearsHerFace()
        {
            var root = new GameObject("Akari first frame");
            try
            {
                var rig = root.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var rs = rig.Renderers.ToDictionary(r => r.name);
                var head = rs["head"].transform.parent;
                const float k = .82f / KageModel.RefScale;
                void Check(string when)
                {
                    foreach (bool near in new[] { false, true })
                    {
                        string side = near ? AkariFans.Near : AkariFans.Far;
                        Vector2 pivot = rs[side + "_pivot"].transform.position;
                        Assert.Less(Vector2.Distance(rs[near ? "fist" : "fist_far"].transform.position, pivot), .08f, $"{side} in its fist {when}");
                        Assert.Greater(pivot.y, rig.groundY + .3f, $"{side} held up, not at her feet {when}");
                    }
                    Assert.Greater(Vector2.Distance(rs["fanN_pivot"].transform.position, rs["fanF_pivot"].transform.position), .14f,
                        "one fan in each hand, apart " + when);
                    // her face in the painting (art 712,482; the head turns at art 785,556) is not under the near leaf
                    Vector2 face = head.TransformPoint(new Vector2(785 - 712, 556 - 482) * k);
                    Vector2 at = rs["fanN_pivot"].transform.position, to = face - at;
                    Vector2 g0 = rs["fanN_guard0"].transform.TransformVector(Vector3.right), g1 = rs["fanN_guard1"].transform.TransformVector(Vector3.right);
                    bool between = Vector2.Angle(to, g0) + Vector2.Angle(to, g1) <= Vector2.Angle(g0, g1) + .5f;
                    Assert.False(between && to.magnitude < AkariFans.Radius * 1.05f, "the near leaf covers her face " + when);
                }
                Check("before the first tick");
                rig.Apply(PoseLib.Stance());
                for (int i = 0; i < 40; i++) rig.Secondary(1f / 60f, Vector2.zero);
                Check("at rest");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
