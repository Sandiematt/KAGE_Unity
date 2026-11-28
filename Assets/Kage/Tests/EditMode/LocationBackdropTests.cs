using System;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// One backdrop builder for roads and arenas, by location (SAN-138): every location resolves to a look (its own or the neutral fallback),
    /// the Prologue road paints Hoshimura in all eight layers at their parallax, back to front and never over the fighters, the old crimson
    /// road sky and rooftops are gone, and the ash in the air keeps falling round the camera.
    /// </summary>
    public class LocationBackdropTests
    {
        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        (Transform scenery, CameraRig cam) Road(string stageId)
        {
            _root = new GameObject("BackdropTest");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            var road = StretchRoad.Build(_root.transform, StretchData.FromId(stageId), new StageBounds(), cam);
            return (road.Root, cam);
        }

        static Transform Backdrop(Transform under) =>
            under.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Backdrop_"));

        static Transform LayerOf(Transform backdrop, BackdropLayer l) => backdrop.Find((int)l + "_" + l);

        [Test]
        public void Every_location_resolves_to_a_look()
        {
            foreach (Location l in Enum.GetValues(typeof(Location)))
                Assert.IsNotNull(LocationLooks.For(l), l.ToString());
            Assert.IsNotNull(LocationLooks.For(null), "a road with no location (the dev road) paints the fallback");
            Assert.IsTrue(LocationLooks.HasOwnLook(Location.Hoshimura));
            Assert.AreEqual("Fallback", LocationLooks.For(null).Name);
        }

        [Test]
        public void The_prologue_road_paints_hoshimura_in_every_layer()
        {
            var (scenery, _) = Road("prologue.1");
            var b = Backdrop(scenery);
            Assert.IsNotNull(b);
            Assert.AreEqual("Backdrop_Hoshimura", b.name);
            foreach (BackdropLayer l in Enum.GetValues(typeof(BackdropLayer)))
            {
                var t = LayerOf(b, l);
                Assert.IsNotNull(t, l + " layer");
                Assert.IsNotEmpty(t.GetComponentsInChildren<MeshRenderer>(true), l + " has something in it");
            }
            Assert.IsNotNull(LayerOf(b, BackdropLayer.Particles).GetComponentInChildren<WeatherFx>(), "ash in the air");
        }

        [Test]
        public void The_layers_draw_back_to_front_and_only_the_foreground_is_in_front_of_the_fighters()
        {
            var (scenery, _) = Road("prologue.1");
            var b = Backdrop(scenery);
            int prev = int.MinValue;
            foreach (var l in new[] { BackdropLayer.Sky, BackdropLayer.FarWeather, BackdropLayer.Far, BackdropLayer.Mid, BackdropLayer.Floor, BackdropLayer.Near, BackdropLayer.Particles })
            {
                var orders = LayerOf(b, l).GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sortingOrder).ToList();
                Assert.GreaterOrEqual(orders.Min(), prev, l + " draws in front of the layers behind it");
                Assert.Less(orders.Max(), FightBuilder.FoeSortOrder, l + " stays behind the fighters");
                prev = orders.Max();
            }
            Assert.Greater(LayerOf(b, BackdropLayer.Foreground).GetComponentsInChildren<MeshRenderer>(true).Min(r => r.sortingOrder), FightBuilder.PlayerSortOrder,
                "the foreground passes in front");
            foreach (var r in LayerOf(b, BackdropLayer.Foreground).GetComponentsInChildren<MeshRenderer>(true))
                Assert.Less(r.bounds.max.y, -0.2f, "foreground pieces stay below the fighters' feet, at the bottom of the screen");
            Assert.IsEmpty(b.GetComponentsInChildren<Collider2D>(true), "backgrounds have no collision");
        }

        [TestCase(BackdropLayer.Sky, 1f)]
        [TestCase(BackdropLayer.FarWeather, 0.94f)]
        [TestCase(BackdropLayer.Far, 0.84f)]
        [TestCase(BackdropLayer.Mid, 0.55f)]
        [TestCase(BackdropLayer.Near, 0f)]
        [TestCase(BackdropLayer.Floor, 0f)]
        [TestCase(BackdropLayer.Foreground, -0.25f)]
        [TestCase(BackdropLayer.Particles, 1f)]
        public void Each_layer_scrolls_at_its_own_speed(BackdropLayer layer, float factor)
        {
            var (scenery, cam) = Road("prologue.1");
            var t = LayerOf(Backdrop(scenery), layer);
            Assert.IsTrue(cam.TryGetParallax(t, out float f, out _), layer + " is registered with the camera");
            Assert.AreEqual(factor, f, 1e-5f);
        }

        [TestCase(BackdropLayer.Far)]
        [TestCase(BackdropLayer.Mid)]
        [TestCase(BackdropLayer.Floor)]
        [TestCase(BackdropLayer.Foreground)]
        public void Each_scrolling_layer_covers_the_whole_road(BackdropLayer layer)
        {
            var (scenery, _) = Road("prologue.1");
            var t = LayerOf(Backdrop(scenery), layer);
            float len = (float)StretchData.FromId("prologue.1").Length, f = BackdropCanvas.FactorOf(layer);
            var rs = t.GetComponentsInChildren<MeshRenderer>(true);
            float min = rs.Min(r => r.bounds.min.x), max = rs.Max(r => r.bounds.max.x);
            Assert.LessOrEqual(min, 0f * (1f - f) - 6f, layer + ": content left of the road's start");
            Assert.GreaterOrEqual(max, len * (1f - f) + 6f, layer + ": content past the road's end");
        }

        [Test]
        public void No_road_keeps_the_old_crimson_sky_or_props()
        {
            var (scenery, _) = Road("act1.stretch1");
            var names = scenery.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            foreach (var old in new[] { "Moon", "MountainsFar", "MountainsMid", "ToriiLine", "PineLine" }) CollectionAssert.DoesNotContain(names, old);
            Assert.AreEqual("Backdrop_OuterDistricts", Backdrop(scenery).name, "road 1 is the Outer Districts (SAN-144)");
            CollectionAssert.Contains(names, "Gates", "the encounter gates are still on the road");
        }

        [Test]
        public void A_sub_boss_arena_paints_its_location_and_raikon_keeps_his_storm_for_now()
        {
            _root = new GameObject("ArenaTest");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            var a = new GameObject("Kuroe").transform; a.SetParent(_root.transform, false);
            Assert.IsTrue(BossArena.TryBuildForStage(a, cam, "act1.sub1"));
            Assert.AreEqual("Backdrop_OuterDistricts", Backdrop(a).name, "Kuroe fights where road 1 ends");
            var r = new GameObject("Raikon").transform; r.SetParent(_root.transform, false);
            Assert.IsTrue(BossArena.TryBuildForStage(r, cam, "act1.boss"));
            Assert.AreEqual("Backdrop_rooftops_storm", Backdrop(r).name, "the Gate Bridge is SAN-148");
            Assert.IsFalse(BossArena.TryBuildForStage(new GameObject("Road").transform, cam, "prologue.1"), "a road has no arena");
        }

        [Test]
        public void Every_location_with_its_own_look_paints_every_layer_on_a_road_and_in_an_arena()
        {
            foreach (Location l in Enum.GetValues(typeof(Location)))
            {
                if (!LocationLooks.HasOwnLook(l)) continue;
                foreach (var (from, to) in new[] { (0f, 40f), (-BossArena.ArenaHalf, BossArena.ArenaHalf) })
                {
                    if (_root != null) Object.DestroyImmediate(_root);
                    _root = new GameObject("Paint_" + l);
                    var b = LocationBackdrop.Build(_root.transform, null, l, from, to);
                    foreach (BackdropLayer layer in Enum.GetValues(typeof(BackdropLayer)))
                    {
                        var t = LayerOf(b, layer);
                        Assert.IsNotNull(t, $"{l} ({from}..{to}): {layer}");
                        Assert.IsNotEmpty(t.GetComponentsInChildren<MeshRenderer>(true), $"{l} ({from}..{to}): {layer} is empty");
                    }
                    foreach (var r in LayerOf(b, BackdropLayer.Foreground).GetComponentsInChildren<MeshRenderer>(true))
                        Assert.Less(r.bounds.max.y, -0.2f, $"{l}: foreground stays below the fighters' feet");
                    foreach (var r in LayerOf(b, BackdropLayer.Near).GetComponentsInChildren<MeshRenderer>(true))
                        Assert.Less(r.sortingOrder, FightBuilder.FoeSortOrder, $"{l}: near props stay behind the fighters");
                    Assert.IsEmpty(b.GetComponentsInChildren<Collider2D>(true), $"{l}: no collision");
                }
            }
        }

        [Test]
        public void The_dev_road_with_no_location_paints_the_fallback()
        {
            _root = new GameObject("Fallback");
            Assert.AreEqual("Backdrop_Fallback", LocationBackdrop.Build(_root.transform, null, null, 0f, 30f).name);
        }

        [Test]
        public void Road_one_leaves_the_survivors_fire_spot_clear()
        {
            var (scenery, _) = Road("act1.stretch1");
            var near = LayerOf(Backdrop(scenery), BackdropLayer.Near);
            Assert.IsNotNull(near);
            foreach (var mf in near.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("Props")) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    bool inSpot = Mathf.Abs(w.x - OuterDistrictsBackdrop.FireSpotX) < OuterDistrictsBackdrop.FireSpotHalf - 0.3f && w.y > 0.05f;
                    Assert.IsFalse(inSpot, $"a prop stands at {w.x:0.00} in the Survivor's fire spot");
                }
            }
        }

        [Test]
        public void The_archive_outskirts_flash_red_on_the_horizon_and_never_touch_the_fight()
        {
            _root = new GameObject("Flashes");
            var b = LocationBackdrop.Build(_root.transform, null, Location.ArchiveOutskirts, 0f, 40f);
            var fx = b.GetComponentInChildren<FlashFx>();
            Assert.IsNotNull(fx, "the storm ahead flashes");
            float timeScale = Time.timeScale, trauma = GameFeel.trauma, punch = GameFeel.punch;
            float peak = 0f;
            for (int i = 0; i < 60 * 20; i++) { fx.Tick(1f / 60f); peak = Mathf.Max(peak, fx.Level); }
            Assert.GreaterOrEqual(fx.Flashes, 2, "several flashes in 20 s");
            Assert.Greater(peak, 0.9f);
            Assert.AreEqual(timeScale, Time.timeScale, "no hitstop, no slow motion");
            Assert.AreEqual(trauma, GameFeel.trauma, "no shake");
            Assert.AreEqual(punch, GameFeel.punch, "no zoom punch");
        }

        [Test]
        public void The_cut_pillar_stands_at_the_sword_marks_clue_where_no_encounter_is_running()
        {
            var road = StretchData.FromId("act1.stretch4");
            float x = MilitaryArchiveBackdrop.PillarX;
            Assert.AreEqual((float)road.Clues.Single(c => c.Kind == ClueKind.SwordMarks).X, x, 1e-4f, "the pillar is where the sword-marks clue lies (SAN-137)");
            Assert.That(x, Is.InRange(0f, (float)road.Length));
            int before = road.Encounters.Count(e => e.Gate < x), after = road.Encounters.Count(e => e.X > x);
            Assert.AreEqual(road.Encounters.Length, before + after, "the pillar is past one encounter's gate and short of the next one's trigger");
            Assert.Greater(before, 0, "Kage has fought his way in by then");
            var (scenery, _) = Road("act1.stretch4");
            Assert.IsNotNull(scenery.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CutPillar"));
        }

        [Test]
        public void The_prologue_clues_lie_in_the_house_of_the_clues()
        {
            var road = StretchData.FromId("prologue.1");
            Assert.IsNotEmpty(road.Clues);
            foreach (var clue in road.Clues)
                Assert.That((float)clue.X, Is.InRange(HoshimuraBackdrop.ClueHouseX, HoshimuraBackdrop.ClueHouseX + HoshimuraBackdrop.ClueHouseW), clue.Id);
        }

        [Test]
        public void Rain_in_the_archive_falls_only_through_the_holes_in_the_ceiling()
        {
            _root = new GameObject("ArchiveRain");
            var b = LocationBackdrop.Build(_root.transform, null, Location.MilitaryArchive, 0f, 48f);
            var rain = LayerOf(b, BackdropLayer.Near).GetComponentInChildren<WeatherFx>();
            Assert.IsNotNull(rain);
            for (int i = 0; i < 300; i++) rain.Tick(1f / 60f);
            for (int i = 0; i < rain.Count; i++)
            {
                var box = rain.BoxOf(i);
                Assert.IsTrue(MilitaryArchiveBackdrop.RoadHoles.Any(h => Mathf.Abs(box.center.x - h) < 0.01f), "each drop's column is under a hole");
                Assert.LessOrEqual(box.width, 1.3f);
            }
        }

        [Test]
        public void The_ash_keeps_falling_round_the_camera()
        {
            _root = new GameObject("Ash");
            var fx = WeatherFx.Ash(_root.transform, 60, Color.gray, Color.magenta, 0, 9);
            Assert.AreEqual(60, fx.Count);
            var start = fx.GetComponentsInChildren<MeshRenderer>().Select(m => m.transform.localPosition).ToList();
            for (int i = 0; i < 60 * 30; i++) fx.Tick(1f / 60f);
            var end = fx.GetComponentsInChildren<MeshRenderer>().Select(m => m.transform.localPosition).ToList();
            Assert.IsTrue(start.Zip(end, (p, q) => p != q).All(x => x), "every flake moved");
            foreach (var p in end)
            {
                Assert.That(p.x, Is.InRange(-WeatherFx.HalfWidth, WeatherFx.HalfWidth));
                Assert.That(p.y, Is.InRange(WeatherFx.Bottom, WeatherFx.Top));
            }
        }
    }
}
