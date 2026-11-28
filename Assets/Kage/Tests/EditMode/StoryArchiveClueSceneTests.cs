using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Act I archive clues on the Ruined Military Archive road (SAN-150, SAN-133 seam 1): the real road (a <see cref="StretchSession"/> on
    /// the stage table, three encounters in front of the evidence) and the game's real story script, built with the fight builder on a
    /// manual clock with a <see cref="StoryDirector"/> in the loop as the stage world runs it. Each of the three clues (the sword marks, the
    /// burnt report, Takashi's recording) opens when Kage reaches it outside an encounter, in road order, never during a fight, once per visit.
    /// </summary>
    public class StoryArchiveClueSceneTests
    {
        const float Dt = 1f / 60f;
        const string Stage = "act1.stretch4";
        const int GiveUp = 90000;
        static readonly string[] ClueScenes = { "act1.stretch4.clue_marks", "act1.stretch4.clue_report", "act1.stretch4.clue_recording" };

        /// <summary>Kage on the road: walks right while no encounter is on, and fights with the AI while a foe stands.</summary>
        sealed class RoadKage : IInputSource
        {
            public StretchSession Session;
            readonly AIInputSource _ai = new() { level = 0.9f };
            public void Sample() { _ai.Sample(); }
            public FrameInput Poll(Fighter self)
            {
                if (Session == null || Session.State == StretchState.Walking) return new FrameInput { dx = 1 };
                return Session.FoesLeft == 0 ? default : _ai.Poll(self);
            }
        }

        sealed class Road
        {
            public FightBuilder b;
            public Fighter kage;
            public StretchSession session;
            public CombatEventLog log;
            public StoryDirector director;
            public SaveData save = GameRules.DefaultSave(false);
            /// <summary>Every clue scene that began while an encounter was on (the gate shut or a foe standing): must stay empty.</summary>
            public readonly List<string> ClueScenesDuringAnEncounter = new();

            public void Frame()
            {
                bool before = director.SceneRunning;
                director.Update(Dt);
                b.Loop.StepHeadless();
                director.TryStretchScene(session);
                if (!before && director.SceneRunning && ClueScenes.Contains(director.Scene.Scene.id) && (session.GateClosed || session.FoesLeft > 0))
                    ClueScenesDuringAnEncounter.Add(director.Scene.Scene.id);
            }

            public List<string> Started() => log.All.Where(e => e.Type == CombatEventType.SceneStarted).Select(e => e.Name).ToList();

            /// <summary>Reads the running scene to its end, pressing Confirm like a player; returns what it showed in order ("doc:marks", "line:kage").</summary>
            public List<string> ReadScene()
            {
                var shown = new List<string>();
                for (int guard = 0; guard < 120 && director.SceneRunning; guard++)
                {
                    var v = director.View(InputDeviceKind.Keyboard).Value;
                    string tag = v.kind == DialogueKind.Document ? "doc:" + v.clue : v.kind == DialogueKind.Line ? "line:" + v.speakerId : null;
                    if (tag != null && (shown.Count == 0 || shown[shown.Count - 1] != tag)) shown.Add(tag);
                    director.Advance();
                    Frame();
                }
                return shown;
            }

            /// <summary>
            /// Plays the road on (reading every other scene on the way, as a player would) until the clue scene <paramref name="id"/> starts;
            /// returns what it showed once read to its end, or null when the road ran out first.
            /// </summary>
            public List<string> ReadClue(string id, out float kageXWhenItOpened)
            {
                kageXWhenItOpened = float.NaN;
                for (int i = 0; i < GiveUp; i++)
                {
                    Frame();
                    if (!director.SceneRunning) continue;
                    if (director.Scene.Scene.id == id)
                    {
                        kageXWhenItOpened = kage.Pos.x;
                        return ReadScene();
                    }
                    ReadScene();
                }
                return null;
            }
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; StoryScripts.Reload(); }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        /// <summary>The archive road with Kage at its start, directed as the stage world does; the opening scene is skipped so the road starts at once.</summary>
        Road Build(SaveData save = null)
        {
            var root = new GameObject("ArchiveRoad");
            _roots.Add(root);
            var script = StoryScripts.Main;
            var r = new Road();
            if (save != null) r.save = save;
            var data = StretchData.FromId(Stage);
            r.b = new FightBuilder(root.transform, 150, manualClock: true);
            var input = new RoadKage();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.damageMul = 12f;
            def.healthMul = 80f;
            r.kage = r.b.Spawn(def, 0, input);
            var ctx = r.b.Build();
            var road = StretchRoad.BuildPhysics(root.transform, data, ctx.Bounds);
            r.log = new CombatEventLog(ctx.Events);
            r.session = new StretchSession(ctx, r.b, data, r.kage, foeInput: _ => new AIInputSource { level = 0.6f });
            input.Session = r.session;
            road.Bind(r.session);
            ctx.Begin();
            r.session.Begin();
            var stager = new FightStager(ctx, r.kage);
            stager.CastCharacters(script);
            r.director = new StoryDirector(ctx, script, Stage, id => id == Stage + ".before" || !GameRules.ScenePlays(r.save, id), id => GameRules.MarkSceneSeen(r.save, id), stager);
            r.director.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, r.director.Now, "the opening is seen: the road starts");
            return r;
        }

        [Test]
        public void The_three_archive_clues_open_in_road_order_at_their_places_outside_every_encounter_each_showing_its_document_then_Kages_lines()
        {
            var r = Build();
            var clues = StretchData.FromStage(Stage).Clues;
            var expectedShown = new[]
            {
                new[] { "doc:marks", "line:kage" },
                new[] { "doc:report", "line:kage" },
                new[] { "doc:recording", "line:kage" },
            };
            float last = 0f;
            for (int n = 0; n < 3; n++)
            {
                var shown = r.ReadClue(ClueScenes[n], out float x);
                Assert.IsNotNull(shown, ClueScenes[n] + " opens on the road");
                CollectionAssert.AreEqual(expectedShown[n], shown);
                Assert.GreaterOrEqual(x, (float)clues[n].X - 0.05f, ClueScenes[n] + ": Kage has reached the clue");
                Assert.Less(x, (float)clues[n].X + 1.0f, ClueScenes[n] + ": and not walked far past it");
                Assert.Greater(x, last, "in road order");
                last = x;
                Assert.AreEqual(StretchState.Walking, r.session.State, "outside any encounter");
                Assert.AreEqual(3, r.session.EncountersCleared, "the road's three fights are behind him");
            }
            CollectionAssert.AreEqual(ClueScenes, r.Started().Where(id => ClueScenes.Contains(id)).ToList());
            CollectionAssert.IsEmpty(r.ClueScenesDuringAnEncounter, "no clue scene ever starts while a fight is on");
        }

        [Test]
        public void An_archive_clue_opens_once_per_visit_and_a_replay_opens_them_again()
        {
            var r = Build();
            for (int n = 0; n < 3; n++) Assert.IsNotNull(r.ReadClue(ClueScenes[n], out _), "clue " + (n + 1));
            for (int i = 0; i < 600; i++) r.Frame();
            Assert.AreEqual(3, r.Started().Count(id => ClueScenes.Contains(id)), "each exactly once as Kage walks on");
            foreach (var id in ClueScenes) Assert.IsTrue(GameRules.IsSceneSeen(r.save, id), id + ": marked seen on the save");

            // the next visit: the save has them seen, and they play again (ADR-0011: a story scene replays on every visit)
            Object.DestroyImmediate(_roots[0]);
            _roots.Clear();
            var again = Build(r.save);
            Assert.IsNotNull(again.ReadClue(ClueScenes[0], out _), "the first clue opens again on the replay");
        }
    }
}
