using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class InterruptedTrailTests
    {
        GameObject _root;
        SimulationMode2D _simulationMode;
        float _fixedDeltaTime;
        float _now;
        const float Dt = 1f / 60f;

        [SetUp]
        public void SetUp()
        {
            _simulationMode = Physics2D.simulationMode;
            _fixedDeltaTime = Time.fixedDeltaTime;
            _root = new GameObject("Trail fight");
            _now = 0f;
            SampledTrail.TestClock = () => _now;
        }

        [TearDown]
        public void TearDown()
        {
            SampledTrail.TestClock = null;
            Object.DestroyImmediate(_root);
            GameFeel.SlowMo(1f, 0f);
            Time.fixedDeltaTime = _fixedDeltaTime;
            Physics2D.simulationMode = _simulationMode;
        }

        [TestCase(KageCharacter.Id, "iai", "TrailBlade", FState.KO)]
        [TestCase(KageCharacter.Id, "twin.fang1", "TrailBladeN", FState.KO)]
        [TestCase(KageCharacter.Id, "jab", "TrailFist", FState.Launched)]
        [TestCase(KageCharacter.Id, "kick1", "TrailFootN", FState.Launched)]
        [TestCase(KageCharacter.Id, "kick2", "TrailFootF", FState.Launched)]
        [TestCase(Raikon.Id, "tachi.cut1", "RaikonBladeTrail", FState.KO)]
        public void AnInterruptedStrikeFadesWhileTheFighterIsDown(string id, string moveId, string trail, FState interruption)
        {
            // A manual fight never builds the trail meshes. Drive the real pose output on a fixed trail clock.
            var builder = new FightBuilder(_root.transform, seed: 61, manualClock: false);
            builder.Context.SpriteFighters = false;     // a sprite fighter has none of these trails
            var def = CharacterCatalog.Get(id);
            if (moveId == "twin.fang1") def.weaponId = "tsubame";
            var fighter = builder.Spawn(def, 0, 0f, 1f, null);
            fighter.BeginFight();
            var move = fighter.moves.All.Single(m => m.id == moveId);
            fighter.StartMove(move);
            var meshes = _root.transform.Find(trail).GetComponentsInChildren<MeshFilter>();
            int Vertices() => meshes.Sum(m => m.sharedMesh.vertexCount);
            for (int i = 0; i < move.total && Vertices() == 0; i++)
            {
                _now += Dt;
                fighter.Tick();
                fighter.PoseOutput(0f, Dt, _now);
            }
            Assert.Greater(Vertices(), 0, "the strike must be visible before the hit");

            if (interruption == FState.KO) fighter.health = 1f;
            fighter.ReceiveHit(new HitInfo
            {
                dmg = 5, w = new HitWindow { launch = true }, contact = fighter.Pos + Vector2.up,
                kb = new Vector2(-2f, 3f), moveId = "test.hit"
            });
            Assert.AreEqual(interruption, fighter.state);
            if (interruption == FState.Launched) Assert.IsTrue(fighter.FallingPhysically);
            if (id == Raikon.Id) fighter.StoryKneel(null, instant: true);

            fighter.PoseOutput(0f, 0f, _now);
            Assert.Greater(Vertices(), 0, "hitstop preserves the last stroke");
            _now += Dt;
            fighter.PoseOutput(0f, Dt, _now);
            Assert.Greater(Vertices(), 0, "an interruption should still allow a short fade");
            _now += 0.5f;
            fighter.PoseOutput(0f, Dt, _now);
            Assert.Zero(Vertices(), "no stroke should remain after its lifetime");
        }
    }
}
