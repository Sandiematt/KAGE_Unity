using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Story scenes inside a fight (SAN-135, SAN-133 seam 1): headless fights built with the fight builder and stepped on a manual clock,
    /// with a <see cref="StoryDirector"/> running the stage's story. While a scene runs no fighter starts a move and the AI doesn't act;
    /// when the scene ends or is skipped, play begins; skipping applies the scene's final staging; the scene's start and end are on the
    /// event stream; a seen scene doesn't play.
    /// </summary>
    public class StorySceneFightTests
    {
        const float Dt = 1f / 60f;

        /// <summary>Presses Punch every 15 frames: a player trying to attack.</summary>
        sealed class Mash : IInputSource
        {
            int _n;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new() { p = ++_n % 15 == 0 };
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        sealed class Fight
        {
            public FightBuilder b;
            public FightContext ctx;
            public Fighter kage, foe;
            public CombatEventLog log;
            public void Step(StoryDirector d, int frames)
            {
                for (int i = 0; i < frames; i++) { d.Update(Dt); b.Loop.StepHeadless(); }
            }
            public int MovesBy(Fighter f, int fromIndex = 0) =>
                log.All.Skip(fromIndex).Count(e => e.Type == CombatEventType.MoveStarted && e.Source == f);
        }

        /// <summary>Kage (mashing Punch) against a sub-boss AI, 2.6 m apart and both in control: the fight as it is when the title card goes.</summary>
        Fight Build(string foeId = Kuroe.Id)
        {
            var root = new GameObject("Story_" + foeId);
            _roots.Add(root);
            var f = new Fight { b = new FightBuilder(root.transform, 1351, manualClock: true) };
            f.b.AddGround();
            f.kage = f.b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new Mash());
            f.foe = f.b.Spawn(CharacterCatalog.Get(foeId), 1, new AIInputSource { level = 0.9f });
            f.ctx = f.b.Build();
            f.log = new CombatEventLog(f.ctx.Events);
            f.ctx.Begin();
            f.kage.ResetForRound(-1.3f, 1f); f.kage.BeginFight();
            f.foe.ResetForRound(1.3f, -1f); f.foe.BeginFight();
            f.b.Loop.StepHeadless();
            return f;
        }

        /// <summary>A sub-boss stage's script: a before-scene of two lines, ending with Kuroe moved and Kage turned away; an after-scene.</summary>
        static StoryScript Script() => StoryScript.Parse(@"{
            ""speakers"": [
              { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } },
              { ""id"": ""kuroe"", ""name"": ""Kuroe"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kuroe"" } }
            ],
            ""scenes"": [
              { ""id"": ""act1.sub1.before"", ""stage"": ""act1.sub1"", ""hook"": ""before"", ""steps"": [
                  { ""kind"": ""line"", ""speaker"": ""kuroe"", ""text"": ""If you're here to report a neighbour, the line starts tomorrow."" },
                  { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""I'm not reporting anyone. I'm looking for someone."", ""direction"": ""He steps closer."" },
                  { ""kind"": ""cue"", ""cue"": ""enter"", ""who"": ""kuroe"", ""x"": 2.4, ""face"": -1 },
                  { ""kind"": ""cue"", ""cue"": ""turn"", ""who"": ""kage"", ""face"": -1 },
                  { ""kind"": ""cue"", ""cue"": ""prop"", ""prop"": ""notice_board"", ""state"": ""painted"" }
              ] },
              { ""id"": ""act1.sub1.after"", ""stage"": ""act1.sub1"", ""hook"": ""after"", ""steps"": [
                  { ""kind"": ""line"", ""speaker"": ""kuroe"", ""text"": ""Huh. The ink really won't take you."" }
              ] }
            ] }");

        // ---------------- holding the fighters ----------------

        [Test]
        public void While_the_before_scene_runs_no_fighter_starts_a_move_and_the_AI_does_not_act()
        {
            var f = Build();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", stager: new FightStager(f.ctx, f.kage));
            float foeX = f.foe.Pos.x, kageX = f.kage.Pos.x;
            int from = f.log.All.Count;
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.BeforeScene, d.Now);
            int frame0 = f.ctx.Clock.Frame;
            f.Step(d, 360);
            Assert.AreEqual(frame0 + 360, f.ctx.Clock.Frame, "the fight loop keeps stepping");
            Assert.AreEqual(0, f.MovesBy(f.kage, from), "Kage's attacks are held");
            Assert.AreEqual(0, f.MovesBy(f.foe, from), "the sub-boss starts no move");
            Assert.AreEqual(foeX, f.foe.Pos.x, 0.05f, "the AI doesn't walk in");
            Assert.AreEqual(kageX, f.kage.Pos.x, 0.05f);
            Assert.AreEqual(StoryDirector.Beat.BeforeScene, d.Now, "a line waits for the player");
        }

        [Test]
        public void After_the_scene_ends_play_begins()
        {
            var f = Build();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", stager: new FightStager(f.ctx, f.kage));
            d.TitleCardDone();
            f.Step(d, 30);
            for (int i = 0; i < 4 && d.SceneRunning; i++) { d.Advance(); f.Step(d, 5); }     // reveal, next, reveal, end
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
            int from = f.log.All.Count;
            f.Step(d, 600);
            Assert.Greater(f.MovesBy(f.kage, from), 0, "Kage's input is back");
            Assert.Greater(f.MovesBy(f.foe, from), 0, "the AI fights");
        }

        [Test]
        public void After_the_scene_is_skipped_play_begins()
        {
            var f = Build();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", stager: new FightStager(f.ctx, f.kage));
            d.TitleCardDone();
            f.Step(d, 20);
            d.Skip();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
            int from = f.log.All.Count;
            f.Step(d, 600);
            Assert.Greater(f.MovesBy(f.kage, from), 0);
            Assert.Greater(f.MovesBy(f.foe, from), 0);
        }

        // ---------------- skipping ----------------

        [Test]
        public void Skipping_ends_the_scene_and_applies_its_final_staging()
        {
            var f = Build();
            var stager = new FightStager(f.ctx, f.kage);
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", stager: stager);
            d.TitleCardDone();
            f.Step(d, 10);
            Assert.AreEqual(1f, f.kage.facing, "Kage still faces the sub-boss before the skip");
            d.Skip();
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(-1f, f.kage.facing, "the scene's last turn is applied");
            Assert.AreEqual(2.4f, f.foe.Pos.x, 1e-3f, "the sub-boss stands where the scene leaves her");
            Assert.AreEqual(-1f, f.foe.facing);
            Assert.AreEqual("painted", stager.PropStates["notice_board"], "the prop ends in its final state");
        }

        [Test]
        public void Skipping_places_a_speaker_who_never_fights_where_the_scene_leaves_him()
        {
            var f = Build();
            var actor = StoryActor.Spawn(_roots[0].transform, Survivor.Def(), -4f, 0f, 1f, ActorPose.Sit);
            var stager = new FightStager(f.ctx, f.kage);
            stager.CastActor("survivor", actor);
            var s = StoryScript.Parse(@"{
                ""speakers"": [
                  { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } },
                  { ""id"": ""survivor"", ""name"": ""The Survivor"", ""portrait"": { ""kind"": ""rig"", ""character"": ""survivor"" } }
                ],
                ""scenes"": [ { ""id"": ""s"", ""stage"": ""act1.stretch1"", ""hook"": ""before"", ""steps"": [
                    { ""kind"": ""line"", ""speaker"": ""survivor"", ""text"": ""Hold on. Hold on, I'm coming with you."" },
                    { ""kind"": ""cue"", ""cue"": ""stand"", ""who"": ""survivor"" },
                    { ""kind"": ""cue"", ""cue"": ""enter"", ""who"": ""survivor"", ""x"": -2.5, ""face"": 1 },
                    { ""kind"": ""cue"", ""cue"": ""frame"", ""speakers"": [ ""kage"", ""survivor"" ] }
                ] } ] }");
            var d = new StoryDirector(f.ctx, s, "act1.stretch1", stager: stager);
            d.TitleCardDone();
            Assert.AreEqual(ActorPose.Sit, actor.State, "he sits until the scene says otherwise");
            d.Skip();
            Assert.AreEqual(ActorPose.Stand, actor.State, "on his feet");
            Assert.AreEqual(-2.5f, actor.X, 1e-4f, "where the walk would have ended");
            Assert.AreEqual(1f, actor.Facing);
            Assert.IsFalse(actor.Busy, "placed at once, not walking");
            CollectionAssert.DoesNotContain(f.ctx.Fighters, actor.GetComponent<Fighter>(), "still no fighter");
        }

        [Test]
        public void A_walk_in_holds_the_scene_until_the_speaker_arrives()
        {
            var f = Build();
            var actor = StoryActor.Spawn(_roots[0].transform, Survivor.Def(), -4f, 0f, 1f);
            var stager = new FightStager(f.ctx, f.kage);
            stager.CastActor("survivor", actor);
            var s = StoryScript.Parse(@"{
                ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } },
                                { ""id"": ""survivor"", ""name"": ""The Survivor"", ""portrait"": { ""kind"": ""rig"", ""character"": ""survivor"" } } ],
                ""scenes"": [ { ""id"": ""w"", ""stage"": ""act1.stretch1"", ""hook"": ""before"", ""steps"": [
                    { ""kind"": ""cue"", ""cue"": ""enter"", ""who"": ""survivor"", ""x"": -3.15 },
                    { ""kind"": ""line"", ""speaker"": ""survivor"", ""text"": ""Ha! That part I'll remember."" }
                ] } ] }");
            var d = new StoryDirector(f.ctx, s, "act1.stretch1", stager: stager);
            d.TitleCardDone();
            Assert.AreEqual(DialogueKind.Staging, d.View(InputDeviceKind.Keyboard).Value.kind, "no line while he walks");
            for (int i = 0; i < 60 * 3 && d.View(InputDeviceKind.Keyboard).Value.kind == DialogueKind.Staging; i++)
            {
                actor.Tick(Dt);
                d.Update(Dt);
            }
            Assert.AreEqual(DialogueKind.Line, d.View(InputDeviceKind.Keyboard).Value.kind, "the line once he has arrived");
            Assert.AreEqual(-3.15f, actor.X, 0.05f);
        }

        // ---------------- the event stream and the seen-once rule ----------------

        [Test]
        public void Scene_started_and_scene_ended_are_on_the_event_stream()
        {
            var f = Build();
            var seen = new List<string>();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", markSeen: seen.Add);
            d.TitleCardDone();
            f.Step(d, 5);
            d.Skip();
            var started = f.log.All.Where(e => e.Type == CombatEventType.SceneStarted).ToArray();
            var ended = f.log.All.Where(e => e.Type == CombatEventType.SceneEnded).ToArray();
            Assert.AreEqual(1, started.Length);
            Assert.AreEqual("act1.sub1.before", started[0].Name);
            Assert.AreEqual(1, ended.Length);
            Assert.AreEqual("act1.sub1.before", ended[0].Name);
            Assert.AreEqual(1, ended[0].Index, "skipped");
            Assert.Greater(ended[0].Frame, started[0].Frame);
            CollectionAssert.AreEqual(new[] { "act1.sub1.before" }, seen, "a skipped scene is marked seen");

            // the after-scene, played to its end
            d.PlayDone(true);
            Assert.AreEqual(StoryDirector.Beat.AfterScene, d.Now);
            f.Step(d, 5);
            d.Advance(); d.Advance();
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
            var last = f.log.All.Last(e => e.Type == CombatEventType.SceneEnded);
            Assert.AreEqual("act1.sub1.after", last.Name);
            Assert.AreEqual(0, last.Index, "played to its end");
            CollectionAssert.AreEqual(new[] { "act1.sub1.before", "act1.sub1.after" }, seen);
        }

        [Test]
        public void A_seen_scene_is_skipped_on_a_replay_and_play_begins_at_once()
        {
            var f = Build();
            var save = GameRules.DefaultSave(false);
            GameRules.MarkSceneSeen(save, "act1.sub1.before");
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1", id => GameRules.IsSceneSeen(save, id), id => GameRules.MarkSceneSeen(save, id));
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
            Assert.AreEqual(0, f.log.Count(CombatEventType.SceneStarted));
            int from = f.log.All.Count;
            f.Step(d, 400);
            Assert.Greater(f.MovesBy(f.foe, from), 0, "nobody is held");
        }

        [Test]
        public void A_loss_shows_the_results_without_the_after_scene()
        {
            var f = Build();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1");
            d.TitleCardDone();
            d.Skip();
            d.PlayDone(false);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
            Assert.AreEqual(1, f.log.Count(CombatEventType.SceneStarted));
        }

        [Test]
        public void A_road_scene_starts_when_Kage_reaches_its_place_and_never_during_an_encounter()
        {
            var f = Build();
            var s = StoryScript.Parse(@"{
                ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
                ""scenes"": [ { ""id"": ""r"", ""stage"": ""act1.stretch1"", ""hook"": ""road"", ""at"": 12, ""steps"": [ { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Smoke."" } ] } ] }");
            var d = new StoryDirector(f.ctx, s, "act1.stretch1");
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now, "no before-scene");
            Assert.IsFalse(d.TryRoadScene(8, false), "not there yet");
            Assert.IsFalse(d.TryRoadScene(13, true), "never during an encounter");
            Assert.IsTrue(d.TryRoadScene(13, false));
            Assert.AreEqual(StoryDirector.Beat.RoadScene, d.Now);
            f.Step(d, 30);      // the last of a move begun before the scene plays out
            int from = f.log.All.Count;
            f.Step(d, 240);
            Assert.AreEqual(0, f.MovesBy(f.foe, from) + f.MovesBy(f.kage, from), "everyone is held during a road scene too");
            d.Skip();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now, "the road goes on");
            Assert.IsFalse(d.TryRoadScene(20, false), "a road scene plays once");
        }

        // ---------------- the Prologue's opening, through the dialogue box ----------------

        [Test]
        public void The_Prologue_plays_the_video_card_then_Kages_opening_lines_in_the_dialogue_box_then_play_begins()
        {
            var f = Build();
            StoryScripts.Reload();
            var d = new StoryDirector(f.ctx, StoryScripts.Main, "prologue.1", stager: new FightStager(f.ctx, f.kage));
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.BeforeScene, d.Now, "a first clear plays the opening");

            var v = d.View(InputDeviceKind.Keyboard).Value;
            Assert.AreEqual(DialogueKind.Video, v.kind, "the video placeholder first");
            StringAssert.Contains("Kagetsu", v.caption);
            f.Step(d, 60);
            Assert.AreEqual(DialogueKind.Video, d.View(InputDeviceKind.Keyboard).Value.kind, "held a few seconds");
            int held = 60;
            while (held < 600 && d.View(InputDeviceKind.Keyboard).Value.kind == DialogueKind.Video) { f.Step(d, 1); held++; }
            Assert.AreEqual(4f, held / 60f, 0.05f, "the card holds its four seconds");
            v = d.View(InputDeviceKind.Keyboard).Value;
            Assert.AreEqual(DialogueKind.Line, v.kind, "the card has gone by itself");

            var said = new List<string>();
            for (int guard = 0; guard < 20 && d.SceneRunning; guard++)
            {
                v = d.View(InputDeviceKind.Keyboard).Value;
                if (v.kind != DialogueKind.Line) { d.Advance(); continue; }
                Assert.AreEqual("kage", v.speakerId);
                Assert.AreEqual("Kage", v.speakerName);
                Assert.IsTrue(v.speakerLeft, "Kage speaks from the left");
                Assert.AreEqual("kage", v.leftSpeaker, "Kage's portrait on the left");
                Assert.IsTrue(v.leftLit && !v.rightLit, "his side lit");
                Assert.AreEqual("Enter", v.advanceKey, "the Confirm key from the bindings");
                Assert.AreEqual("Tab", v.skipKey);
                f.Step(d, 3);
                v = d.View(InputDeviceKind.Keyboard).Value;
                Assert.Less(v.shown, v.text.Length, "the text reveals");
                Assert.IsFalse(v.lineDone, "no continue marker yet");
                d.Advance();
                v = d.View(InputDeviceKind.Keyboard).Value;
                Assert.IsTrue(v.lineDone, "Confirm finishes the reveal");
                Assert.AreEqual(v.text, v.Visible);
                said.Add(v.text);
                d.Advance();
            }
            CollectionAssert.AreEqual(new[]
            {
                "Rem! Rem, where are you?!",
                "Where am I? What happened to this village... and why can't I remember anything?",
                "My hands still remember how to fight, even if my mind is completely blank. I know my name is Kage. I know Rem is my little brother. Everything else is just fog.",
            }, said);
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now, "then play begins");
            Assert.AreEqual(1f, f.kage.facing, "Kage faces the road");
        }

        [Test]
        public void The_dialogue_box_shows_the_gamepad_buttons_when_a_gamepad_was_used_last()
        {
            var f = Build();
            var d = new StoryDirector(f.ctx, Script(), "act1.sub1");
            d.TitleCardDone();
            var v = d.View(InputDeviceKind.Gamepad).Value;
            Assert.AreEqual(KeyBindings.Label(GameAction.Confirm, InputDeviceKind.Gamepad), v.advanceKey);
            Assert.AreEqual(KeyBindings.Label(GameAction.SkipScene, InputDeviceKind.Gamepad), v.skipKey);
            Assert.AreEqual("kuroe", v.speakerId);
            Assert.IsFalse(v.speakerLeft);
            Assert.AreEqual("kage", v.leftSpeaker, "Kage's portrait stands on the left while Kuroe speaks");
            Assert.AreEqual("kuroe", v.rightSpeaker);
            Assert.IsTrue(v.rightLit && !v.leftLit, "the speaking side is lit, the other dimmed");
        }
    }
}
