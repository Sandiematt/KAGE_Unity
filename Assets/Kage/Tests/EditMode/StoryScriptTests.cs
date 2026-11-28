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
                new[] { "kage", "survivor", "survivor_radio", "kuroe", "garan", "hisame", "shiden", "raikon", "hollow", "broken_recording", "takashi_recording" },      // the Survivor over his radio: SAN-136 rework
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

        // ---------------- the Hollow meeting scenes (SAN-139) ----------------

        static string[] LinesOf(StoryScene sc) => sc.steps.Where(st => st.kind == StoryStepKind.Line).Select(st => st.speaker + ": " + st.text).ToArray();

        [Test]
        public void The_Hollow_meeting_is_the_approved_scene_at_the_tutorial_Hollows_encounter()
        {
            var sc = Main.EncounterScene("prologue.1", StoryHook.EncounterStart, 1);
            Assert.IsNotNull(sc, "the first encounter of the Prologue has a meeting scene");
            CollectionAssert.AreEqual(new[]
            {
                "kage: What is that thing? It's standing just like me…",
                "hollow: …Rem… where are you…",
                "kage: That's my voice. Those are my words, from this morning.",
                "hollow: …where… am I…",
                "kage: Whatever you are, you don't get to wear my face.",
            }, LinesOf(sc));
            Assert.AreEqual("Kage draws Kagetsu.", sc.steps.Last(st => st.kind == StoryStepKind.Line).direction, "the last line is spoken as he draws his sword");
            Assert.IsTrue(sc.steps.Any(st => st.kind == StoryStepKind.Cue && st.cue == StagingCueKind.Prop && st.prop == "hollow_ash" && st.state == "gather"),
                "purple ash gathers on the road into the figure");
            Assert.IsTrue(sc.steps.Any(st => st.kind == StoryStepKind.Cue && st.cue == StagingCueKind.Frame && st.speakers.Contains("hollow")),
                "the camera frames Kage and the Hollow");
        }

        [Test]
        public void Kage_remarks_on_the_Hollow_Shade_before_it_fights()
        {
            var sc = Main.EncounterScene("prologue.1", StoryHook.EncounterStart, 2);
            Assert.IsNotNull(sc);
            CollectionAssert.AreEqual(new[] { "kage: Another one, and faster. As if it learned from the first." }, LinesOf(sc));
        }

        [Test]
        public void The_screenplays_closing_line_plays_after_the_last_Hollow_falls_verbatim()
        {
            var sc = Main.EncounterScene("prologue.1", StoryHook.EncounterEnd, 2);
            Assert.IsNotNull(sc, "after the Hollow Shade, the Prologue's last encounter");
            // KAGE MATERIALS/STORY/PROLOGUE& ACT 1.pdf, Prologue, Scene 2
            CollectionAssert.AreEqual(new[]
            {
                "kage: It wasn't human. It felt like a broken piece of a memory. The trail of purple ash leads toward the outer gates of Yomi. Someone out there has to know where Rem went.",
            }, LinesOf(sc));
        }

        [Test]
        public void The_Hollow_speaks_in_a_whisper_and_its_portrait_is_its_in_game_rig()
        {
            var hollow = Main.Speaker("hollow");
            Assert.AreEqual(SpeakerTextStyle.Whisper, hollow.style);
            Assert.AreEqual(PortraitKind.Rig, hollow.portrait.kind);
            Assert.AreEqual("hollow_tutorial", hollow.portrait.character);
            Assert.IsNotNull(CharacterCatalog.Get(hollow.portrait.character), "the rig exists");
        }

        [Test]
        public void Every_encounter_scene_names_an_encounter_its_road_has()
        {
            foreach (var sc in Main.scenes.Where(s => s.hook == StoryHook.EncounterStart || s.hook == StoryHook.EncounterEnd))
            {
                var road = StretchData.FromId(sc.stage);
                Assert.IsNotNull(road, sc.id + ": a road");
                Assert.That(sc.encounter, Is.InRange(1, road.Encounters.Length), sc.id);
            }
        }

        [Test]
        public void An_encounter_scene_on_an_encounter_the_road_lacks_is_reported()
        {
            var s = StoryScript.Parse(@"{
                ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
                ""scenes"": [
                  { ""id"": ""a"", ""stage"": ""prologue.1"", ""hook"": ""encounterStart"", ""encounter"": 9, ""steps"": [ { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""x"" } ] },
                  { ""id"": ""b"", ""stage"": ""prologue.1"", ""hook"": ""encounterEnd"", ""steps"": [ { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""x"" } ] },
                  { ""id"": ""c"", ""stage"": ""prologue.1"", ""hook"": ""encounterStart"", ""encounter"": 1, ""steps"": [ { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""x"" } ] },
                  { ""id"": ""d"", ""stage"": ""prologue.1"", ""hook"": ""encounterStart"", ""encounter"": 1, ""steps"": [ { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""x"" } ] }
                ] }");
            var p = s.Problems();
            Assert.IsTrue(p.Any(l => l.Contains("scene a") && l.Contains("encounter 9")), string.Join("\n", p));
            Assert.IsTrue(p.Any(l => l.Contains("scene b") && l.Contains("needs an encounter")), string.Join("\n", p));
            Assert.IsTrue(p.Any(l => l.Contains("scene d") && l.Contains("already has")), string.Join("\n", p));
            Assert.IsFalse(p.Any(l => l.Contains("scene c")), "one scene per encounter and hook is sound");
        }

        // ---------------- the whisper text style ----------------

        [Test]
        public void A_whispered_line_has_glitch_gaps_that_leave_it_readable_and_move_with_time()
        {
            const string line = "That's my voice. Those are my words, from this morning.";
            var a = WhisperText.Gaps(line, 3);
            Assert.AreEqual(line.Length, a.Length);
            Assert.Greater(a.Count(g => g), 0, "some letters drop out");
            Assert.Less(a.Count(g => g), line.Length / 4, "most of the line stays readable");
            for (int i = 0; i < line.Length; i++)
            {
                if (!a[i]) continue;
                Assert.IsTrue(char.IsLetter(line[i]), "only letters drop out, never spaces or marks");
                Assert.IsFalse(i > 0 && a[i - 1], "never two in a row");
            }
            CollectionAssert.AreEqual(a, WhisperText.Gaps(line, 3), "the same moment gives the same gaps");
            Assert.IsTrue(Enumerable.Range(0, 20).Any(t => !WhisperText.Gaps(line, t).SequenceEqual(a)), "the gaps flicker as time goes on");
        }

        [Test]
        public void The_whisper_keeps_every_letter_in_place_and_only_hides_the_gapped_ones()
        {
            const string line = "…where… am I…";
            for (int t = 0; t < 12; t++)
            {
                string shown = WhisperText.Apply(line, t);
                string plain = System.Text.RegularExpressions.Regex.Replace(shown, "<[^>]+>", "");
                Assert.AreEqual(line, plain, "tick " + t);
            }
            Assert.AreEqual("Rem", WhisperText.Apply("Rem", -1), "a negative tick shows the line plain");
        }

        // ---------------- seen scenes ----------------

        [Test]
        public void A_scene_plays_on_every_visit_and_the_save_still_records_it_seen()
        {
            var save = GameRules.DefaultSave(false);
            Assert.IsTrue(GameRules.ScenePlays(save, "prologue.1.before"));
            Assert.IsTrue(GameRules.MarkSceneSeen(save, "prologue.1.before"));
            Assert.IsTrue(GameRules.IsSceneSeen(save, "prologue.1.before"), "the save records it");
            Assert.IsTrue(GameRules.ScenePlays(save, "prologue.1.before"), "a revisit shows the dialogue again (SAN-141)");
            Assert.IsFalse(GameRules.MarkSceneSeen(save, "prologue.1.before"), "marking it again changes nothing");
            Assert.IsFalse(GameRules.ScenePlays(save, null));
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
