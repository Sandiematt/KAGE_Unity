using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Hollow meeting scenes on the Prologue road (SAN-139, SAN-133 seam 1): the Prologue's real road (a <see cref="StretchSession"/>
    /// on the JS data plus the Prologue's additions) and the game's real story script, built with the fight builder on a manual clock, with a
    /// <see cref="StoryDirector"/> in the loop as the stage world runs it. The meeting scene plays when Kage reaches the tutorial Hollow's
    /// encounter and the Hollow has appeared, before it fights; the Hollow Shade's line plays before the Shade fights; the closing line plays
    /// when the last Hollow has fallen. Fighters are held through every scene, never mid-combat, and the encounter fights as before afterwards.
    /// </summary>
    public class StoryHollowSceneTests
    {
        const float Dt = 1f / 60f;
        const string Opening = "prologue.1.before", Meeting = "prologue.1.hollow_meeting", ShadeLine = "prologue.1.hollow_shade", Closing = "prologue.1.last_hollow";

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
            public GameObject root;
            public FightBuilder b;
            public FightContext ctx;
            public Fighter kage;
            public StretchSession session;
            public StretchRoad road;
            public CombatEventLog log;
            public StoryDirector director;
            public FightStager stager;
            public readonly HashSet<string> seen = new();

            public void Frame()
            {
                director.Update(Dt);
                b.Loop.StepHeadless();
                director.TryStretchScene(session);
            }

            public bool RunUntil(System.Func<bool> until, int maxFrames, System.Action after = null)
            {
                for (int i = 0; i < maxFrames && !until(); i++) { Frame(); after?.Invoke(); }
                return until();
            }

            public IEnumerable<CombatEvent> Of(CombatEventType t) => log.All.Where(e => e.Type == t);
            public int MovesBy(Fighter f, int fromIndex = 0) => log.All.Skip(fromIndex).Count(e => e.Type == CombatEventType.MoveStarted && e.Source == f);
            public Fighter Foe(string characterId) => session.Foes.FirstOrDefault(f => f.CharacterId == characterId);

            /// <summary>Plays the running scene to its end, pressing Confirm like a player reading at once; returns the speakers of its lines (a whisper marked with ~).</summary>
            public List<string> ReadScene()
            {
                var said = new List<string>();
                for (int guard = 0; guard < 80 && director.SceneRunning; guard++)
                {
                    var v = director.View(InputDeviceKind.Keyboard).Value;
                    if (v.kind == DialogueKind.Line && v.lineDone) said.Add(v.speakerId + (v.style == SpeakerTextStyle.Whisper ? "~" : ""));
                    director.Advance();
                    Frame();
                }
                return said;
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

        /// <summary>The Prologue's road with Kage at its start; <paramref name="seenScenes"/> are already seen (the opening always is, so the road starts at once).</summary>
        Road Build(params string[] seenScenes)
        {
            var r = new Road { root = new GameObject("PrologueRoad") };
            _roots.Add(r.root);
            r.seen.Add(Opening);
            // the three clue scenes (SAN-143) lie on the road before the Hollow: these tests are about the Hollow, so they are seen
            foreach (var clue in new[] { "recording", "photograph", "note" }) r.seen.Add("prologue.1.clue_" + clue);
            foreach (var s in seenScenes) r.seen.Add(s);
            var data = StretchData.FromId("prologue.1");
            r.b = new FightBuilder(r.root.transform, 139, manualClock: true);
            var input = new RoadKage();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.damageMul = 4f;
            def.healthMul = 20f;
            r.kage = r.b.Spawn(def, 0, input);
            r.ctx = r.b.Build();
            r.road = StretchRoad.BuildPhysics(r.root.transform, data, r.ctx.Bounds);
            r.log = new CombatEventLog(r.ctx.Events);
            r.session = new StretchSession(r.ctx, r.b, data, r.kage, foeInput: _ => new AIInputSource { level = 0.6f });
            input.Session = r.session;
            r.road.Bind(r.session);
            r.ctx.Begin();
            r.session.Begin();
            var script = StoryScripts.Main;
            r.stager = new FightStager(r.ctx, r.kage);
            r.stager.CastCharacters(script);
            r.director = new StoryDirector(r.ctx, script, "prologue.1", r.seen.Contains, id => r.seen.Add(id), r.stager);
            r.director.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, r.director.Now, "the opening is seen: the road starts");
            return r;
        }

        // ---------------- the meeting ----------------

        [Test]
        public void The_meeting_plays_when_Kage_reaches_the_tutorial_Hollows_encounter_and_holds_him_and_the_Hollow_until_it_ends()
        {
            var r = Build();
            Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000), "Kage walks the road and the scene starts");
            var started = r.Of(CombatEventType.SceneStarted).Single();
            Assert.AreEqual(Meeting, started.Name);
            Assert.AreEqual(StretchState.Encounter, r.session.State, "at the tutorial Hollow's encounter");
            Assert.AreEqual(1, r.session.EncounterNumber);
            var hollow = r.Foe("hollow_tutorial");
            Assert.IsNotNull(hollow, "the Hollow has appeared on the road");
            Assert.AreEqual(0, r.MovesBy(hollow), "before it fights");
            Assert.IsInstanceOf<HeldInput>(hollow.input, "the Hollow is held");
            Assert.IsInstanceOf<HeldInput>(r.kage.input, "and so is Kage");
            Assert.AreSame(hollow, r.stager.Resolve("hollow"), "the Hollow speaker is the Hollow on the road");

            // the scene waits for the player: nobody moves or strikes however long it takes
            float kx = r.kage.Pos.x, hx = hollow.Pos.x;
            int from = r.log.All.Count;
            for (int i = 0; i < 400; i++) r.Frame();
            Assert.IsTrue(r.director.SceneRunning, "still waiting on the player");
            Assert.AreEqual(0, r.MovesBy(r.kage, from) + r.MovesBy(hollow, from), "no move starts");
            Assert.AreEqual(kx, r.kage.Pos.x, 0.05f);
            Assert.AreEqual(hx, hollow.Pos.x, 0.05f);
            Assert.AreEqual(0, r.Of(CombatEventType.SceneEnded).Count());

            // the approved exchange, the Hollow's lines in the whisper style
            var said = r.ReadScene();
            CollectionAssert.AreEqual(new[] { "kage", "hollow~", "kage", "hollow~", "kage" }, said);
            Assert.AreEqual(Meeting, r.Of(CombatEventType.SceneEnded).Single().Name);
            CollectionAssert.Contains(r.seen, Meeting, "marked seen");
            Assert.AreEqual("gather", r.stager.PropStates["hollow_ash"]);

            // then the encounter fights as before
            from = r.log.All.Count;
            Assert.IsTrue(r.RunUntil(() => r.session.EncountersCleared >= 1 || r.director.SceneRunning, 3000));
            Assert.IsInstanceOf<AIInputSource>(hollow.input, "the Hollow has its AI back");
            Assert.IsNotInstanceOf<HeldInput>(r.kage.input, "and Kage his own input");
            Assert.Greater(r.MovesBy(r.kage, from), 0, "Kage fights the Hollow");
            Assert.AreEqual(1, r.session.EncountersCleared, "and the encounter is cleared as it always was");
        }

        [Test]
        public void Skipping_the_meeting_ends_it_and_the_encounter_fights()
        {
            var r = Build();
            Assert.IsTrue(r.RunUntil(() => r.director.SceneRunning, 3000));
            for (int i = 0; i < 20; i++) r.Frame();
            r.director.Skip();
            Assert.AreEqual(StoryDirector.Beat.Play, r.director.Now);
            Assert.AreEqual("gather", r.stager.PropStates["hollow_ash"], "the final staging is applied");
            CollectionAssert.Contains(r.seen, Meeting, "a skipped scene is seen");
            int from = r.log.All.Count;
            Assert.IsTrue(r.RunUntil(() => r.session.EncountersCleared >= 1 || r.director.SceneRunning, 3000));
            Assert.Greater(r.MovesBy(r.kage, from), 0);
            Assert.AreEqual(1, r.session.EncountersCleared);
        }

        // ---------------- the Shade and the closing line ----------------

        [Test]
        public void The_Shade_line_plays_before_the_Shade_fights_and_the_closing_line_after_the_last_Hollow_falls()
        {
            var r = Build();
            var starts = new List<string>();
            var atStart = new Dictionary<string, string>();
            r.director.SceneBegan += sc =>
            {
                starts.Add(sc.id);
                var foes = r.session.Foes.ToList();
                atStart[sc.id] = $"enc={r.session.EncounterNumber} cleared={r.session.EncountersCleared} alive={r.session.FoesLeft} "
                    + $"foeMoves={foes.Sum(f => r.MovesBy(f))} attacking={foes.Any(f => f.InAttackMove)}";
            };
            Assert.IsTrue(r.RunUntil(() => r.session.Cleared || r.session.Failed, 14000, () => { if (r.director.SceneRunning) r.ReadScene(); }),
                "the Prologue road is walked to its end");
            Assert.IsTrue(r.session.Cleared, "Kage clears the road");
            CollectionAssert.AreEqual(new[] { Meeting, ShadeLine, Closing }, starts, "the three scenes, in road order, each once");
            StringAssert.Contains("foeMoves=0 attacking=False", atStart[Meeting], "the Hollow hasn't fought yet");
            StringAssert.Contains("enc=2", atStart[ShadeLine]);
            StringAssert.Contains("foeMoves=0 attacking=False", atStart[ShadeLine], "the Shade hasn't fought yet");
            StringAssert.Contains("cleared=2 alive=0", atStart[Closing], "both Hollows are down");
            Assert.Less(r.Of(CombatEventType.SceneStarted).Last().Frame, r.Of(CombatEventType.StageCleared).Single().Frame,
                "the closing line comes before the stage is cleared");
        }

        [Test]
        public void Scenes_already_seen_are_skipped_and_the_road_plays_through()
        {
            var r = Build(Meeting, ShadeLine, Closing);
            Assert.IsTrue(r.RunUntil(() => r.session.Cleared || r.session.Failed, 14000));
            Assert.IsTrue(r.session.Cleared);
            Assert.AreEqual(0, r.Of(CombatEventType.SceneStarted).Count(), "no scene on a replay");
        }
    }
}
