using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Clues on the Prologue road (SAN-143, SAN-133 seam 1): the real road (a <see cref="StretchSession"/> on the stage table) and the game's
    /// real story script, built with the fight builder on a manual clock, with a <see cref="StoryDirector"/> in the loop as the stage world
    /// runs it. A clue's scene opens when Kage reaches the clue outside an encounter, with its document first and Kage's lines after; never
    /// during an encounter; once per visit; the fighters are held while it runs.
    /// </summary>
    public class StoryClueSceneTests
    {
        const float Dt = 1f / 60f;
        const string Opening = "prologue.1.before";
        static readonly string[] ClueScenes = { "prologue.1.clue_recording", "prologue.1.clue_photograph", "prologue.1.clue_note" };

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
            /// <summary>The save: the stage world marks a scene seen on it when it ends, and (SAN-141) a seen scene still plays on every visit.</summary>
            public readonly SaveData save = GameRules.DefaultSave(false);

            public void Frame()
            {
                director.Update(Dt);
                b.Loop.StepHeadless();
                director.TryStretchScene(session);
            }

            public bool RunUntil(System.Func<bool> until, int maxFrames)
            {
                for (int i = 0; i < maxFrames && !until(); i++) Frame();
                return until();
            }

            public List<string> Started() => log.All.Where(e => e.Type == CombatEventType.SceneStarted).Select(e => e.Name).ToList();

            /// <summary>Reads the running scene to its end, pressing Confirm like a player; returns what it showed in order ("doc:recording", "line:kage").</summary>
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

        /// <summary>
        /// The Prologue's road with Kage at its start, directed as the stage world does (the save's rule: every scene plays on every visit).
        /// The opening is skipped so the road starts at once; <paramref name="seenScenes"/> are already marked seen on the save.
        /// </summary>
        Road Build(StoryScript script, params string[] seenScenes)
        {
            var root = new GameObject("ClueRoad");
            _roots.Add(root);
            var r = new Road();
            foreach (var s in seenScenes) GameRules.MarkSceneSeen(r.save, s);
            var data = StretchData.FromId("prologue.1");
            r.b = new FightBuilder(root.transform, 143, manualClock: true);
            var input = new RoadKage();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.damageMul = 4f;
            def.healthMul = 20f;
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
            r.director = new StoryDirector(ctx, script, "prologue.1", id => id == Opening || !GameRules.ScenePlays(r.save, id), id => GameRules.MarkSceneSeen(r.save, id), stager);
            r.director.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, r.director.Now, "the opening is seen: the road starts");
            return r;
        }

        // ---------------- opening ----------------

        [Test]
        public void The_first_clue_opens_when_Kage_reaches_it_outside_an_encounter_with_its_document_up()
        {
            var r = Build(StoryScripts.Main);
            var recording = StretchData.FromStage("prologue.1").Clues.First(c => c.Id == "recording");
            Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000), "Kage walks the road and a scene starts");
            Assert.AreEqual(new[] { ClueScenes[0] }, r.Started().ToArray(), "the recording first");
            Assert.GreaterOrEqual(r.kage.Pos.x, (float)recording.X - 0.05f, "Kage has reached the clue");
            Assert.Less(r.kage.Pos.x, (float)recording.X + 1.0f, "and not walked far past it");
            Assert.AreEqual(StretchState.Walking, r.session.State, "outside any encounter");
            var v = r.director.View(InputDeviceKind.Keyboard).Value;
            Assert.AreEqual(DialogueKind.Document, v.kind, "the document is the first thing up");
            Assert.AreEqual(ClueKind.Recording, v.clueKind);
        }

        [Test]
        public void The_three_clues_open_in_road_order_each_showing_its_document_then_Kages_lines()
        {
            var r = Build(StoryScripts.Main);
            var order = new List<string>();
            var shown = new List<string>();
            for (int n = 0; n < 3; n++)
            {
                Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000), "scene " + (n + 1) + " starts");
                shown.AddRange(r.ReadScene());
                Assert.IsFalse(r.director.SceneRunning);
            }
            CollectionAssert.AreEqual(ClueScenes, r.Started());
            CollectionAssert.AreEqual(new[] { "doc:recording", "line:kage", "doc:photograph", "line:kage", "doc:note", "line:kage" }, shown);
            Assert.AreEqual(StretchState.Walking, r.session.State, "all three before the first encounter");
        }

        // ---------------- holding ----------------

        [Test]
        public void Kage_stands_held_while_a_clue_scene_runs_and_gets_his_input_back_after()
        {
            var r = Build(StoryScripts.Main);
            Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000));
            Assert.IsInstanceOf<HeldInput>(r.kage.input);
            for (int i = 0; i < 45; i++) r.Frame();      // the last of his stride settles
            float x = r.kage.Pos.x;
            for (int i = 0; i < 90; i++) r.Frame();
            Assert.AreEqual(x, r.kage.Pos.x, 0.02f, "Kage does not walk on while the document is up");
            r.ReadScene();
            r.Frame(); r.Frame();
            Assert.IsNotInstanceOf<HeldInput>(r.kage.input, "his own input is back");
            Assert.IsTrue(r.RunUntil(() => r.kage.Pos.x > x + 0.3f, 600), "and he walks on (the photograph is a little way ahead)");
        }

        // ---------------- once per visit, and on replays ----------------

        [Test]
        public void A_clue_opens_once_per_visit_and_does_not_reopen_as_Kage_walks_on()
        {
            var r = Build(StoryScripts.Main);
            for (int n = 0; n < 3; n++) { Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000)); r.ReadScene(); }
            Assert.IsTrue(r.RunUntil(() => r.kage.Pos.x > 12f, 3000));
            for (int i = 0; i < 300; i++) r.Frame();
            Assert.AreEqual(3, r.Started().Count(id => ClueScenes.Contains(id)), "each exactly once");
        }

        [Test]
        public void A_replay_opens_the_clues_again_even_though_the_save_has_them_seen()
        {
            var r = Build(StoryScripts.Main, ClueScenes);
            foreach (var id in ClueScenes) Assert.IsTrue(GameRules.IsSceneSeen(r.save, id), "the save has them seen");
            for (int n = 0; n < 3; n++) { Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000), "clue " + (n + 1) + " opens again"); r.ReadScene(); }
            CollectionAssert.AreEqual(ClueScenes, r.Started());
        }

        [Test]
        public void A_clue_scene_ends_marked_seen_so_the_save_remembers_it()
        {
            var r = Build(StoryScripts.Main);
            Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000));
            Assert.IsFalse(GameRules.IsSceneSeen(r.save, ClueScenes[0]));
            r.ReadScene();
            Assert.IsTrue(GameRules.IsSceneSeen(r.save, ClueScenes[0]));
        }

        // ---------------- never during an encounter ----------------

        /// <summary>A clue scene placed inside the tutorial Hollow's arena (22.6 to 27.8 m): what a clue would do if one lay in an encounter.</summary>
        static StoryScript ClueInTheEncounter() => StoryScript.Parse(@"{
            ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
            ""scenes"": [ { ""id"": ""in.the.arena"", ""stage"": ""prologue.1"", ""hook"": ""road"", ""at"": 24, ""steps"": [
                { ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"" },
                { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" } ] } ] }");

        [Test]
        public void A_clue_in_an_encounters_arena_never_opens_while_the_encounter_is_on_and_opens_once_it_is_over()
        {
            var r = Build(ClueInTheEncounter());
            bool inEncounterWhenOpened = false;
            for (int i = 0; i < 9000 && !r.director.SceneRunning; i++)
            {
                r.Frame();
                if (r.director.SceneRunning) inEncounterWhenOpened = r.session.GateClosed || r.session.FoesLeft > 0;
            }
            Assert.IsTrue(r.director.SceneRunning, "after the Hollow is beaten the clue opens");
            Assert.IsFalse(inEncounterWhenOpened, "and not before: no scene starts while the gate is shut or a foe stands");
            Assert.GreaterOrEqual(r.session.EncountersCleared, 1, "the encounter was fought through first");
            Assert.AreEqual(new[] { "in.the.arena" }, r.Started().ToArray());
        }
    }
}
