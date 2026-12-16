using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class SpringBackdropTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("SpringTest");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        Transform Spring()
        {
            var backdrop = _root.GetComponentsInChildren<Transform>().Single(t => t.name == "Backdrop_CityOfEchoes");
            Assert.IsTrue(backdrop.GetComponentsInChildren<Transform>().Any(t => t.name == "SpringLight"));
            Assert.IsEmpty(backdrop.GetComponentsInChildren<Collider2D>());
            Assert.IsEmpty(backdrop.GetComponentsInChildren<WeatherFx>());
            Assert.IsEmpty(backdrop.GetComponentsInChildren<ParticleSystem>());
            foreach (var renderer in backdrop.GetComponentsInChildren<MeshRenderer>())
                if (renderer.sortingOrder >= FightBuilder.FoeSortOrder)
                    Assert.Less(renderer.bounds.max.y, -.2f, renderer.name);
            return backdrop;
        }

        [TestCase("act2.stretch1")]
        [TestCase("act2.stretch2")]
        [TestCase("act2.stretch3")]
        [TestCase("act2.stretch4")]
        public void Cherries_between_gates_and_on_the_way_out(string stage)
        {
            var data = StretchData.FromStage(stage);
            var road = StretchRoad.Build(_root.transform, data, new StageBounds(), null);
            try
            {
                var near = Spring().Find((int)BackdropLayer.Near + "_Near");
                var trees = near.GetComponentsInChildren<Transform>().Where(t => t.name == "FloweringCherry").ToArray();
                double start = 0;
                foreach (double end in data.Encounters.Select(e => e.Gate).Append(data.Length))
                {
                    Assert.IsTrue(trees.Any(t => t.position.x > start && t.position.x < end), $"{start} to {end}");
                    start = end;
                }
            }
            finally { road.Dispose(); }
        }

        [TestCase("tsugumi", "CourierVials")]
        [TestCase("sayo", "PracticeTargets")]
        [TestCase("utsushi", "BorrowedFace")]
        [TestCase("kasane", "LedgerArchive")]
        public void Arena_shows_the_sub_boss_landmark(string foe, string landmark)
        {
            Assert.IsTrue(BossArena.TryBuild(_root.transform, null, foe));
            Assert.IsTrue(Spring().GetComponentsInChildren<Transform>().Any(t => t.name == landmark));
        }

        [Test]
        public void Finale_keeps_the_city_at_night_with_one_central_cherry()
        {
            Assert.IsTrue(BossArena.TryBuildForStage(_root.transform, null, "act2.boss"));
            var names = _root.GetComponentsInChildren<Transform>().Select(t => t.name).ToArray();
            CollectionAssert.Contains(names, "NightClouds");
            CollectionAssert.DoesNotContain(names, "SpringLight");
            var tree = _root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "AkariCherry");
            Assert.AreEqual(0, tree.transform.position.x, .001f);
            Assert.Greater(tree.bounds.size.x, 6f);
            Assert.Greater(tree.bounds.size.z, 1f);
            Assert.Greater(tree.bounds.min.z, 0, "depth writes stay behind the fight");
            Assert.Less(tree.sortingOrder, FightBuilder.FoeSortOrder);
            Assert.IsEmpty(tree.transform.parent.GetComponentsInChildren<Collider2D>());
            Assert.IsEmpty(_root.GetComponentsInChildren<WeatherFx>());
        }

        [Test]
        public void Akari_wind_crosses_the_crown_and_stops_with_the_scene()
        {
            Assert.IsTrue(BossArena.TryBuild(_root.transform, null, Akari.Id));
            var fall = _root.GetComponentInChildren<SakuraFall>();
            var renderers = _root.GetComponentsInChildren<MeshRenderer>();
            var tree = renderers.Single(r => r.name == "AkariCherry");
            var clouds = renderers.Single(r => r.name == "NightClouds");
            var block = new MaterialPropertyBlock();
            Vector4[] Breeze()
            {
                tree.GetPropertyBlock(block);
                return block.GetVectorArray("_Breeze");
            }

            var start = Breeze();
            float x = clouds.transform.localPosition.x;
            fall.Tick(0);
            CollectionAssert.AreEqual(start, Breeze());
            Assert.AreEqual(x, clouds.transform.localPosition.x);
            fall.Tick(.88f); // four metres at 0.22 seconds per metre
            var gust = Breeze();
            Assert.AreEqual(start[0].z, gust[4].z, .001f);
            Assert.Greater(Mathf.Abs(start[4].x - gust[4].x), .01f);
            Assert.Greater(clouds.transform.localPosition.x, x);
            for (int i=0; i<60; i++)
            {
                fall.Tick(.25f);
                Assert.IsTrue(Breeze().All(s => Mathf.Abs(s.x) < .14f));
            }
        }

        [Test]
        public void Akari_moon_and_clouds_share_the_rose_sky()
        {
            Assert.IsTrue(BossArena.TryBuild(_root.transform, null, Akari.Id));
            var meshes = _root.GetComponentsInChildren<MeshFilter>();
            foreach (string name in new[] { "Moon", "NightClouds", "SkyMesh", "StillWater", "Pavers" })
            {
                var colors = meshes.Single(m => m.name == name).sharedMesh.colors;
                Assert.IsTrue(colors.All(c => c.r > c.b && c.b > c.g), name);
            }
        }

        [Test]
        public void Akari_petals_start_in_flight_and_keep_falling_without_a_buildup()
        {
            Assert.IsTrue(BossArena.TryBuild(_root.transform, null, Akari.Id));
            var fall = _root.GetComponentsInChildren<SakuraFall>().Single();
            Assert.Less(fall.GetComponent<MeshRenderer>().sortingOrder, FightBuilder.FoeSortOrder);
            var mesh = fall.GetComponent<MeshFilter>().sharedMesh;
            int count = mesh.vertexCount;
            var opening = mesh.vertices;
            fall.Tick(0);
            CollectionAssert.AreEqual(opening, mesh.vertices);
            for (int i=0; i<180; i++)
            {
                Assert.AreEqual(count, mesh.vertexCount);
                Assert.Greater(mesh.bounds.size.y, 1.65f);
                Assert.IsTrue(mesh.colors.Any(c => c.a > .6f));
                fall.Tick(1);
            }
            CollectionAssert.AreNotEqual(opening, mesh.vertices);
        }
    }
}
