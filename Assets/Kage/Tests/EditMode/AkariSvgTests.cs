using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class AkariSvgTests
    {
        static RigDef Definition() => CharacterCatalog.PartSet(Akari.Id).Build(CharacterCatalog.Get(Akari.Id));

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
            Assert.AreEqual(1.16f,CharacterCatalog.Get(Akari.Id).bodyScale);
            var reference = KageModel.Skeleton("reference");
            CollectionAssert.AreEqual(reference.pivot,def.pivot);
            CollectionAssert.AreEqual(reference.parent,def.parent);
            var soft = def.parts.Where(p => p.soft == SoftKind.Chain).ToArray();
            CollectionAssert.AreEquivalent(new[]{"hair","coat","scarf","dress","ribbon"},soft.Select(p=>p.name));
            Assert.AreEqual(10,soft.Sum(p=>p.chains.Count));
            foreach (var p in soft)
            {
                Assert.AreEqual(p.chains.Count,p.angleSprings.Length,p.name);
                Assert.That(p.chains.All(c=>c.Length == 5),p.name);
            }
            foreach (var p in data.parts) Assert.That(data.regions[p.region].polys, Is.Not.Empty, p.name);
        }

        [Test]
        public void StandingBootsPlantAtThePaintingsHeadToHeelProportion()
        {
            var root = new GameObject("Akari stance");
            try
            {
                var rig = root.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                rig.Apply(PoseLib.Stance());
                for (int i = 0; i < 30; i++) rig.Secondary(1f / 60f, Vector2.zero);
                var body = rig.Renderers.ToDictionary(r => r.name);
                float[] Heights(string name)
                {
                    var r = body[name];
                    return r.GetComponent<MeshFilter>().sharedMesh.vertices
                        .Select(v => r.transform.TransformPoint(v).y).ToArray();
                }
                var cut = SvgRigData.Load(AkariPartSet.Resource);
                float[] SourceY(string name) => cut.regions[name].polys
                    .SelectMany(poly => poly.pts).Select(v => v.y).ToArray();
                float drawnHeight = (SourceY("boot_back").Max() - SourceY("head").Min())
                    * cut.fitK / KageModel.RefScale;
                float nearSole = Heights("boot_front").Min();
                float farSole = Heights("boot_back").Min();
                Assert.That(nearSole, Is.EqualTo(0f).Within(.006f));
                Assert.That(farSole, Is.EqualTo(0f).Within(.006f));
                Assert.That(Heights("head").Max() - Mathf.Min(nearSole, farSole),
                    Is.EqualTo(drawnHeight).Within(.022f * drawnHeight));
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

        [TestCase(StrikeVector.Thrust)]
        [TestCase(StrikeVector.Mid)]
        [TestCase(StrikeVector.Upward)]
        [TestCase(StrikeVector.HighOverhead)]
        public void BothHandsHoldTheShaftAcrossTheWholeClip(StrikeVector cut)
        {
            var root = new GameObject("Akari grip");
            try
            {
                var fighter = root.AddComponent<Fighter>();
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var rig = visual.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var renderers = rig.Renderers.ToDictionary(r => r.name);
                fighter.move = new MoveDef("review", "review", 44);
                fighter.move.hits.Add(new HitWindow { from = 13, to = 17, strikeVector = cut });
                fighter.state = FState.Attack;
                bool coiledBehindFace = false;
                for (int i = 0; i < 65; i++)
                {
                    if (i == 44) fighter.state = FState.Idle;
                    fighter.moveFrame = i;
                    rig.Apply(PoseLib.Stance());
                    rig.Secondary(1f / 60f, Vector2.zero);
                    var staff = renderers["weapon"].transform;
                    Assert.That(Bottom(renderers["blade"]), Is.GreaterThanOrEqualTo(rig.groundY - .003f), $"blade below floor at {i}");
                    Assert.Less(Vector2.Distance(renderers["fist"].transform.position, staff.position), .001f);
                    Vector2 rear = staff.InverseTransformPoint(renderers["fist_far"].transform.position);
                    Vector2 shaft = new Vector2(158,207).normalized;
                    Assert.Less(Mathf.Abs(rear.x * shaft.y - rear.y * shaft.x), .001f, $"rear grip at {i}");
                    Assert.Less(Vector2.Dot(rear,shaft), -.12f, "rear hand grips below the lead hand");
                    coiledBehindFace |= renderers["weapon"].sortingOrder < renderers["head"].sortingOrder;
                }
                if (cut == StrikeVector.Mid) Assert.True(coiledBehindFace, "wind-up cleared the face");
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
        public void DashTrailsTheShaftBelowTheShoulder()
        {
            var root = new GameObject("Akari dash carry");
            try
            {
                var f = root.AddComponent<Fighter>();
                var rig = root.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                var rs = rig.Renderers.ToDictionary(r => r.name);
                f.state = FState.Dash;
                for (int i = 0; i < 13; i++)
                {
                    rig.Apply(PoseLib.DashFwd());
                    rig.Secondary(1f / 60f, Vector2.right*9f);
                }
                var staff = rs["weapon"].transform;
                Vector2 axis = staff.TransformVector(new Vector2(158,207).normalized);
                Assert.Less(axis.x, -.65f);
                Assert.Less(axis.y, -.25f);
                Assert.Less(staff.position.y, rs["arm_up"].transform.parent.position.y);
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
                        float reach = d.parts.Find(p => p.name == n).bone == B.Sword ? 2.25f : 1.65f;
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
                    Vector2 root = c[0]-(Vector2)renderers[p.name].transform.parent.localPosition;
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
                    Assert.AreEqual(renderers["fist"].transform.position,renderers["weapon"].transform.position);
                    Assert.AreSame(renderers["blade"].transform.parent,renderers["weapon"].transform.parent);
                }
                Assert.That(swayed, Is.All.True);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
