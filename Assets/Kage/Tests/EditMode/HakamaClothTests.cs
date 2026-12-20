using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class HakamaClothTests
    {
        FighterRig rig;
        MeshFilter near, far;

        void Build(bool rem = false)
        {
            var parts = rem ? new YoungPartSet(YoungRem.Id, YoungPartSet.RemTones)
                            : new YoungPartSet(YoungKage.Id, YoungPartSet.KageTones);
            rig = new GameObject("Practice clothing").AddComponent<FighterRig>();
            rig.Build(parts.Build(rem ? YoungRem.Def() : YoungKage.Def()), 0);
            rig.SetFacing(rem ? -1f : 1f);
            rig.Apply(PoseLib.Stance());
            rig.ResetSoft();
            var meshes = rig.GetComponentsInChildren<MeshFilter>();
            near = meshes.Single(m => m.name == "Hakama_Near");
            far = meshes.Single(m => m.name == "Hakama_Far");
        }

        [TearDown]
        public void TearDown()
        {
            if (rig) Object.DestroyImmediate(rig.gameObject);
        }

        void Run(int frames, float fps = 60f, float vx = 0f)
        {
            for (int i = 0; i < frames; i++) rig.Secondary(1f / fps, Vector2.right * vx);
        }

        // Find the marked points on the original pattern so shading and
        // tessellation can change without changing the garment checks.
        Vector2 World(MeshFilter m, float u, float v)
        {
            var fabric = rig.def.parts.Single(p => p.name == m.name);
            var cut = fabric.polys.SelectMany(p => p.Item1).ToArray();
            int k = System.Array.FindIndex(cut, uv => uv == new Vector2(u,v));
            Assert.GreaterOrEqual(k, 0);
            return m.transform.TransformPoint(m.sharedMesh.vertices[k]);
        }

        Vector2 Hem(MeshFilter m) => World(m, .5f, 1f);

        Vector2 Sash(int x) => rig.Bone(B.Chest).TransformPoint(
            KageModel.P(x, 389) - rig.def.pivot[(int)B.Chest]);

        [TestCase(true)]
        [TestCase(false)]
        public void WaistTracksSashThroughFootworkAndTurns(bool rem)
        {
            Build(rem);
            rig.wind = YoungPartSet.DojoDraft;
            foreach (var pose in new[] {PoseLib.Stance(), PoseLib.DashFwd(), PoseLib.Crouch(),
                                         PoseLib.JumpRise(), PoseLib.JumpTuck(), PoseLib.Block()})
            {
                rig.SetFacing(-rig.facing);
                rig.Apply(pose);
                Run(3);
                Assert.Less(Vector2.Distance(World(near, 0, 0), Sash(805)), .001f);
                Assert.Less(Vector2.Distance(World(near, 1, 0), Sash(920)), .001f);
                Assert.Less(Vector2.Distance(World(far, 0, 0), Sash(954)), .001f);
                Assert.Less(Vector2.Distance(World(far, 1, 0), Sash(840)), .001f);
                Assert.Less(Vector2.Distance(Hem(near), rig.Bone(B.FootN).position), .19f);
                Assert.Less(Vector2.Distance(Hem(far), rig.Bone(B.FootF).position), .19f);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FabricOverlapsAtRestAndWorldWindReachesBothLegs(bool rem)
        {
            Build(rem);
            Run(90);
            var n = Hem(near);
            var f = Hem(far);
            Assert.Greater((World(far, 1, 1).x - World(near, 1, 1).x) * rig.facing, .05f);
            Assert.Greater(World(near, 0, 1).y, World(near, .5f, 1).y);
            Assert.AreEqual(rig.Bone(B.FootN).position.x, n.x, .08f);
            Assert.AreEqual(rig.Bone(B.FootF).position.x, f.x, .08f);
            rig.wind = Wind.Blowing(Vector2.right * 2f);
            Run(45);
            Assert.Greater(Hem(near).x, n.x + .04f);
            Assert.Greater(Hem(far).x, f.x + .04f);
            rig.wind = Wind.Calm;
            Run(90);
            Assert.Less(Vector2.Distance(n, Hem(near)), .001f);
            Assert.Less(Vector2.Distance(f, Hem(far)), .001f);
        }

        [Test]
        public void HitStopHoldsTheGustAndResetClearsMomentum()
        {
            Build();
            var rest = Hem(near);
            rig.SwingGust(new Vector2(6f, 2f));
            rig.Secondary(0f, Vector2.zero);
            Assert.AreEqual(rest, Hem(near));
            Run(5);
            Assert.Greater(Hem(near).x, rest.x + .025f);
            rig.ResetSoft();
            Assert.AreEqual(rest, Hem(near));
            Run(12, vx: 4f);
            Assert.Less(Hem(near).x, rest.x - .045f);
        }

        [Test]
        public void WindOpensTheOuterFoldWhileTheWaistStaysSewn()
        {
            Build();
            Run(90);
            var pin = World(near, 0, 0);
            var outer = World(near, 0, 1);
            var under = World(near, 1, 1);
            var knee = World(near, 0, .5f);
            rig.wind = Wind.Blowing(Vector2.right * 2f);
            Run(22);
            Assert.AreEqual(pin, World(near, 0, 0));
            float billow = World(near, 0, 1).x - outer.x;
            float overlap = World(near, 1, 1).x - under.x;
            float kneeShift = World(near, 0, .5f).x - knee.x;
            Assert.Greater(billow, overlap + .012f);
            Assert.Greater(kneeShift, .006f);
            Assert.Less(kneeShift, billow * .7f);
        }

        [Test]
        public void GustAndGravityAreConsistentAtDifferentFrameRates()
        {
            Build(true);
            rig.wind = Wind.Blowing(Vector2.left * 2f);
            Run(9, 30f);
            var slow = Hem(far);
            rig.ResetSoft();
            Run(36, 120f);
            Assert.Less(Vector2.Distance(slow, Hem(far)), .002f);
        }

        [Test]
        public void FallingSidewaysTurnsTheCuffsAndKeepsBothLegsAboveTheFloor()
        {
            Build();
            rig.Apply(new Pose().Hip(.16f, -.51f, 90f));
            rig.Impulse(new Vector2(1f, -8f));
            Run(6);
            foreach (var m in new[] {near, far})
            {
                var edge = World(m, 0, 1) - World(m, 1, 1);
                Assert.Greater(Mathf.Abs(edge.y), .12f);
                Assert.Greater(Mathf.Abs(edge.y), Mathf.Abs(edge.x));
                foreach (var v in m.sharedMesh.vertices)
                    Assert.GreaterOrEqual(m.transform.TransformPoint(v).y, rig.groundY);
            }
        }
    }
}
