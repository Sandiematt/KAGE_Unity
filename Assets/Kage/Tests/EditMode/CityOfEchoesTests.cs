using System;
using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The City of Echoes (SAN-156): the location value, its screen name, its registered backdrop painter (violet-sepia wash over rooftop
    /// layers, ghost buildings, memory tiles and drifting violet flecks), and every road prop kind (echo house with its alternate and
    /// unfinished variants, lantern post, fixed-text sign, and bridge shrine).
    /// </summary>
    public class CityOfEchoesTests
    {
        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        CameraRig MakeRoot(string name = "CityOfEchoesTest")
        {
            _root = new GameObject(name);
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            return cam;
        }

        static Transform LayerOf(Transform backdrop, BackdropLayer l) => backdrop.Find((int)l + "_" + l);

        [Test]
        public void City_of_echoes_is_a_location_with_its_name_and_registered_painter()
        {
            CollectionAssert.Contains(Enum.GetValues(typeof(Location)), Location.CityOfEchoes);
            Assert.AreEqual("The City of Echoes", Screenplay.NameOf(Location.CityOfEchoes));
            Assert.IsTrue(LocationLooks.HasOwnLook(Location.CityOfEchoes));
            var painter = LocationLooks.For(Location.CityOfEchoes);
            Assert.AreSame(CityOfEchoesBackdrop.Instance, painter);
            Assert.AreEqual("CityOfEchoes", painter.Name);
            Assert.IsNotNull(GameRules.Chapter("act2"), "SAN-161 adds Act II's stretches in the City of Echoes");
        }

        [Test]
        public void City_of_echoes_paints_all_eight_layers_back_to_front_on_a_road_and_in_an_arena()
        {
            foreach (var (from, to) in new[] { (0f, 45f), (-BossArena.ArenaHalf, BossArena.ArenaHalf) })
            {
                if (_root != null) Object.DestroyImmediate(_root);
                var cam = MakeRoot("EchoesSpan");
                var b = LocationBackdrop.Build(_root.transform, cam, Location.CityOfEchoes, from, to);
                Assert.AreEqual("Backdrop_CityOfEchoes", b.name);

                int prev = int.MinValue;
                foreach (var l in new[]
                {
                    BackdropLayer.Sky, BackdropLayer.FarWeather, BackdropLayer.Far, BackdropLayer.Mid,
                    BackdropLayer.Floor, BackdropLayer.Near, BackdropLayer.Particles,
                })
                {
                    var t = LayerOf(b, l);
                    Assert.IsNotNull(t, l + " layer");
                    var rs = t.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.IsNotEmpty(rs, l + " has geometry");
                    Assert.GreaterOrEqual(rs.Min(r => r.sortingOrder), prev, l + " draws in front of earlier layers");
                    Assert.Less(rs.Max(r => r.sortingOrder), FightBuilder.FoeSortOrder, l + " stays behind the fighters");
                    prev = rs.Max(r => r.sortingOrder);
                    Assert.IsTrue(cam.TryGetParallax(t, out float f, out _), l + " registered with camera");
                    Assert.AreEqual(BackdropCanvas.FactorOf(l), f, 1e-5f);
                }

                var fg = LayerOf(b, BackdropLayer.Foreground);
                Assert.IsNotNull(fg);
                var fgRenderers = fg.GetComponentsInChildren<MeshRenderer>(true);
                Assert.IsNotEmpty(fgRenderers);
                Assert.Greater(fgRenderers.Min(r => r.sortingOrder), FightBuilder.PlayerSortOrder, "foreground draws in front");
                foreach (var r in fgRenderers)
                    Assert.Less(r.bounds.max.y, -0.2f, "foreground stays below the fighters' feet");
                Assert.IsEmpty(b.GetComponentsInChildren<Collider2D>(true), "backdrop has no collision");
            }
        }

        [TestCase(BackdropLayer.Far)]
        [TestCase(BackdropLayer.Mid)]
        [TestCase(BackdropLayer.Floor)]
        [TestCase(BackdropLayer.Foreground)]
        public void Each_scrolling_layer_covers_the_whole_road(BackdropLayer layer)
        {
            var cam = MakeRoot("EchoesCover");
            const float len = 45f;
            var b = LocationBackdrop.Build(_root.transform, cam, Location.CityOfEchoes, 0f, len);
            var t = LayerOf(b, layer);
            float f = BackdropCanvas.FactorOf(layer);
            var rs = t.GetComponentsInChildren<MeshRenderer>(true);
            Assert.LessOrEqual(rs.Min(r => r.bounds.min.x), -6f, layer + ": content left of road start");
            Assert.GreaterOrEqual(rs.Max(r => r.bounds.max.x), len * (1f - f) + 6f, layer + ": content past road end");
        }

        [Test]
        public void Backdrop_has_violet_sepia_wash_ghost_buildings_memory_tiles_and_rising_flecks()
        {
            var cam = MakeRoot("EchoesElements");
            var b = LocationBackdrop.Build(_root.transform, cam, Location.CityOfEchoes, 0f, 45f);

            var farNames = LayerOf(b, BackdropLayer.Far).GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name).ToList();
            Assert.IsTrue(farNames.Any(n => n.Contains("Ghost")), "ghost buildings over the far skyline");
            Assert.IsTrue(farNames.Any(n => n.Contains("Skyline")), "rooftops far skyline");

            var midRenderers = LayerOf(b, BackdropLayer.Mid).GetComponentsInChildren<MeshRenderer>(true).ToList();
            var washViolet = midRenderers.FirstOrDefault(r => r.name == "MemoryWashViolet");
            var washSepia = midRenderers.FirstOrDefault(r => r.name == "MemoryWashSepia");
            var roofs = midRenderers.FirstOrDefault(r => r.name == "Rooftops");
            Assert.IsNotNull(roofs, "mid rooftop silhouettes");
            Assert.IsNotNull(washViolet, "violet wash over the rooftop layers");
            Assert.IsNotNull(washSepia, "warmer sepia wash low by the road");
            Assert.Greater(washViolet.sortingOrder, roofs.sortingOrder, "violet wash sits over the mid rooftops");
            Assert.Greater(washSepia.sortingOrder, roofs.sortingOrder, "sepia wash sits over the mid rooftops");
            Assert.Less(washSepia.sortingOrder, BackdropCanvas.OrderOf(BackdropLayer.Floor), "wash stays behind the floor and fighters");

            var floorNames = LayerOf(b, BackdropLayer.Floor).GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name).ToList();
            Assert.IsTrue(floorNames.Any(n => n.Contains("MemoryTiles")), "faint memory tiles along the road");

            var flecks = LayerOf(b, BackdropLayer.Particles).GetComponentInChildren<WeatherFx>();
            Assert.IsNotNull(flecks, "violet memory flecks in the air");
            Assert.Greater(flecks.Count, 20);
            for (int i = 0; i < flecks.Count; i++)
                Assert.Greater(flecks.VelocityOf(i).y, 0f, "flecks drift upward");

            var before = flecks.GetComponentsInChildren<MeshRenderer>().Select(m => m.transform.localPosition).ToList();
            for (int i = 0; i < 60 * 5; i++) flecks.Tick(1f / 60f);
            var after = flecks.GetComponentsInChildren<MeshRenderer>().Select(m => m.transform.localPosition).ToList();
            Assert.IsTrue(before.Zip(after, (p, q) => p != q).All(moved => moved), "every fleck drifted");

            var pulse = b.GetComponentInChildren<EchoPulseFx>();
            Assert.IsNotNull(pulse, "ghosts and lit memory tiles pulse softly");
            float ts = Time.timeScale, tr = GameFeel.trauma, pu = GameFeel.punch;
            for (int i = 0; i < 60 * 6; i++) pulse.Tick(1f / 60f);
            Assert.AreEqual(ts, Time.timeScale);
            Assert.AreEqual(tr, GameFeel.trauma);
            Assert.AreEqual(pu, GameFeel.punch);
        }

        [Test]
        public void Every_prop_kind_can_be_placed_on_a_road_and_draws()
        {
            MakeRoot("EchoesAllProps");
            var roadLayer = new GameObject("RoadProps").transform;
            roadLayer.SetParent(_root.transform, false);
            int baseOrder = BackdropCanvas.OrderOf(BackdropLayer.Near);

            float x = 3f;
            foreach (CityOfEchoesPropKind kind in Enum.GetValues(typeof(CityOfEchoesPropKind)))
            {
                var spec = kind switch
                {
                    CityOfEchoesPropKind.EchoHouse => CityOfEchoesProp.House(x),
                    CityOfEchoesPropKind.EchoHouseAlt => CityOfEchoesProp.House(x, alt: true),
                    CityOfEchoesPropKind.EchoHouseUnfinished => CityOfEchoesProp.House(x, unfinished: true),
                    CityOfEchoesPropKind.LanternPost => CityOfEchoesProp.LanternPost(x),
                    CityOfEchoesPropKind.Sign => CityOfEchoesProp.Sign(x, "TACHIBANA TEA HOUSE"),
                    CityOfEchoesPropKind.BridgeShrine => CityOfEchoesProp.BridgeShrine(x),
                    _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
                };

                var placed = CityOfEchoesProps.Place(roadLayer, spec, baseOrder);
                Assert.IsNotNull(placed, kind + " created");
                var rs = placed.GetComponentsInChildren<MeshRenderer>(true);
                Assert.IsNotEmpty(rs, kind + " draws meshes");
                Assert.IsTrue(rs.All(r => r.sortingOrder >= baseOrder && r.sortingOrder < FightBuilder.FoeSortOrder),
                    kind + " draws in the near layer behind fighters");
                Assert.IsEmpty(placed.GetComponentsInChildren<Collider2D>(true), kind + " has no collision");

                var bounds = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) bounds.Encapsulate(rs[i].bounds);
                Assert.Greater(bounds.size.x, 0.2f, kind + " has non-trivial width");
                Assert.Greater(bounds.size.y, 0.8f, kind + " stands upright from the road");
                Assert.That(bounds.center.x, Is.InRange(x - 1.5f, x + 2.5f), kind + " is placed at x");
                x += 5f;
            }
        }

        [Test]
        public void Echo_house_supports_alternate_and_unfinished_variants_including_combined()
        {
            MakeRoot("EchoHouseVariants");
            int order = BackdropCanvas.OrderOf(BackdropLayer.Near);

            var standard = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.House(0f), order);
            var alt = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.House(5f, alt: true), order);
            var unfinished = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.House(10f, unfinished: true), order);
            var altUnfinished = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.House(15f, alt: true, unfinished: true), order);

            Assert.IsNull(standard.Find("GhostOutline"), "standard house is solid on both halves");
            Assert.IsNull(alt.Find("GhostOutline"), "alternate gabled house is solid on both halves");
            Assert.IsNotNull(unfinished.Find("GhostOutline"), "unfinished house draws a dashed violet outline on its far half");
            Assert.IsNotNull(altUnfinished.Find("GhostOutline"), "alt + unfinished house also draws its dashed outline");

            // Gabled roof rises higher than the curved tiled roof.
            float TopOf(Transform t) => t.GetComponentsInChildren<MeshRenderer>(true).Max(r => r.bounds.max.y);
            Assert.Greater(TopOf(alt), TopOf(standard) + 0.1f, "alternate variant has the taller gabled roof");
            Assert.Greater(TopOf(altUnfinished), TopOf(unfinished) + 0.1f, "alt + unfinished keeps the taller gabled roof");
        }

        [Test]
        public void Signs_show_one_fixed_text_that_never_changes()
        {
            MakeRoot("EchoSign");
            int order = BackdropCanvas.OrderOf(BackdropLayer.Near);
            const string label = "HASHI BRIDGE \u2192 HOSHIMURA";

            var sign = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.Sign(4f, label), order);
            var tm = sign.GetComponentInChildren<TextMesh>(true);
            Assert.IsNotNull(tm, "sign writes its label with BackdropText");
            Assert.AreEqual(label, tm.text);
            Assert.IsNotNull(tm.font);

            var tmRenderer = tm.GetComponent<MeshRenderer>();
            var board = sign.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "SignBoard");
            Assert.IsNotNull(board);
            Assert.Greater(tmRenderer.sortingOrder, board.sortingOrder, "text draws in front of the sign board");
            Assert.Less(tmRenderer.sortingOrder, FightBuilder.FoeSortOrder, "text stays behind fighters");

            foreach (var fx in sign.GetComponentsInChildren<EchoPulseFx>(true))
                for (int i = 0; i < 180; i++) fx.Tick(1f / 60f);
            Assert.AreEqual(label, tm.text, "sign text is fixed and does not change");
        }

        [Test]
        public void Lantern_posts_swing_together_at_the_same_angle()
        {
            MakeRoot("EchoLanterns");
            int order = BackdropCanvas.OrderOf(BackdropLayer.Near);

            var a = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.LanternPost(2f), order);
            var b = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.LanternPost(11f), order);
            var motionA = a.GetComponentInChildren<SceneryMotion>(true);
            var motionB = b.GetComponentInChildren<SceneryMotion>(true);
            Assert.IsNotNull(motionA);
            Assert.IsNotNull(motionB);

            for (int i = 0; i < 45; i++)
            {
                motionA.Tick(1f / 60f);
                motionB.Tick(1f / 60f);
            }
            Assert.AreEqual(motionA.transform.localEulerAngles.z, motionB.transform.localEulerAngles.z, 1e-3f,
                "every lantern in the City swings at the same angle, in no wind");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, motionA.transform.localEulerAngles.z)), 0.5f,
                "lanterns actually sway");
        }

        [Test]
        public void Bridge_shrine_blinks_its_recorder_light_without_touching_the_fight()
        {
            MakeRoot("EchoShrine");
            int order = BackdropCanvas.OrderOf(BackdropLayer.Near);

            var shrine = CityOfEchoesProps.Place(_root.transform, CityOfEchoesProp.BridgeShrine(6f), order);
            var light = shrine.Find("RecorderLight");
            Assert.IsNotNull(light, "the hokora has a recorder light inside");
            var pulse = shrine.GetComponentInChildren<EchoPulseFx>(true);
            Assert.IsNotNull(pulse, "the recorder light blinks");

            float ts = Time.timeScale, tr = GameFeel.trauma;
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 120; i++)
            {
                pulse.Tick(1f / 60f);
                min = Mathf.Min(min, pulse.LastLevel);
                max = Mathf.Max(max, pulse.LastLevel);
            }
            Assert.Less(min, 0.25f, "light dims between blinks");
            Assert.Greater(max, 0.85f, "light blinks bright");
            Assert.AreEqual(ts, Time.timeScale);
            Assert.AreEqual(tr, GameFeel.trauma);
        }

        [Test]
        public void Backdrop_can_be_built_with_an_explicit_road_prop_list()
        {
            var cam = MakeRoot("EchoesCustomProps");
            var custom = new List<CityOfEchoesProp>
            {
                CityOfEchoesProp.House(3.5f),
                CityOfEchoesProp.Sign(6.1f, "TACHIBANA TEA HOUSE"),
                CityOfEchoesProp.LanternPost(8.9f),
                CityOfEchoesProp.House(12.2f, alt: true),
                CityOfEchoesProp.BridgeShrine(15.2f),
                CityOfEchoesProp.House(19.0f, alt: true, unfinished: true),
            };

            var b = CityOfEchoesBackdrop.Build(_root.transform, cam, 0f, 30f, custom);
            var near = LayerOf(b, BackdropLayer.Near);
            Assert.IsNotNull(near);
            Assert.AreEqual(1, near.GetComponentsInChildren<TextMesh>(true).Length);
            Assert.AreEqual("TACHIBANA TEA HOUSE", near.GetComponentInChildren<TextMesh>(true).text);
            Assert.IsNotNull(near.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "BridgeShrine"));
            Assert.IsNotNull(near.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GhostOutline"));
            Assert.IsNull(b.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Contains("Seam")),
                "the seam glitch is not built");
        }
    }
}
