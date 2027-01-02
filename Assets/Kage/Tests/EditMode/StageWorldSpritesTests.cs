using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The sprite fighters in the campaign's own worlds (SAN-196): <see cref="StageWorld"/> as the flow builds it, with its HUD, effects, story and
    /// waves, stepped through a whole stage. Every other sprite test builds its fight with a FightBuilder of its own.
    /// </summary>
    public class StageWorldSpritesTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject _root, _vfx;
        StageWorld _world;
        StageSprites _sprites;
        SimulationMode2D _mode;
        float _timeScale;
        FightLoop _loop;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _timeScale = Time.timeScale;
            _root = new GameObject("Stage world sprites");
            // edit mode runs no Awake: the worlds read the effects through Vfx.I
            _vfx = new GameObject("VFX");
            typeof(Vfx).GetMethod("Awake", Private).Invoke(_vfx.AddComponent<Vfx>(), null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            _sprites?.Prepare(null);
            _sprites = null;
            typeof(Vfx).GetMethod("OnDestroy", Private).Invoke(_vfx.GetComponent<Vfx>(), null);
            Object.DestroyImmediate(_vfx);
            foreach (var cam in Object.FindObjectsByType<CameraRig>()) Object.DestroyImmediate(cam.gameObject);
            GameFeel.ManualClock = null;
            GameFeel.paused = false;
            GameFeel.SetStoryPaused(false);
            Time.timeScale = _timeScale;
            Physics2D.simulationMode = _mode;
        }

        /// <summary>Goes at whoever he faces, and presses the three buttons in turn.</summary>
        sealed class Masher : IInputSource
        {
            int _n;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                float away = self.opponent != null ? self.opponent.Pos.x - self.Pos.x : 2f;
                if (Mathf.Abs(away) > 1.1f) { o.dx = away < 0f ? -1 : 1; return o; }
                if (++_n % 11 == 0) switch (_n / 11 % 4) { case 0: o.k = true; break; case 1: o.x = true; break; case 2: o.s = true; break; default: o.p = true; break; }
                return o;
            }
        }

        void Build(string stage)
        {
            _sprites = new StageSprites();
            _sprites.Prepare(stage);
            _world = StageWorld.Create(_root.transform, stage, GameRules.DefaultSave(false), _sprites);
            Physics2D.simulationMode = SimulationMode2D.Script;
            _loop = _world.Fight.Fighters[0].GetComponentInParent<FightLoop>();
            _world.Player.input = new Masher();
        }

        static void Call(object on, string method, params object[] with) => on.GetType().GetMethod(method, Private).Invoke(on, with);

        /// <summary>One frame as the stage has it: the fight, then the world's own update with its HUD.</summary>
        void Step(int frames = 1)
        {
            // the portraits of a scene are built as a fight of their own, which gives the physics back to the engine: nobody would come down again
            Physics2D.simulationMode = SimulationMode2D.Script;
            for (int i = 0; i < frames; i++)
            {
                // a body's interpolation is for the frames between two steps, and there are none here
                foreach (var f in _world.Fight.Fighters) if (f != null) f.rb.interpolation = RigidbodyInterpolation2D.None;
                if (!_loop.StepHeadless())
                    // a scene holds the fight, and the game goes on drawing it
                    foreach (var f in _world.Fight.Fighters.Where(f => f != null))
                    {
                        f.PoseOutput(1f, 1f / 60f, 0f);
                        Call(f, "DrawSprites", 1f / 60f, 1f / 60f);
                    }
                Drawn();
            }
        }

        /// <summary>Whoever has a set is drawn from it, and nothing of his part set shows.</summary>
        void Drawn()
        {
            foreach (var f in _world.Fight.Fighters.Where(f => f != null && f.gameObject.activeInHierarchy))
            {
                var set = _sprites.Get(f.CharacterId);
                if (set == null) { Assert.IsNull(f.Sprites, f.FighterId); continue; }
                Assert.IsNotNull(f.Sprites, f.FighterId + " is drawn by his part set");
                Assert.AreSame(set, f.Sprites.Set.Whole, f.FighterId);      // in whatever stance the fight has brought him to
                Assert.IsNotNull(f.Sprites.Body.sprite, f.FighterId);
                Assert.IsNotNull(f.Sprites.Body.sprite.texture, f.FighterId);
                foreach (var r in f.rig.Renderers)
                    if (r != null && !r.forceRenderingOff) Assert.Fail($"{f.FighterId} shows {r.name} of his part set over his drawing");
                // a knocked-out body lies where its hips are thrown to
                float away = f.state == FState.KO && !f.Kneeling ? f.rig.Bone(B.Hips).position.x - f.Pos.x : 0f;
                Assert.Less(Mathf.Abs(away), 6f, $"{f.FighterId} is thrown out of the picture");
                Assert.Less(Mathf.Abs(f.Sprites.Body.transform.position.x - f.Pos.x), Mathf.Abs(away) + 1f, $"{f.FighterId} in {f.state} is drawn away from where he stands");
            }
        }

        void Fell(Fighter f, bool inTheAir)
        {
            // the game's blows land inside a frame, after it has put back the pose the fight goes by
            void Land(HitInfo blow) { Call(f, "RestoreCombatPose"); f.ReceiveHit(blow); }
            HitInfo Blow(int dmg, bool launch) => new()
            {
                attacker = _world.Player, dmg = dmg, kb = new Vector2(2f, launch ? 6f : 1f), contact = f.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = dmg, level = HitLevel.Unblockable, stun = 20, kb = new Vector2(2f, launch ? 6f : 1f), heavy = true, launch = launch },
            };
            if (inTheAir)
            {
                for (int i = 0; i < 240 && f.state != FState.Launched; i++) { if (f.state != FState.Down) Land(Blow(1, true)); Step(); }
                Step(12);
            }
            for (int i = 0; i < 400 && f.state != FState.KO; i++) { f.health = 1f; Land(Blow(999, false)); Step(); }
            Assert.AreEqual(FState.KO, f.state, f.FighterId);
        }

        void SkipScene()
        {
            for (int i = 0; i < 30 && _world.Story.SceneRunning; i++) { _world.Story.Skip(); _world.Story.Update(1f / 60f); }
            Assert.IsFalse(_world.Story.SceneRunning);
            _world.Story.Update(1f / 60f);
        }

        static string[] Roads => GameRules.Stages.Where(s => s.Kind == StageKind.Stretch && !s.ComingSoon).Select(s => s.Id).ToArray();
        static string[] Duels => GameRules.Stages.Where(s => s.Kind != StageKind.Stretch && s.Kind != StageKind.Spar && !s.ComingSoon).Select(s => s.Id).ToArray();

        [TestCaseSource(nameof(Roads))]
        public void A_road_draws_every_wave_from_its_sets_through_to_the_end(string stage)
        {
            Build(stage);
            Drawn();
            _world.Begin();
            _world.Story.TitleCardDone();
            SkipScene();
            Call(_world, "StartRoad");
            var road = _world.Stretch;
            var met = new HashSet<string>();
            int wave = 0, felled = 0;
            for (int i = 0; i < 60 * 600 && !road.Cleared && !road.Failed; i++)
            {
                if (road.StretchWave != wave)
                {
                    wave = road.StretchWave;
                    Step(240);
                }
                _world.Player.health = _world.Player.maxHealth;
                foreach (var f in road.Foes.Where(f => f != null && f.state != FState.KO).ToList())
                {
                    met.Add(f.OwnId);
                    if (road.FoesLeft > 0) Fell(f, felled++ % 2 == 0);
                }
                if (road.FoesLeft == 0 && !road.GateClosed)
                {
                    // on to the next gate
                    var next = road.Data.Encounters.FirstOrDefault(e => e.X > _world.Player.Pos.x);
                    float x = next != null ? (float)next.X + .1f : (float)road.Data.Length;
                    if (_world.Player.Pos.x < x - .2f) _world.Player.BackToMark(x, 1f);
                }
                Step(4);
                Call(_world, "UpdateRoad");
            }
            Assert.IsTrue(road.Cleared, $"stopped in wave {road.StretchWave}, {road.FoesLeft} foes left");
            CollectionAssert.IsSubsetOf(road.Data.Encounters.SelectMany(e => e.Waves).SelectMany(w => w).Distinct(), met);
        }

        [TestCaseSource(nameof(Duels))]
        public void A_duel_draws_its_fight_its_end_and_the_scene_after_it(string stage)
        {
            Build(stage);
            Drawn();
            _world.Begin();
            _world.Match.Update(1f, 0f);
            _world.Match.Update(1f, 0f);
            SkipScene();
            Call(_world, "AfterScene");
            _world.Player.controlEnabled = _world.Foe.controlEnabled = true;
            for (int i = 0; i < 60; i++)
            {
                Step(20);
                _world.Player.health = _world.Player.maxHealth;
                _world.Hud.Tick(_world.Player, _world.Foe, 0f, 1, false);
                if (_world.Story.SceneRunning) { SkipScene(); Call(_world, "AfterScene"); }
            }
            Fell(_world.Foe, false);
            Step(150);
            _world.Player.Win();
            Step(90);
            Assert.AreEqual("Noto", _world.Player.Sprites.Clip.id, "his sword goes home");
            Assert.AreEqual(10, (int)_world.Player.Sprites.Exposure, "and stays there");

            _world.Story.PlayDone(true);
            if (GameRules.Stage(stage).SceneAfter == null) return;       // no scene after the duels of Acts II to IV yet
            Assert.IsTrue(_world.Story.SceneRunning, "the scene after the win");
            for (int i = 0; i < 1200 && !_world.Foe.Kneeling; i++) { _world.Story.Update(1f / 60f); if (i % 60 == 59) _world.Story.Advance(); Step(); }
            Assert.IsTrue(_world.Foe.Kneeling, "he kneels");
            Step();
            if (_world.Foe.Sprites != null)
            {
                Assert.AreSame(_world.Foe.Sprites.Set.Clips[SpriteClips.Kneel], _world.Foe.Sprites.Clip, "his stance's own");
                Assert.Less(_world.Foe.Sprites.Exposure, 1.5f, "he sinks onto his knee, from the first drawing");
                Step(60);
                Assert.AreEqual(_world.Foe.Sprites.Clip.frameCount - 1, (int)_world.Foe.Sprites.Exposure, "and stays there");
            }
            SkipScene();
            Step(30);
            _world.FrameResults();
        }

        [Test]
        public void A_kneel_starts_from_its_first_drawing_however_long_he_lay_and_is_whole_when_its_scene_is_skipped()
        {
            Build("act1.sub2");
            var foe = _world.Foe;
            foe.BeginFight();
            Fell(foe, false);
            Step(240);
            foe.StoryKneel(_world.Player, false);
            Step(2);
            Assert.AreEqual(SpriteClips.Kneel, foe.Sprites.Clip.id);
            Assert.Less(foe.Sprites.Exposure, 1.5f, "from the start");
            foe.ClearStoryPose();
            foe.StoryKneel(_world.Player, true);
            Step(1);
            Assert.AreEqual(foe.Sprites.Clip.frameCount - 1, (int)foe.Sprites.Exposure, "at once");
        }
    }
}
