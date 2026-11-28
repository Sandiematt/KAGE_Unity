using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Gate Bridge (SAN-148): Raikon fights on it and nothing in Act I paints the old rooftops; its iron gates are shut until a story cue opens
    /// them (swinging over time, or at once when a scene is skipped); the storm strikes come more often each phase; the deck's flashes follow the
    /// storm's strikes and never touch the fight.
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
        public void Heavy_rain_falls_in_front_of_the_fighters_but_thin()
        {
            var arena = Arena();
            var rain = arena.GetComponentsInChildren<WeatherFx>(true).Single(w => w.name == "Rain");
            var rs = rain.GetComponentsInChildren<MeshRenderer>(true);
            Assert.Greater(rs.Length, 150, "heavy");
            Assert.IsTrue(rs.All(r => r.sortingOrder > FightBuilder.PlayerSortOrder), "in front of the fighters");
            foreach (var r in rs) Assert.Less(r.bounds.size.x, 0.2f, "each streak a thin line");
        }
    }
}
