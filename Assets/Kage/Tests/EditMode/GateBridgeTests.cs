using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Gate Bridge (SAN-148): Raikon fights on it and nothing in Act I paints the old rooftops; its iron gates are shut until a story cue opens
    /// them (swinging over time, or at once when a scene is skipped); the storm strikes come more often each phase; the deck's flashes follow the
    /// storm's strikes and never touch the fight; the sky thunders on its own all fight long; the rain pours in depths, slanting on a gusting
    /// wind, each streak trailing back up its fall, and splashes where it lands (SAN-148 rework).
    /// </summary>
    public class GateBridgeTests
    {
        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        Transform Arena()
        {
            _root = new GameObject("GateBridge");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            Assert.IsTrue(BossArena.TryBuildForStage(_root.transform, cam, "act1.boss"));
            return _root.transform;
        }

        [Test]
        public void Raikon_fights_on_the_gate_bridge_and_every_location_has_its_own_look()
        {
            var arena = Arena();
            Assert.IsNotNull(arena.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Backdrop_GateBridge"));
            foreach (Location l in System.Enum.GetValues(typeof(Location)))
                Assert.IsTrue(LocationLooks.HasOwnLook(l), l + " has its own look: no stage paints the fallback, and none the rooftops");
            foreach (var st in GameRules.Stages)
                Assert.IsTrue(LocationLooks.HasOwnLook(GameRules.LocationOf(st.Id)), st.Id);
        }

        [Test]
        public void Moonlight_tracks_the_moon_across_the_deck_but_never_rises_with_the_sky()
        {
            var arena = Arena();
            var rig = arena.GetComponentInChildren<CameraRig>();
            rig.cam = rig.gameObject.AddComponent<Camera>();
            rig.useOverride = true;
            var art = arena.GetComponentsInChildren<MeshRenderer>();
            var moon = art.Single(r => r.name == "BloodMoon");
            var reflection = art.Single(r => r.name == "Moon reflection");
            var houses = art.Single(r => r.name == "Hillside houses");
            var clouds = art.Where(r => r.name == "Crimson thunderheads").ToArray();
            Assert.IsNotEmpty(clouds);
            Assert.IsTrue(clouds.All(r => moon.sortingOrder < r.sortingOrder && r.sortingOrder < houses.sortingOrder));
            Assert.Less(houses.sortingOrder, BackdropCanvas.OrderOf(BackdropLayer.Near));

            foreach (float x in new[] { -4f, 0f, 4f })
            {
                rig.overrideSize = x == 0f ? rig.maxSize : rig.minSize;
                rig.overrideCenter = new Vector2(x, rig.overrideSize * 0.64f);
                rig.Snap();
                Assert.AreEqual(moon.bounds.center.x, reflection.transform.position.x, 0.001f);
                Assert.Less(reflection.bounds.max.y, 0f);
            }
        }

        [Test]
        public void The_gates_stand_at_the_right_end_of_the_arena_and_start_shut()
        {
            var gates = Arena().GetComponentInChildren<GateBridgeGates>();
            Assert.IsNotNull(gates);
            Assert.AreEqual(GateBridgeGates.Closed, gates.State);
            Assert.AreEqual(0f, gates.Openness);
            Assert.Greater(gates.transform.position.x - GateBridgeGates.Width * 0.5f, StageBounds.DefaultHalf - 1f, "past the fight's right edge, behind the arena's wall");
            Assert.IsEmpty(gates.GetComponentsInChildren<Collider2D>(true), "the arena's wall holds the fight, not the gates");
        }

        [Test]
        public void A_story_cue_opens_the_gates_over_time_or_at_once_when_skipped()
        {
            var arena = Arena();
            var prop = arena.GetComponentsInChildren<StageProp>(true).Single(p => p.Id == "gate");
            var gates = (GateBridgeGates)prop;
            prop.SetState(GateBridgeGates.Open, false);
            gates.Tick(GateBridgeGates.OpenSeconds * 0.5f);
            Assert.That(gates.Openness, Is.InRange(0.4f, 0.6f), "half way after half the time");
            gates.Tick(GateBridgeGates.OpenSeconds);
            Assert.AreEqual(1f, gates.Openness);
            Assert.AreEqual(GateBridgeGates.Open, gates.State);
            prop.SetState(GateBridgeGates.Closed, true);
            Assert.AreEqual(0f, gates.Openness, "a skipped scene snaps to its end state");
            prop.SetState(GateBridgeGates.Open, true);
            Assert.AreEqual(1f, gates.Openness);
        }

        [Test]
        public void Strikes_come_more_often_each_phase()
        {
            for (int level = 1; level <= 3; level++)
            {
                Vector2 a = RaikonSkyStorm.IntervalAt(level - 1), b = RaikonSkyStorm.IntervalAt(level);
                Assert.Less(b.x + b.y, a.x + a.y, $"phase {level + 1} strikes more often than phase {level}");
                Assert.Less(b.y, a.y);
            }
        }

        [Test]
        public void The_deck_flashes_only_with_the_storms_strikes_and_never_touches_the_fight()
        {
            var arena = Arena();
            var fx = arena.GetComponentsInChildren<FlashFx>(true);
            Assert.IsNotEmpty(fx, "the puddles and the parapet's lip catch the flashes");
            float timeScale = Time.timeScale, trauma = GameFeel.trauma;
            foreach (var f in fx) for (int i = 0; i < 60 * 30; i++) f.Tick(1f / 60f);
            Assert.IsTrue(fx.All(f => f.Flashes == 0), "no flash on its own clock: only a strike's");
            foreach (var f in fx) { f.Trigger(1f); f.Tick(0.05f); }
            Assert.IsTrue(fx.All(f => f.Level > 0.5f), "a strike lights them");
            Assert.AreEqual(timeScale, Time.timeScale);
            Assert.AreEqual(trauma, GameFeel.trauma);
        }

        [Test]
        public void The_rain_pours_in_three_depths_slanting_on_the_wind()
        {
            var arena = Arena();
            var rain = arena.GetComponentsInChildren<WeatherFx>(true).ToDictionary(w => w.name);
            CollectionAssert.IsSupersetOf(rain.Keys, new[] { "RainFar", "Rain", "Downpour" });
            Assert.Greater(rain["RainFar"].Count + rain["Rain"].Count + rain["Downpour"].Count, 400, "a downpour");
            var front = rain["Downpour"].GetComponentsInChildren<MeshRenderer>(true);
            Assert.IsTrue(front.All(r => r.sortingOrder > FightBuilder.PlayerSortOrder), "the near rain falls in front of the fighters");
            Assert.IsTrue(rain["Rain"].GetComponentsInChildren<MeshRenderer>(true).All(r => r.sortingOrder < FightBuilder.FoeSortOrder), "heavier rain just behind them");
            Assert.IsTrue(rain["RainFar"].GetComponentsInChildren<MeshRenderer>(true).All(r => r.sortingOrder < BackdropCanvas.OrderOf(BackdropLayer.Floor)), "fine rain far back over the gorge");
            foreach (var r in front) Assert.Less(r.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, 0.03f, "each streak a thin line, so his hazards read through it");
            float Len(WeatherFx w) => w.GetComponentsInChildren<MeshFilter>(true).Average(f => f.sharedMesh.bounds.size.y * f.transform.localScale.y);
            Assert.Greater(Len(rain["Downpour"]), Len(rain["Rain"]), "near streaks longer than far ones");
            Assert.Greater(Len(rain["Rain"]), Len(rain["RainFar"]));
            Assert.Greater(rain["Downpour"].VelocityOf(0).magnitude, rain["RainFar"].VelocityOf(0).magnitude, "and faster");
        }

        [Test]
        public void Each_drop_streaks_back_along_its_fall_and_the_wind_gusts()
        {
            var rain = Arena().GetComponentsInChildren<WeatherFx>(true).Single(w => w.name == "Downpour");
            var gusts = new System.Collections.Generic.List<float>();
            for (int step = 0; step < 60 * 12; step++)
            {
                rain.Tick(1f / 60f);
                if (step % 30 != 0) continue;
                gusts.Add(rain.Gust);
                for (int i = 0; i < rain.Count; i += 7)
                {
                    Vector2 v = rain.VelocityOf(i);
                    Assert.Less(v.y, 0f, "it falls");
                    Assert.Greater(v.x, 0f, "slanting with the wind");
                    float slant = Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
                    Assert.That(slant, Is.InRange(17f, 36f), "a storm's slant, not straight down");
                    var t = rain.transform.GetChild(i);
                    Vector2 tail = t.TransformDirection(Vector3.up);
                    Assert.Less(Vector2.Dot(tail.normalized, v.normalized), -0.99f, "the streak trails straight back up its fall");
                }
            }
            Assert.Greater(gusts.Max() - gusts.Min(), 2f, "the wind gusts: the slant swings");
        }

        [Test]
        public void Every_rain_streaks_back_along_its_fall()
        {
            _root = new GameObject("Drizzle");
            var rain = WeatherFx.Rain(_root.transform, 20, Color.white, 12f, 6f, 0.3f, 0.01f, 0, 5);
            for (int i = 0; i < rain.Count; i++)
            {
                Vector2 v = rain.VelocityOf(i);
                Vector2 tail = rain.transform.GetChild(i).TransformDirection(Vector3.up);
                Assert.Less(Vector2.Dot(tail.normalized, v.normalized), -0.99f, "the streak leans with its fall, not against it");
            }
        }

        [Test]
        public void Rain_splashes_on_the_deck_and_rings_the_puddles()
        {
            var splash = Arena().GetComponentInChildren<RainSplashFx>(true);
            Assert.IsNotNull(splash);
            for (int i = 0; i < 60; i++) splash.Tick(1f / 60f);
            Assert.Greater(splash.Spawned, 60, "dozens a second");
            Assert.Greater(splash.Alive, 10);
            var shown = splash.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToList();
            Assert.IsTrue(shown.Any(r => r.name == "Crown") && shown.Any(r => r.name == "Ring"), "crowns of spray and rings on the puddles");
            Assert.IsTrue(shown.All(r => r.transform.localPosition.y < GateBridgeBackdrop.ParapetY + 0.1f), "on the deck and the parapet's top");
            Assert.IsEmpty(splash.GetComponentsInChildren<Collider2D>(true));
        }

        [Test]
        public void The_sky_thunders_on_its_own_whatever_the_fight_is_doing()
        {
            var arena = Arena();
            var thunder = arena.GetComponentInChildren<ThunderFx>(true);
            Assert.IsNotNull(thunder, "the backdrop has its own storm, not only Raikon's");
            var deck = arena.GetComponentsInChildren<FlashFx>(true);
            float timeScale = Time.timeScale, trauma = GameFeel.trauma, punch = GameFeel.punch;
            float brightest = 0f, boltBrightest = 0f;
            for (int i = 0; i < 60 * 40; i++)
            {
                thunder.Tick(1f / 60f);
                brightest = Mathf.Max(brightest, thunder.Level);
                boltBrightest = Mathf.Max(boltBrightest, thunder.BoltLevel);
            }
            Assert.That(thunder.Strikes, Is.InRange(40 / ThunderFx.GapMax, 40 / 0.5f), "a strike every few seconds");
            Assert.Greater(thunder.Bolts, 2, "forked bolts, not only sheet lightning");
            Assert.Less(thunder.Bolts, thunder.Strikes, "and sheet lightning in the clouds too");
            Assert.Greater(brightest, 0.6f, "the sky lights up");
            Assert.Greater(boltBrightest, 0.6f);
            Assert.GreaterOrEqual(thunder.Rumbles, thunder.Strikes - 2, "each strike's thunder rolls after it");
            Assert.Greater(deck.Sum(f => f.Flashes), 0, "the wet stone catches the strikes");
            Assert.AreEqual(timeScale, Time.timeScale, "never the fight's clock");
            Assert.AreEqual(trauma, GameFeel.trauma, "never shakes the camera");
            Assert.AreEqual(punch, GameFeel.punch);
        }

        [Test]
        public void Its_bolts_strike_off_to_the_sides_never_behind_the_fight_in_the_middle()
        {
            var thunder = Arena().GetComponentInChildren<ThunderFx>(true);
            int seen = 0;
            for (int i = 0; i < 60 * 120; i++)
            {
                thunder.Tick(1f / 60f);
                if (float.IsNaN(thunder.BoltX)) continue;
                seen++;
                Assert.Greater(Mathf.Abs(thunder.BoltX), 6f * ThunderFx.ClearMiddle - 1e-3f, "a far strike never stands right behind the fighters");
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void A_bolt_flickers_with_a_return_stroke_then_fades_behind_the_ridge()
        {
            Assert.AreEqual(1f, ThunderFx.BoltEnvelope(0.02f));
            Assert.Less(ThunderFx.BoltEnvelope(0.07f), 0.3f, "a flicker off");
            Assert.Greater(ThunderFx.BoltEnvelope(0.12f), 0.8f, "the return stroke");
            Assert.AreEqual(0f, ThunderFx.BoltEnvelope(0.5f), "gone");
            Assert.Greater(ThunderFx.SkyEnvelope(0.5f), 0f, "the sky stays lit a moment longer than the bolt");

            var thunder = Arena().GetComponentInChildren<ThunderFx>(true);
            thunder.Strike(true, 0.5f, 1f);
            thunder.Tick(0.02f);
            var bolt = thunder.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.name == "Core").ToList();
            Assert.AreEqual(1, bolt.Count, "one bolt on show");
            Assert.Greater(bolt[0].bounds.size.y, 2f, "from the cloud base down");
            Assert.Less(bolt[0].sortingOrder, BackdropCanvas.OrderOf(BackdropLayer.Far), "behind the far ridge, which hides its foot");
            Assert.Less(bolt[0].sortingOrder, RaikonSkyStorm.OrderBankBack, "under Raikon's storm bank when he brings it");
            for (int i = 0; i < 30; i++) thunder.Tick(1f / 60f);      // half a second: before the storm's own first strike
            Assert.IsEmpty(thunder.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.name == "Core"), "and gone again");
        }
    }
}
