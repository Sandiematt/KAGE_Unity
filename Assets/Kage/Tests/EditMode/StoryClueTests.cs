using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Clues and their documents as data and as the dialogue box's view model (SAN-143, SAN-133 seam 2 and the HUD view model): every clue
    /// on a road has a scene at its place that opens its document and ends with Kage's lines; the Prologue's three clue texts are the
    /// screenplay's, word for word; a document's view carries what the HUD draws (its kind, its words revealed so far, its waveform colour).
    /// </summary>
    public class StoryClueTests
    {
        [SetUp]
        public void SetUp() => StoryScripts.Reload();

        static readonly string[] ArchiveScenes = { "act1.stretch4.clue_marks", "act1.stretch4.clue_report", "act1.stretch4.clue_recording" };

        static string[] Lines(StoryScene sc) => sc.steps.Where(s => s.kind == StoryStepKind.Line).Select(s => s.text).ToArray();

        // ---------------- every clue has a scene ----------------

        [Test]
        public void Every_clue_on_the_Prologue_road_has_a_scene_that_opens_its_document()
        {
            var script = StoryScripts.Main;
            foreach (var c in StretchData.FromStage("prologue.1").Clues)
            {
                var sc = script.ClueScene("prologue.1", c.Id);
                Assert.IsNotNull(sc, c.Id + ": a clue has a scene");
                Assert.AreEqual(StoryHook.Road, sc.hook, c.Id + ": a road scene");
                Assert.AreEqual(StoryStepKind.Document, sc.steps.First(s => s.kind != StoryStepKind.Cue).kind, c.Id + ": the document opens first");
            }
        }

        [Test]
        public void Every_clue_on_every_road_has_a_scene()
        {
            var script = StoryScripts.Main;
            foreach (var st in GameRules.Stages.Where(s => s.Road != null))
                foreach (var c in StretchData.FromStage(st.Id).Clues)
                    Assert.IsNotNull(script.ClueScene(st.Id, c.Id), $"{st.Id}/{c.Id}: a clue has a scene");
        }

        [Test]
        public void Every_clue_scene_ends_with_Kages_lines()
        {
            var script = StoryScripts.Main;
            int checkedScenes = 0;
            foreach (var st in GameRules.Stages.Where(s => s.Road != null))
                foreach (var c in StretchData.FromStage(st.Id).Clues)
                {
                    var sc = script.ClueScene(st.Id, c.Id);
                    if (sc == null) continue;
                    var last = sc.steps.Last(s => s.kind != StoryStepKind.Cue);
                    Assert.AreEqual(StoryStepKind.Line, last.kind, sc.id + ": ends on a line");
                    Assert.AreEqual(StoryScript.Kage, last.speaker, sc.id + ": Kage has the last word");
                    checkedScenes++;
                }
            Assert.GreaterOrEqual(checkedScenes, 6, "the three Prologue and the three archive clue scenes were checked");
        }

        [Test]
        public void A_clue_scene_sits_at_its_clue_on_the_road()
        {
            var script = StoryScripts.Main;
            foreach (var c in StretchData.FromStage("prologue.1").Clues)
                Assert.AreEqual(c.X, script.ClueScene("prologue.1", c.Id).at, 0.001, c.Id + ": the scene opens where the clue lies");
        }

        [Test]
        public void The_Prologue_clue_scenes_are_the_roads_first_scenes_in_road_order()
        {
            var ids = StoryScripts.Main.RoadScenes("prologue.1").Select(s => s.id).ToArray();
            CollectionAssert.AreEqual(new[] { "prologue.1.clue_recording", "prologue.1.clue_photograph", "prologue.1.clue_note" }, ids);
        }

        // ---------------- the screenplay's words ----------------

        [Test]
        public void The_broken_recording_says_the_screenplays_line_and_Kage_asks_who_left_it()
        {
            var sc = StoryScripts.Main.ClueScene("prologue.1", "recording");
            var doc = sc.steps.Single(s => s.kind == StoryStepKind.Document);
            Assert.AreEqual("...Find the Witness... Don't trust the memories they give you... Find the Witness...", doc.text);
            Assert.AreEqual("broken_recording", doc.speaker);
            CollectionAssert.AreEqual(new[] { "The Witness? Who left this here?" }, Lines(sc));
        }

        [Test]
        public void The_scratched_photograph_is_followed_by_Kages_words_about_the_three_of_them()
        {
            var sc = StoryScripts.Main.ClueScene("prologue.1", "photograph");
            Assert.AreEqual(1, sc.steps.Count(s => s.kind == StoryStepKind.Document));
            CollectionAssert.AreEqual(new[] { "That's Rem. And the other two... one must be me, and the other is our father. Why did someone scratch our faces out? What is this note?" }, Lines(sc));
        }

        [Test]
        public void Takashis_torn_note_is_the_screenplays_letter_and_Kage_will_not_forget_his_brother()
        {
            var sc = StoryScripts.Main.ClueScene("prologue.1", "note");
            var doc = sc.steps.Single(s => s.kind == StoryStepKind.Document);
            Assert.AreEqual(
                "To my son,\nIf you are reading this, the erasure worked, and you are awake in Hoshimura. Do not try to remember what happened here. " +
                "As the ruler of Yomi, I did what I had to do to end the Silent War and keep our land at peace. Forget your brother. " +
                "Forget the Echo System. Stay in the shadows and live a quiet life. If you remember everything, he will find you.\n" +
                "— Your Father, Takashi", doc.text);
            CollectionAssert.AreEqual(new[] { "Forget my brother? Never. If Father is hiding the truth, I'll find it myself. I don't care what happened in the war—I am not leaving Rem behind." }, Lines(sc));
        }

        [Test]
        public void The_recording_speaker_is_a_machine_with_a_violet_waveform()
        {
            var sp = StoryScripts.Main.Speaker("broken_recording");
            Assert.AreEqual(PortraitKind.Machine, sp.portrait.kind);
            Assert.AreEqual(SpeakerTextStyle.Recording, sp.style);
            Assert.AreEqual("#9b6bff", sp.portrait.colour);
        }

        // ---------------- the archive clues (SAN-150) ----------------

        [Test]
        public void The_archive_road_has_the_three_clues_in_the_screenplays_order_each_with_a_scene_that_opens_its_document_first()
        {
            var script = StoryScripts.Main;
            var clues = StretchData.FromStage("act1.stretch4").Clues;
            CollectionAssert.AreEqual(new[] { "marks", "report", "recording" }, clues.Select(c => c.Id).ToArray());
            CollectionAssert.AreEqual(new[] { ClueKind.SwordMarks, ClueKind.Report, ClueKind.Recording }, clues.Select(c => c.Kind).ToArray());
            foreach (var c in clues)
            {
                var sc = script.ClueScene("act1.stretch4", c.Id);
                Assert.IsNotNull(sc, c.Id + ": a clue has a scene");
                Assert.AreEqual(StoryHook.Road, sc.hook);
                Assert.AreEqual(StoryStepKind.Document, sc.steps.First(s => s.kind != StoryStepKind.Cue).kind, c.Id + ": the document opens first");
                Assert.AreEqual(c.X, sc.at, 0.001, c.Id + ": the scene opens where the clue lies");
            }
            var ids = script.RoadScenes("act1.stretch4").Select(s => s.id).Where(id => ArchiveScenes.Contains(id)).ToArray();
            CollectionAssert.AreEqual(ArchiveScenes, ids, "in road order");
        }

        [Test]
        public void The_archive_clues_lie_past_the_last_gate_outside_every_encounters_arena()
        {
            var d = StretchData.FromStage("act1.stretch4");
            double lastGate = d.Encounters.Max(e => e.Gate);
            foreach (var c in d.Clues) Assert.Greater(c.X, lastGate, c.Id + ": outside every encounter");
        }

        [Test]
        public void The_sword_marks_are_followed_by_Kages_screenplay_lines_word_for_word()
        {
            var sc = StoryScripts.Main.ClueScene("act1.stretch4", "marks");
            Assert.AreEqual(1, sc.steps.Count(s => s.kind == StoryStepKind.Document));
            CollectionAssert.AreEqual(new[]
            {
                "Look at these marks. The official story says Rem attacked me from behind, where only one blade should have struck. " +
                "But there are two sword marks crossed right here. We didn't have an ambush—we had a duel. And here is a torn mission report on the floor...",
            }, Lines(sc));
        }

        [Test]
        public void The_burnt_report_shows_the_four_approved_readable_fragments_and_Kage_remarks_on_them()
        {
            var sc = StoryScripts.Main.ClueScene("act1.stretch4", "report");
            var doc = sc.steps.Single(s => s.kind == StoryStepKind.Document);
            CollectionAssert.AreEqual(new[] { "Operation —", "subject: REM", "Core access: SEALED", "witnesses: none" }, doc.text.Split('\n'));
            Assert.AreEqual(1, Lines(sc).Length, "one remark of Kage's closes it");
        }

        [Test]
        public void Takashis_recording_is_the_screenplays_evacuation_order_in_a_gold_recorders_voice_and_Kage_answers_it()
        {
            var script = StoryScripts.Main;
            var sc = script.ClueScene("act1.stretch4", "recording");
            var doc = sc.steps.Single(s => s.kind == StoryStepKind.Document);
            Assert.AreEqual("This is Lord Takashi. All soldiers, evacuate the Core immediately! Seal the blast doors! Rem has broken inside with Kage! " +
                            "Cut the power before Rem ruins the entire project!", doc.text);
            Assert.AreEqual("takashi_recording", doc.speaker);
            var sp = script.Speaker("takashi_recording");
            Assert.AreEqual(PortraitKind.Machine, sp.portrait.kind);
            Assert.AreEqual(SpeakerTextStyle.Recording, sp.style);
            Assert.AreEqual("#c9a45c", sp.portrait.colour, "gold, where the broken recording is violet");
            CollectionAssert.AreEqual(new[] { "Father ordered the evacuation. Rem wasn't trying to steal power... he was trying to stop Father's plan!" }, Lines(sc));
        }

        // ---------------- script integrity ----------------

        const string Speakers = @"""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } },
            { ""id"": ""rec"", ""name"": ""Recording"", ""portrait"": { ""kind"": ""machine"", ""colour"": ""#9b6bff"" }, ""style"": ""recording"" } ],";

        static StoryScript Sample(string steps, string stage = "prologue.1", string hook = "road") =>
            StoryScript.Parse("{ " + Speakers + @" ""scenes"": [ { ""id"": ""s"", ""stage"": """ + stage + @""", ""hook"": """ + hook + @""", ""at"": 5, ""steps"": [" + steps + "] } ] }");

        [Test]
        public void A_scene_with_a_document_that_does_not_end_with_Kage_is_reported()
        {
            var s = Sample(@"{ ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }, { ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"" }");
            Assert.That(s.Problems(), Has.Some.Contain("must end with Kage's lines"));
            var other = Sample(@"{ ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"" }, { ""kind"": ""line"", ""speaker"": ""rec"", ""text"": ""Hm."" }");
            Assert.That(other.Problems(), Has.Some.Contain("must end with Kage's lines"));
        }

        [Test]
        public void A_scene_with_a_document_then_Kage_and_a_closing_cue_is_sound()
        {
            var s = Sample(@"{ ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }, { ""kind"": ""cue"", ""cue"": ""frame"", ""speakers"": [] }");
            CollectionAssert.IsEmpty(s.Problems());
        }

        [Test]
        public void A_document_naming_a_clue_the_road_lacks_is_reported()
        {
            var s = Sample(@"{ ""kind"": ""document"", ""clue"": ""nope"", ""text"": ""x"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }");
            Assert.That(s.Problems(), Has.Some.Contain("has no clue 'nope'"));
        }

        [Test]
        public void A_recording_or_letter_document_with_no_words_is_reported_but_a_photograph_needs_none()
        {
            var recording = Sample(@"{ ""kind"": ""document"", ""clue"": ""recording"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }");
            Assert.That(recording.Problems(), Has.Some.Contain("says nothing"));
            var photo = Sample(@"{ ""kind"": ""document"", ""clue"": ""photograph"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }");
            CollectionAssert.IsEmpty(photo.Problems());
        }

        [Test]
        public void A_document_in_a_before_scene_or_with_an_unknown_speaker_is_reported()
        {
            var before = Sample(@"{ ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }", hook: "before");
            Assert.That(before.Problems(), Has.Some.Contain("belongs to a road scene"));
            var who = Sample(@"{ ""kind"": ""document"", ""clue"": ""recording"", ""text"": ""x"", ""speaker"": ""ghost"" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" }");
            Assert.That(who.Problems(), Has.Some.Contain("'ghost' does not exist"));
        }

        [Test]
        public void The_games_script_has_no_mistakes_with_its_clue_scenes_in()
        {
            CollectionAssert.IsEmpty(StoryScripts.Main.Problems());
        }

        // ---------------- the prompt over a clue ----------------

        [Test]
        public void The_prompt_shows_over_the_nearest_unopened_clue_when_Kage_is_near_it()
        {
            var clues = StretchData.FromStage("prologue.1").Clues;
            Assert.IsNull(ClueHint.Find(clues, 1.4, null, false), "Kage at the road's start: too far");
            Assert.AreEqual("recording", ClueHint.Find(clues, clues[0].X - 2.0, null, false).Id, "walking up to the first clue");
            Assert.AreEqual("photograph", ClueHint.Find(clues, clues[1].X + 0.2, null, false).Id, "the nearest of the three");
            Assert.AreEqual("A scratched photograph", ClueHint.Find(clues, clues[1].X, null, false).Label, "the prompt reads the clue's label");
            Assert.IsNull(ClueHint.Find(clues, clues[2].X + ClueHint.Range + 0.1, null, false), "past the last clue");
        }

        [Test]
        public void The_prompt_never_shows_during_an_encounter_or_over_a_clue_already_opened()
        {
            var clues = StretchData.FromStage("prologue.1").Clues;
            Assert.IsNull(ClueHint.Find(clues, clues[0].X, null, true), "an encounter is on");
            Assert.IsNull(ClueHint.Find(new[] { clues[0] }, clues[0].X, c => c.Id == "recording", false), "already opened");
            Assert.AreEqual("photograph", ClueHint.Find(clues, clues[0].X + 0.3, c => c.Id == "recording", false).Id, "the next unopened one in reach");
        }

        // ---------------- the waveform ----------------

        [Test]
        public void The_waveform_flickers_stays_in_bounds_and_drops_out_now_and_then()
        {
            int dropouts = 0, distinct = 0;
            float last = -1f;
            for (int f = 0; f < 600; f++)
            {
                float t = f / 60f;
                if (DocumentWave.Dropout(t)) dropouts++;
                for (int i = 0; i < 30; i++)
                {
                    float h = DocumentWave.Height(i, 30, t, 1f);
                    Assert.That(h, Is.InRange(0.04f, 1f));
                }
                float mid = DocumentWave.Height(15, 30, t, 1f);
                if (Mathf.Abs(mid - last) > 0.05f) distinct++;
                last = mid;
            }
            Assert.That(dropouts, Is.InRange(30, 200), "a damaged recording stutters, but not all the time");
            Assert.Greater(distinct, 100, "the bars move from frame to frame");
            Assert.Less(DocumentWave.Height(15, 30, 0.5f, 0.3f), DocumentWave.Height(15, 30, 0.5f, 1f) + 0.0001f, "a quiet recording is flatter than a playing one");
        }

        // ---------------- the document's view model ----------------

        static DialogueBoxView DocumentView(string clue, out StoryScenePlayer player, string stage = "prologue.1")
        {
            var script = StoryScripts.Main;
            player = new StoryScenePlayer(script, script.ClueScene(stage, clue), null);
            return player.View(InputDeviceKind.Keyboard);
        }

        [Test]
        public void The_recording_document_is_a_recording_in_the_speakers_waveform_colour_with_its_line_still_unrevealed()
        {
            var v = DocumentView("recording", out var p);
            Assert.AreEqual(DialogueKind.Document, v.kind);
            Assert.AreEqual("recording", v.clue);
            Assert.AreEqual(ClueKind.Recording, v.clueKind);
            Assert.AreEqual("A broken recording", v.clueLabel);
            Assert.AreEqual("#9b6bff", v.documentColour);
            Assert.AreEqual(0, v.shown);
            Assert.IsFalse(v.lineDone, "the line is still being typed");
            Assert.AreEqual("", v.Visible);
        }

        [Test]
        public void The_recording_line_types_out_at_a_steady_pace_and_a_press_finishes_it_before_the_next_press_moves_on()
        {
            DocumentView("recording", out var p);
            p.Update(1f);
            var half = p.View(InputDeviceKind.Keyboard);
            Assert.That(half.shown, Is.InRange(10, 40), "typed, not shown at once");
            Assert.IsFalse(half.lineDone);
            p.Advance();
            var done = p.View(InputDeviceKind.Keyboard);
            Assert.IsTrue(done.lineDone, "the first press finishes the typing");
            Assert.AreEqual(done.text.Length, done.shown);
            Assert.AreEqual(DialogueKind.Document, done.kind, "and the document stays up");
            p.Advance();
            var next = p.View(InputDeviceKind.Keyboard);
            Assert.AreEqual(DialogueKind.Line, next.kind, "the second press moves on to Kage's line");
            Assert.AreEqual("kage", next.speakerId);
        }

        [Test]
        public void A_photograph_has_no_words_to_type_so_its_first_press_closes_it()
        {
            var v = DocumentView("photograph", out var p);
            Assert.AreEqual(ClueKind.Photograph, v.clueKind);
            Assert.IsTrue(v.lineDone, "nothing to type");
            Assert.IsNotNull(v.direction, "the screenplay's description is its caption");
            p.Advance();
            Assert.AreEqual(DialogueKind.Line, p.View(InputDeviceKind.Keyboard).kind);
        }

        [Test]
        public void The_letter_document_carries_the_note_and_types_faster_than_the_recording()
        {
            var v = DocumentView("note", out var p);
            Assert.AreEqual(ClueKind.Letter, v.clueKind);
            Assert.AreEqual("Takashi's torn note", v.clueLabel);
            p.Update(1f);
            int letter = p.View(InputDeviceKind.Keyboard).shown;
            DocumentView("recording", out var r);
            r.Update(1f);
            Assert.Greater(letter, r.View(InputDeviceKind.Keyboard).shown, "handwriting appears faster than a recording is typed");
        }

        [Test]
        public void The_sword_marks_document_is_the_pillar_with_no_words_so_its_first_press_closes_it()
        {
            var v = DocumentView("marks", out var p, "act1.stretch4");
            Assert.AreEqual(DialogueKind.Document, v.kind);
            Assert.AreEqual(ClueKind.SwordMarks, v.clueKind);
            Assert.AreEqual("Crossed sword marks", v.clueLabel);
            Assert.IsTrue(v.lineDone, "nothing to type");
            p.Advance();
            var next = p.View(InputDeviceKind.Keyboard);
            Assert.AreEqual(DialogueKind.Line, next.kind);
            Assert.AreEqual("kage", next.speakerId);
        }

        [Test]
        public void The_report_document_reveals_its_readable_fragments_in_order_and_a_press_finishes_them()
        {
            var v = DocumentView("report", out var p, "act1.stretch4");
            Assert.AreEqual(ClueKind.Report, v.clueKind);
            Assert.AreEqual("A burnt mission report", v.clueLabel);
            Assert.AreEqual("", v.Visible, "nothing is legible yet");
            p.Update(0.2f);
            var part = p.View(InputDeviceKind.Keyboard);
            Assert.That(part.Visible, Does.StartWith("Operation").And.Length.LessThan(part.text.Length), "the fragments come up in order");
            p.Advance();
            var done = p.View(InputDeviceKind.Keyboard);
            Assert.IsTrue(done.lineDone);
            Assert.AreEqual("Operation —\nsubject: REM\nCore access: SEALED\nwitnesses: none", done.Visible);
            Assert.IsNull(done.documentColour, "paper has no waveform");
        }

        [Test]
        public void Takashis_recording_document_is_a_recording_in_gold_typed_out_like_the_broken_one()
        {
            var v = DocumentView("recording", out var p, "act1.stretch4");
            Assert.AreEqual(ClueKind.Recording, v.clueKind);
            Assert.AreEqual("Takashi's recording", v.clueLabel);
            Assert.AreEqual("#c9a45c", v.documentColour, "gold, not the broken recording's violet");
            Assert.IsFalse(v.lineDone);
            p.Update(1f);
            Assert.That(p.View(InputDeviceKind.Keyboard).shown, Is.InRange(10, 40), "typed at the recording's pace");
        }

        [Test]
        public void A_document_on_a_road_the_table_does_not_know_still_shows_its_text_as_a_plain_document()
        {
            var s = StoryScript.Parse("{ " + Speakers + @" ""scenes"": [ { ""id"": ""x"", ""stage"": ""nowhere"", ""hook"": ""road"", ""steps"": [
                { ""kind"": ""document"", ""clue"": ""c"", ""text"": ""Hello."" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" } ] } ] }");
            var p = new StoryScenePlayer(s, s.Scene("x"), null);
            var v = p.View(InputDeviceKind.Keyboard);
            Assert.AreEqual(DialogueKind.Document, v.kind);
            Assert.IsNull(v.clueKind, "no kind to draw: the HUD falls back to plain paper");
        }
    }
}
