using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class KageClothTests
    {
        const float Dt = 1f / 60f;
        FighterRig rig;

        [SetUp]
        public void Build()
        {
            rig = new GameObject("KageCloth").AddComponent<FighterRig>();
            rig.Build(KageModel.Build(KageModel.Look.Kage, "long_flowing"), 0);
            rig.ResetSoft();
        }

        [TearDown]
        public void DestroyRig()
        {
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>())
                Object.DestroyImmediate(filter.sharedMesh);
            Object.DestroyImmediate(rig.gameObject);
        }

        Mesh MeshOf(string name) => rig.GetComponentsInChildren<MeshFilter>().First(m => m.name == name).sharedMesh;

        void Run(int frames)
        {
            for (int i = 0; i < frames; i++) rig.Secondary(Dt, Vector2.zero);
        }

        [Test]
        public void TurningKeepsTheHemOnTheSameSideInHipSpace()
        {
            rig.transform.position = Vector3.right * 3f;
            rig.ResetSoft();
            Run(60);
            var back = MeshOf("Coat_Back");
            var before = back.vertices;
            int tip = System.Array.IndexOf(before, before.OrderBy(v => v.x).First());
            rig.SetFacing(-1f);
            Run(1);
            Assert.Less(Vector3.Distance(before[tip], back.vertices[tip]), .13f);
        }

        [Test]
        public void LeanAndSplitStanceKeepTheBeltAndHipSeamTogether()
        {
            var front = MeshOf("Coat");
            var side = MeshOf("Coat_Side");
            var hips = rig.Bone(B.Hips);
            int Index(Mesh mesh, int x, int y)
            {
                Vector3 p = KageModel.P(x, y) - rig.def.pivot[(int)B.Hips];
                return System.Array.FindIndex(mesh.vertices, v => (v - p).sqrMagnitude < 1e-9f);
            }
            int top = Index(front, 806, 398);
            int a = Index(front, 892, 470), b = Index(side, 882, 470);
            rig.Apply(new Pose().Chest(-38f).LegN(65f, 0f).LegF(-55f, 0f));
            rig.SetFacing(-1f);
            Run(40);
            rig.Squash(.18f);
            Run(1);
            Vector3 belt = rig.Bone(B.Chest).TransformPoint(KageModel.P(806, 398) - rig.def.pivot[(int)B.Chest]);
            Assert.Less(Vector3.Distance(hips.TransformPoint(front.vertices[top]), belt), .001f);
            Assert.GreaterOrEqual(side.vertices[b].x, front.vertices[a].x, "side panel overlaps the flap");
            Assert.Less(Vector3.Distance(front.vertices[a], side.vertices[b]), .06f);
        }

        [Test]
        public void DownedPanelsIncludingTrimStayAboveTheGalleryFloor()
        {
            rig.groundY = 1.3f;
            rig.transform.position = Vector3.up * rig.groundY;
            rig.Apply(new Pose().Hip(0f, -.59f, 90f));
            rig.ResetSoft();
            rig.wind = Wind.Blowing(new Vector2(4f, -2f));
            Run(45);
            foreach (string panel in new[] { "Coat", "Coat_Side", "Coat_Back" })
            {
                float low = MeshOf(panel).vertices.Min(p => rig.Bone(B.Hips).TransformPoint(p).y);
                Assert.GreaterOrEqual(low, rig.groundY + .0199f, panel);
            }
        }

        [Test]
        public void SquashedRopesKeepTheirLocalLengthAndTinyImpulsesDoNotReleaseThem()
        {
            rig.transform.localScale = new Vector3(1.16f, .7f, 1f);
            var top = new Vector2(.1f, .3f);
            var hem = top + Vector2.down * .84f;
            var mesh = new Mesh { vertices = new Vector3[] { top, hem } };
            try
            {
                var cloth = new CoatCloth(rig.Bone(B.Hips), top, hem, top + Vector2.left * .2f,
                    hem + Vector2.left * .2f, belt: rig.Bone(B.Chest)) { waveRipple = 0f, waveSway = 0f };
                cloth.Bind(mesh);
                cloth.Tick(Dt, 1f);
                Assert.AreEqual(.84f, Vector3.Distance(mesh.vertices[0], mesh.vertices[1]), .01f);

                cloth.wind = Wind.Blowing(Vector2.left * 4f);
                Vector3 AfterTap(float impulse)
                {
                    cloth.Reset();
                    for (int i = 0; i < 30; i++)
                    {
                        if (i == 15 && impulse > 0f) cloth.AddImpulse(Vector2.left * impulse);
                        cloth.Tick(Dt, 1f);
                    }
                    return mesh.vertices[1];
                }
                var rest = AfterTap(0f);
                Assert.Less(Vector3.Distance(rest, AfterTap(.01f)), .01f);
                Assert.Greater(Vector3.Distance(rest, AfterTap(8f)), .03f);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void ScarfHoldsThroughHitStopAndResumesOnTheFighterClock()
        {
            Run(30);
            var ribbon = MeshOf("ScarfTail");
            var before = ribbon.vertices;
            Assert.IsNotEmpty(before);
            rig.SwingGust(Vector2.right * 8f);
            for (int i = 0; i < 10; i++) rig.Secondary(0f, Vector2.zero);
            CollectionAssert.AreEqual(before, ribbon.vertices);
            Run(1);
            CollectionAssert.AreNotEqual(before, ribbon.vertices);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void TailwindCarriesScarfCoatAndHairForward(float facing)
        {
            rig.SetFacing(facing);
            rig.ResetSoft();
            var hair = MeshOf(rig.def.parts.Single(p => p.soft == SoftKind.Hair).name);
            var coat = MeshOf("Coat_Back");
            var ribbon = MeshOf("ScarfTail");
            int tip = System.Array.IndexOf(hair.vertices, hair.vertices.OrderBy(v => v.x).First());
            Run(90);
            float idleHair = hair.vertices[tip].y;
            float idleCoat = coat.bounds.min.x;
            Assert.Less(ribbon.vertices[^1].x - ribbon.vertices[0].x, -.3f);
            rig.wind = Wind.Blowing(Vector2.right * (facing * 3f));
            Run(90);
            Assert.Greater(ribbon.vertices[^1].x - ribbon.vertices[0].x, .1f, "free ends clear the knot");
            Assert.Greater(coat.bounds.min.x, idleCoat + .01f, "tails turn forward");
            Assert.Less(hair.vertices[tip].y, idleHair - .02f, "laid-back locks bend down with a tailwind");
        }
    }
}
