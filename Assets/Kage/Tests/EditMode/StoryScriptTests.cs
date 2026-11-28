using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// The story script as data (SAN-135, SAN-133 seam 2): the game's script is sound, the Prologue's opening is the screenplay's text word for
    /// word, a scene plays only while unseen, and the save keeps the seen scenes (an older save without them loads with none seen).
    /// </summary>
    public class StoryScriptTests
    {
        static StoryScript Main
        {
            get { StoryScripts.Reload(); return StoryScripts.Main; }
        }

        // ---------------- integrity ----------------

        [Test]
        public void The_games_script_has_no_mistakes()
        {
            var problems = Main.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void The_speakers_are_the_closed_set_of_the_spec()
        {
            CollectionAssert.AreEquivalent(
                new[] { "kage", "survivor", "kuroe", "garan", "hisame", "shiden", "raikon", "hollow", "broken_recording", "takashi_recording" },
                Main.speakers.Select(s => s.id).ToArray());
            Assert.IsTrue(Main.Speaker("kage").Left, "Kage's portrait is on the left");
            Assert.IsFalse(Main.Speaker("survivor").Left, "everyone else's is on the right");
            Assert.AreEqual(SpeakerTextStyle.Whisper, Main.Speaker("hollow").style, "the Hollow speaks in a broken whisper");
            Assert.AreEqual(PortraitKind.Rig, Main.Speaker("kage").portrait.kind, "Kage's portrait is his in-game rig");
            Assert.AreEqual("kage", Main.Speaker("kage").portrait.character);
        }

        [Test]
        public void A_scene_naming_an_unknown_speaker_or_stage_is_reported()
        {
            var s = StoryScript.Parse(@"{
                ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
                ""scenes"": [
                  { ""id"": ""x"", ""stage"": ""nowhere.9"", ""hook"": ""before"", ""steps"": [ { ""kind"": ""line"", ""speaker"": ""rem"", ""text"": ""Brother?"" } ] },
                  { ""id"": ""y"", ""stage"": ""prologue.1"", ""hook"": ""after"", ""steps"": [ { ""kind"": ""cue"", ""cue"": ""turn"", ""who"": ""kage"" } ] }
                ] }");
            var p = s.Problems();
            Assert.IsTrue(p.Any(l => l.Contains("no stage 'nowhere.9'")), string.Join("\n", p));
            Assert.IsTrue(p.Any(l => l.Contains("no speaker 'rem'")), string.Join("\n", p));
            Assert.IsTrue(p.Any(l => l.Contains("a turn cue needs face")), string.Join("\n", p));
        }

        [Test]
        public void A_misspelt_field_is_an_error_not_silence()
        {
            Assert.Throws<System.FormatException>(() => StoryScript.Parse(@"{ ""scenes"": [ { ""id"": ""x"", ""stpes"": [] } ] }"));
        }

        [Test]
        public void Scenes_are_keyed_by_stage_and_hook_and_road_scenes_come_in_road_order()
        {
            var s = StoryScript.Parse(@"{
                ""scenes"": [
                  { ""id"": ""b"", ""stage"": ""act1.stretch1"", ""hook"": ""road"", ""at"": 30, ""steps"": [] },
                  { ""id"": ""a"", ""stage"": ""act1.stretch1"", ""hook"": ""road"", ""at"": 4, ""steps"": [] },
                  { ""id"": ""c"", ""stage"": ""act1.stretch1"", ""hook"": ""after"", ""steps"": [] }
                ] }");
            CollectionAssert.AreEqual(new[] { "a", "b" }, s.RoadScenes("act1.stretch1").Select(x => x.id).ToArray());
            Assert.AreEqual("c", s.SceneFor("act1.stretch1", StoryHook.After).id);
            Assert.IsNull(s.SceneFor("act1.stretch1", StoryHook.Before));
        }

        // ---------------- the Prologue's opening ----------------

        [Test]
        public void The_Prologue_opens_with_the_video_card_then_the_screenplays_opening_lines_verbatim()
        {
            var sc = Main.SceneFor("prologue.1", StoryHook.Before);
            Assert.IsNotNull(sc, "the Prologue has a before-scene");
            var steps = sc.steps.Where(st => st.kind != StoryStepKind.Cue).ToArray();
            Assert.AreEqual(StoryStepKind.Video, steps[0].kind, "the video placeholder comes first");
            StringAssert.Contains("Kagetsu", steps[0].caption);
            var lines = steps.Skip(1).ToArray();
            Assert.IsTrue(lines.All(l => l.kind == StoryStepKind.Line && l.speaker == "kage"));
            // KAGE MATERIALS/STORY/PROLOGUE& ACT 1.pdf, Prologue, Scene 1
            CollectionAssert.AreEqual(new[]
            {
                "Rem! Rem, where are you?!",
                "Where am I? What happened to this village... and why can't I remember anything?",
                "My hands still remember how to fight, even if my mind is completely blank. I know my name is Kage. I know Rem is my little brother. Everything else is just fog.",
            }, lines.Select(l => l.text).ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "Kage gasps, sitting up quickly and reaching out his hand.",
                "Only the wind answers. Kage looks around at the burned trees and collapsed roofs, holding his head in pain.",
                "Kage stands up slowly and picks up his sword. He swings it once—a clean, sharp cut through the air.",
            }, lines.Select(l => l.direction).ToArray());
        }

        // ---------------- seen once ----------------

        [Test]
        public void A_scene_plays_while_unseen_and_is_skipped_once_seen()
        {
            var save = GameRules.DefaultSave(false);
            Assert.IsTrue(GameRules.ScenePlays(save, "prologue.1.before"));
            Assert.IsTrue(GameRules.MarkSceneSeen(save, "prologue.1.before"));
            Assert.IsFalse(GameRules.ScenePlays(save, "prologue.1.before"));
            Assert.IsFalse(GameRules.MarkSceneSeen(save, "prologue.1.before"), "marking it again changes nothing");
            Assert.IsTrue(GameRules.ScenePlays(save, "act1.sub1.before"), "other scenes still play");
        }

        [Test]
        public void The_save_round_trip_keeps_the_seen_scenes()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkSceneSeen(save, "prologue.1.before");
            GameRules.MarkSceneSeen(save, "act1.sub1.after");
            Assert.IsTrue(SaveSerializer.TryDeserialize(SaveSerializer.Serialize(save), out var back, out var error), error);
            Assert.IsTrue(GameRules.IsSceneSeen(back, "prologue.1.before"));
            Assert.IsTrue(GameRules.IsSceneSeen(back, "act1.sub1.after"));
            Assert.IsFalse(GameRules.IsSceneSeen(back, "act1.sub2.before"));
        }

        [Test]
        public void An_older_save_without_seen_scenes_loads_with_none_seen()
        {
            const string old = @"{ ""v"": 2, ""coins"": 400, ""cleared"": { ""prologue.1"": true } }";
            Assert.IsTrue(SaveSerializer.TryDeserialize(old, out var save, out var error), error);
            Assert.IsNotNull(save.seenScenes);
            Assert.AreEqual(0, save.seenScenes.Count);
            Assert.IsTrue(GameRules.ScenePlays(save, "prologue.1.before"), "a cleared stage's scene still plays once on an old save");
            Assert.AreEqual(400, save.coins);
        }

        [Test]
        public void The_flow_marks_a_scene_seen_and_writes_the_save()
        {
            int writes = 0;
            var save = GameRules.DefaultSave(false);
            var flow = new FlowController(save, _ => writes++);
            flow.MarkSceneSeen("prologue.1.before");
            Assert.IsTrue(GameRules.IsSceneSeen(flow.Save, "prologue.1.before"));
            Assert.AreEqual(1, writes, "written at once, so quitting mid-stage keeps it");
            flow.MarkSceneSeen("prologue.1.before");
            Assert.AreEqual(1, writes, "a scene already seen writes nothing");
        }
    }
}
